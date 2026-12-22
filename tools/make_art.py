"""UPDRAFT art pipeline: every in-game sprite drawn in code, 4x supersampled.

    python tools/make_art.py            -> Updraft/Assets/Updraft/Resources/Art/*.png

One palette, one light direction (top-left), soft rim light, no outlines. Re-run after tweaking.
"""
import math
import os
import random
from concurrent.futures import ProcessPoolExecutor

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

OUT = os.environ.get("UPDRAFT_ART_OUT") or os.path.join(os.path.dirname(__file__), "..", "Updraft", "Assets", "Updraft", "Resources", "Art")
SS = 4  # supersampling factor

# Palette (matches Tuning.cs)
CYAN = (94, 225, 255)
CYAN_DEEP = (40, 150, 230)
VIOLET = (199, 125, 255)
STORM_TOP = (118, 92, 178)
STORM_BOT = (38, 26, 70)
GOLD = (255, 209, 90)
GOLD_DEEP = (235, 140, 40)
WHITE = (255, 255, 255)
NAVY = (14, 20, 48)


# ---------------------------------------------------------------- helpers

def canvas(w, h):
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def mask(w, h, draw_fn):
    m = Image.new("L", (w * SS, h * SS), 0)
    draw_fn(ImageDraw.Draw(m), SS)
    return m


def solid(size, color, alpha=255):
    return Image.new("RGBA", size, color + (alpha,))


def vgrad(size, top, bottom):
    w, h = size
    col = Image.new("RGBA", (1, h))
    for y in range(h):
        t = y / max(1, h - 1)
        col.putpixel((0, y), tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,))
    return col.resize((w, h))


def rgrad(size, center, radius, inner, outer):
    w, h = size
    g = Image.new("L", (512, 512))
    px = g.load()
    for y in range(512):
        for x in range(512):
            d = math.hypot(x - 256, y - 256) / 256
            px[x, y] = int(255 * min(1, d))
    g = g.resize((int(radius * 2), int(radius * 2)))
    full = Image.new("L", (w, h), 255)
    full.paste(g, (int(center[0] - radius), int(center[1] - radius)))
    a = solid(size, inner)
    b = solid(size, outer)
    return Image.composite(b, a, full)


def paint(base, m, fill, opacity=1.0):
    """Composite `fill` (RGBA image or rgb tuple) through mask m."""
    if isinstance(fill, tuple):
        fill = solid(base.size, fill)
    layer = fill.copy()
    a = ImageChops.multiply(layer.getchannel("A"), m)
    if opacity < 1:
        a = a.point(lambda v: int(v * opacity))
    layer.putalpha(a)
    base.alpha_composite(layer)


def glow(base, m, color, radius, strength=1.0):
    g = m.filter(ImageFilter.GaussianBlur(radius * SS))
    g = g.point(lambda v: min(255, int(v * strength)))
    layer = solid(base.size, color)
    layer.putalpha(g)
    base.alpha_composite(layer)


def blur(m, r):
    return m.filter(ImageFilter.GaussianBlur(r * SS))


def shrink(m, px):
    return m.filter(ImageFilter.MinFilter(px * 2 + 1)) if px > 0 else m


def save(img, name, w, h, fade=0):
    """fade: px at the output size over which alpha ramps to 0 at the border, so a wide glow never ends in a hard
    rectangle on screen."""
    os.makedirs(OUT, exist_ok=True)
    out = img.resize((w, h), Image.LANCZOS)
    if fade:
        ramp = Image.new("L", (w, h), 0)
        px = ramp.load()
        for y in range(h):
            for x in range(w):
                px[x, y] = int(255 * min(1, min(x, y, w - 1 - x, h - 1 - y) / fade))
        out.putalpha(ImageChops.multiply(out.getchannel("A"), ramp))
    out.save(os.path.join(OUT, name + ".png"))
    print("  ", name)


def bezier(p0, p1, p2, n=24):
    return [((1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0],
             (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1]) for t in (i / n for i in range(n + 1))]


def ell(W, H, cx, cy, rx, ry=None):
    ry = rx if ry is None else ry
    return mask(W, H, lambda d, sc: d.ellipse([(cx - rx) * sc, (cy - ry) * sc, (cx + rx) * sc, (cy + ry) * sc], fill=255))


def poly(W, H, pts):
    return mask(W, H, lambda d, sc: d.polygon([(x * sc, y * sc) for x, y in pts], fill=255))


def stroke(W, H, pts, width):
    """A line with round ends, `width` px at the output size."""
    def draw(d, sc):
        d.line([(x * sc, y * sc) for x, y in pts], fill=255, width=int(width * sc), joint="curve")
        for x, y in (pts[0], pts[-1]):
            d.ellipse([(x - width / 2) * sc, (y - width / 2) * sc, (x + width / 2) * sc, (y + width / 2) * sc], fill=255)
    return mask(W, H, draw)


def star4(cx, cy, r, waist=-0.05):
    """A four-point twinkle with curved-in sides."""
    pts = []
    for k in range(4):
        a, b = k * math.pi / 2 - math.pi / 2, (k + 1) * math.pi / 2 - math.pi / 2
        m = (a + b) / 2
        pts += bezier((cx + r * math.cos(a), cy + r * math.sin(a)), (cx + r * waist * math.cos(m), cy + r * waist * math.sin(m)),
                      (cx + r * math.cos(b), cy + r * math.sin(b)), 12)
    return pts


def star5(cx, cy, r, inner=0.5):
    """A plump five-point star: points rounded by a quadratic curve through each tip."""
    v = [(cx + (r if i % 2 == 0 else r * inner) * math.cos(-math.pi / 2 + i * math.pi / 5),
          cy + (r if i % 2 == 0 else r * inner) * math.sin(-math.pi / 2 + i * math.pi / 5)) for i in range(10)]
    pts = []
    for i in range(10):
        a, b, c = v[i - 1], v[i], v[(i + 1) % 10]
        k = 0.24
        pts += bezier((b[0] + (a[0] - b[0]) * k, b[1] + (a[1] - b[1]) * k), b, (b[0] + (c[0] - b[0]) * k, b[1] + (c[1] - b[1]) * k), 8)
    return pts


def puffy(img, cm, circles, base, light, dark, hi=0.5, lo=0.3, soft=7):
    """Volume for a cloud made of circles: every lobe covers the ones behind it (repainted with the `base` gradient),
    gets a lit top-left and drops a soft shadow backwards. `soft` also melts the lobe's own edge."""
    W, H = img.width // SS, img.height // SS
    for x, y, r in sorted(circles, key=lambda c: c[1] - c[2]):  # the highest lobe is the furthest back
        lobe = ImageChops.multiply(ell(W, H, x, y, r), cm)
        rim = ImageChops.multiply(ImageChops.subtract(blur(lobe, soft), lobe), cm)
        paint(img, rim, dark, lo)
        paint(img, ImageChops.multiply(blur(lobe, soft * 0.25), cm), base)
        lit = ImageChops.multiply(blur(ell(W, H, x - r * 0.22, y - r * 0.34, r * 0.58), r * 0.2), lobe)
        paint(img, lit, light, hi)


# ---------------------------------------------------------------- sprites

def wisp_cheeks(img, opacity=0.6):
    for ex in (110, 146):
        paint(img, blur(ell(256, 256, ex, 116, 8, 4.5), 1.6), (255, 120, 180), opacity)


def wisp_eyes(img, dx=0, h=1.0):
    """Big glossy eyes: navy, a blue glow rising from the bottom, two catchlights."""
    for ex in (113 + dx, 143 + dx):
        em = ell(256, 256, ex, 98, 10, 13 * h)
        paint(img, em, NAVY)
        paint(img, ImageChops.multiply(blur(ell(256, 256, ex, 98 + 9 * h, 7.5, 6 * h), 1.8), em), (92, 132, 255), 0.95)
        for hx, hy, r in ((-3, -6, 4.3), (4, 5, 2)):
            paint(img, ell(256, 256, ex + hx, 98 + hy * h, r), WHITE)


def wisp_smile(img):
    paint(img, stroke(256, 256, bezier((122, 115), (128, 121), (134, 115), 12), 3), NAVY, 0.85)


def zigzag(x, y, k, flip=1):
    """A chunky lightning bolt hanging from (x, y), k = scale."""
    return [(x + px * k * flip, y + py * k) for px, py in ((-5, 0), (9, 0), (3, 15), (11, 15), (-7, 42), (-2, 23), (-11, 23))]


def flyer(frame, with_face=True):
    """The Wisp: a little sky spirit with three-feather wings. frame 0=wings up, 1=mid, 2=down.

    The body stays near-white because skins tint it by multiplication; contrast comes from shape and shading:
    scalloped wings with quills, a cool shadow on the lower right, a bright top-left rim, a curl on the head, big eyes.
    """
    W = H = 256
    img = canvas(W, H)
    s = SS
    lift = [-34, -6, 22][frame]
    halo = (175, 232, 255)  # pale glow: stays true under every skin tint

    def feather_lobe(sx, k):
        # three overlapping teardrops fanning out from the shoulder; k=0 is the longest, top one
        root = (128 + 10 * sx, 122)
        reach = [106, 96, 80][k]
        drop = [0, 26, 50][k]
        tip = (128 + reach * sx, 122 + lift * (1 - k * 0.25) + drop)
        mid = ((root[0] + tip[0]) / 2, (root[1] + tip[1]) / 2)
        nx, ny = -(tip[1] - root[1]), tip[0] - root[0]
        n = math.hypot(nx, ny) or 1
        w = [30, 30, 28][k]
        c1 = (mid[0] + nx / n * w, mid[1] + ny / n * w)
        c2 = (mid[0] - nx / n * w, mid[1] - ny / n * w)
        quill = [(root[0] + (tip[0] - root[0]) * t, root[1] + (tip[1] - root[1]) * t) for t in (0.42, 0.86)]
        return bezier(root, c1, tip) + bezier(tip, c2, root), quill, tip

    for sx in (-1, 1):
        for k in (2, 1, 0):  # back to front
            pts, quill, tip = feather_lobe(sx, k)
            lm = poly(W, H, pts)
            glow(img, lm, halo, 6, 0.7)
            shade = [(196, 222, 255), (222, 238, 255), (248, 252, 255)][k]
            paint(img, lm, vgrad(img.size, WHITE, shade), 0.97)
            # the wing tips pick up the colour of the sky
            paint(img, ImageChops.multiply(blur(ell(W, H, tip[0], tip[1], 34), 12), lm), (150, 214, 255), 0.42)
            edge = ImageChops.subtract(lm, shrink(lm, 2 * s))
            low = ImageChops.subtract(lm, ImageChops.offset(lm, -3 * s * sx, -4 * s))
            paint(img, blur(low, 1.2), (70, 120, 200), 0.55)
            paint(img, blur(edge, 0.8), (90, 140, 215), 0.35)
            paint(img, ImageChops.multiply(blur(stroke(W, H, quill, 2.2), 0.6), lm), (86, 140, 220), 0.5)
            hi = ImageChops.subtract(lm, ImageChops.offset(lm, 2 * s * sx, 3 * s))
            paint(img, blur(hi, 0.8), WHITE, 0.9)

    def body(d, sc):
        d.ellipse([88 * sc, 56 * sc, 168 * sc, 136 * sc], fill=255)
        d.polygon(bezier((92 * sc, 110 * sc), (104 * sc, 168 * sc), (128 * sc, 206 * sc)) +
                  bezier((128 * sc, 206 * sc), (152 * sc, 168 * sc), (164 * sc, 110 * sc)), fill=255)

    # tail: a flame with a bright core and two small side tongues
    for sx in (-1, 1):
        side = poly(W, H, bezier((128 + 2 * sx, 180), (128 + 9 * sx, 214), (128 + 19 * sx, 212)) +
                    bezier((128 + 19 * sx, 212), (128 + 22 * sx, 194), (128 + 13 * sx, 176)))
        glow(img, side, halo, 5, 0.8)
        paint(img, side, vgrad(img.size, WHITE, (150, 208, 255)), 0.85)
    tm = poly(W, H, bezier((112, 184), (128, 262), (144, 184)))
    glow(img, tm, halo, 7, 1.0)
    paint(img, tm, vgrad(img.size, WHITE, (150, 208, 255)), 0.95)
    paint(img, blur(poly(W, H, bezier((121, 186), (128, 236), (135, 186))), 1.5), WHITE, 0.95)

    # the curl on top of the head, behind the body so it grows out of it
    curl = poly(W, H, bezier((118, 62), (112, 40), (135, 33)) + bezier((135, 33), (127, 44), (139, 62)))
    curl = ImageChops.lighter(curl, poly(W, H, bezier((130, 62), (135, 47), (150, 47)) + bezier((150, 47), (143, 55), (146, 66))))
    glow(img, curl, halo, 6, 0.9)
    paint(img, curl, vgrad(img.size, WHITE, (214, 236, 255)))
    paint(img, blur(ImageChops.subtract(curl, ImageChops.offset(curl, -3 * s, -2 * s)), 0.9), (80, 130, 210), 0.5)

    bm = mask(W, H, body)
    glow(img, bm, halo, 16, 1.25)
    paint(img, bm, rgrad(img.size, (112 * s, 82 * s), 120 * s, (255, 255, 255), (208, 232, 255)))
    shade = ImageChops.subtract(bm, ImageChops.offset(bm, -9 * s, -9 * s))
    paint(img, blur(shade, 3), (60, 110, 195), 0.55)
    # light bounced back from below keeps the shadow side round
    bounce = ImageChops.subtract(shrink(bm, 2 * s), ImageChops.offset(shrink(bm, 2 * s), -3 * s, -3 * s))
    paint(img, ImageChops.multiply(blur(bounce, 0.8), bm), (190, 240, 255), 0.55)
    edge = ImageChops.subtract(bm, shrink(bm, 2 * s))
    paint(img, blur(edge, 0.8), (80, 130, 210), 0.4)
    rim = ImageChops.subtract(bm, ImageChops.offset(bm, 4 * s, 5 * s))
    paint(img, blur(rim, 1), WHITE, 1.0)
    paint(img, blur(ell(W, H, 109, 72, 10, 6), 1.6), WHITE, 0.95)   # specular gleam on the head
    # a tiny star on the chest
    star = poly(W, H, star4(128, 148, 11, 0.3))
    glow(img, star, (150, 220, 255), 3, 0.9)
    paint(img, star, (120, 190, 255), 0.75)

    if not with_face:   # the game layers an expressive face on top (see faces())
        save(img, f"flyer_body_{frame}", W, H)
        return
    wisp_cheeks(img)
    wisp_eyes(img)
    wisp_smile(img)
    save(img, f"flyer_{frame}", W, H)


def faces():
    """The wisp's moods, drawn on their own canvas in the same spot as the baked face, so the game can swap them:
    idle (the classic smile), blink, joy (squeezed happy eyes, open grin), hurt (>< eyes, wobbly mouth) and wary
    (eyes darting sideways, a small 'o'): the wisp gets nervous near a secret it can't see."""
    W = H = 256

    def line(img, pts, width=3, opacity=0.9):
        paint(img, stroke(W, H, pts, width), NAVY, opacity)

    img = canvas(W, H); wisp_cheeks(img); wisp_eyes(img); wisp_smile(img); save(img, "face_idle", W, H)

    img = canvas(W, H); wisp_cheeks(img)
    for ex in (113, 143):
        line(img, bezier((ex - 9, 99), (ex, 106), (ex + 9, 99), 12), 4)
    wisp_smile(img); save(img, "face_blink", W, H)

    img = canvas(W, H); wisp_cheeks(img, 0.9)
    for ex in (113, 143):
        line(img, bezier((ex - 9, 102), (ex, 86), (ex + 9, 102), 12), 4.5)
    gm = mask(W, H, lambda d, sc: d.chord([117 * sc, 102 * sc, 139 * sc, 128 * sc], 0, 180, fill=255))
    paint(img, gm, NAVY)
    paint(img, ImageChops.multiply(ell(W, H, 128, 126, 7, 5), gm), (255, 110, 150))
    save(img, "face_joy", W, H)

    img = canvas(W, H); wisp_cheeks(img, 0.4)
    for ex, sx in ((113, 1), (143, -1)):
        line(img, [(ex - 8 * sx, 90), (ex + 6 * sx, 98), (ex - 8 * sx, 106)], 4)
    line(img, [(119, 117), (123, 113), (128, 117), (133, 113), (137, 117)], 3)
    tear = poly(W, H, bezier((160, 98), (152, 114), (160, 115)) + bezier((160, 115), (168, 114), (160, 98)))
    paint(img, tear, (92, 190, 255)); paint(img, ell(W, H, 158.5, 110, 1.4), WHITE)
    save(img, "face_hurt", W, H)

    img = canvas(W, H); wisp_cheeks(img, 0.35); wisp_eyes(img, dx=-4, h=1.08)
    for ex, sx in ((109, -1), (139, 1)):   # worried brows: up in the middle
        line(img, [(ex - 7, 80 - 2 * sx), (ex + 7, 80 + 2 * sx)], 3, 0.8)
    paint(img, ell(W, H, 126, 117, 4, 4.8), NAVY, 0.9)
    save(img, "face_wary", W, H)


def ring(name, c_main, c_deep, c_glow, stars=False):
    W = H = 256
    img = canvas(W, H)
    s = SS

    def hoop(r1, r0):
        return ImageChops.subtract(ell(W, H, 128, 128, r1), ell(W, H, 128, 128, r0))

    rm = hoop(100, 62)
    glow(img, rm, c_glow, 14, 1.3)
    # inner air: a faint fill, brighter at the bottom where the lift comes from
    im = ell(W, H, 128, 128, 62)
    paint(img, blur(im, 8), c_main, 0.18)
    paint(img, ImageChops.multiply(blur(ell(W, H, 128, 178, 46, 26), 12), im), c_main, 0.4)
    # tube shading: dark edges, a band lit from the top, a bright core
    light = tuple(min(255, int(c + (255 - c) * 0.35)) for c in c_main)
    paint(img, rm, c_deep)
    paint(img, blur(hoop(90, 71), 2.6), vgrad(img.size, light, c_main))
    lower = ImageChops.subtract(rm, ImageChops.offset(rm, -5 * s, -6 * s))
    paint(img, ImageChops.multiply(blur(lower, 3), rm), c_deep, 0.6)
    paint(img, blur(hoop(65, 63), 0.7), light, 0.7)      # the inner lip catches light
    if stars:   # gold only: four little studs, so a PERFECT ring reads as a prize even without its colour
        for a in (0, 90, 180, 270):
            x, y = 128 + 81 * math.cos(math.radians(a)), 128 + 81 * math.sin(math.radians(a))
            st = poly(W, H, star4(x, y, 17, 0.34))
            glow(img, st, c_deep, 2.5, 1.2)
            paint(img, st, (255, 252, 225))
    # specular arcs: a long one top-left with a dot after it, a short bounce bottom-right
    def arc(r, a0, a1, w):
        return stroke(W, H, [(128 + r * math.cos(math.radians(a)), 128 + r * math.sin(math.radians(a))) for a in range(a0, a1 + 1, 2)], w)
    paint(img, blur(arc(89, 196, 262, 7), 1.0), WHITE, 0.95)
    paint(img, blur(arc(89, 276, 282, 6), 0.8), WHITE, 0.9)
    paint(img, blur(arc(92, 24, 62, 4), 1.2), light, 0.75)
    # rising swirl streaks inside
    for a0, a1 in ((20, 76), (140, 196), (260, 316)):
        paint(img, blur(arc(50, a0, a1, 3.5), 0.8), WHITE, 0.55)
    # up-chevrons in the middle: read as "lift"
    for y, o in ((0, 1.0), (19, 0.5)):
        ch = stroke(W, H, [(109, 132 + y), (128, 112 + y), (147, 132 + y)], 8)
        glow(img, ch, c_glow, 4, o)
        paint(img, ch, WHITE, 0.95 * o)
    save(img, name, W, H)


def blob(d, sc, circles):
    for (x, y, r) in circles:
        d.ellipse([(x - r) * sc, (y - r) * sc, (x + r) * sc, (y + r) * sc], fill=255)


def storm_cloud():
    W, H = 384, 288
    img = canvas(W, H)
    s = SS
    circles = [(110, 170, 70), (190, 130, 88), (276, 166, 72), (160, 196, 60), (232, 200, 62), (330, 196, 42), (60, 204, 40)]
    cm = mask(W, H, lambda d, sc: blob(d, sc, circles))
    glow(img, cm, VIOLET, 18, 0.8)
    base = vgrad(img.size, (132, 104, 196), STORM_BOT)
    paint(img, cm, base)
    puffy(img, cm, circles, base, (178, 144, 240), (30, 18, 62), hi=0.42, lo=0.5, soft=9)
    # top light catches the puffs, a thin bounce of violet underneath
    top = ImageChops.subtract(cm, ImageChops.offset(cm, 3 * s, 7 * s))
    paint(img, ImageChops.multiply(blur(top, 2.5), cm), (214, 190, 255), 0.7)
    low = ImageChops.subtract(cm, ImageChops.offset(cm, 0, -4 * s))
    paint(img, ImageChops.multiply(blur(low, 1.5), cm), (190, 110, 255), 0.55)
    # inner charge glowing from the belly
    paint(img, ImageChops.multiply(blur(ell(W, H, 200, 214, 84, 34), 18), cm), (240, 120, 255), 0.6)
    # grumpy face: glaring eyes cut by heavy brows, a pout with one fang, flushed cheeks
    ink = (24, 14, 44)
    for ex, tilt in ((166, 1), (232, -1)):
        em = ell(W, H, ex, 160, 16, 16)
        glow(img, em, (255, 160, 255), 5, 0.6)
        paint(img, em, vgrad(img.size, (255, 255, 255), (244, 214, 255)))
        paint(img, ell(W, H, ex + 4 * tilt, 163, 8, 9), ink)
        paint(img, ell(W, H, ex + 4 * tilt - 2.5, 159, 2.8), WHITE)
        lid = poly(W, H, [(ex - 22, 136 - 9 * tilt), (ex + 22, 136 + 9 * tilt), (ex + 20, 151 + 7 * tilt), (ex - 20, 151 - 7 * tilt)])
        paint(img, ImageChops.multiply(lid, em), (96, 70, 152))
        paint(img, stroke(W, H, [(ex - 18, 145 - 8 * tilt), (ex + 18, 145 + 8 * tilt)], 8), ink)
        paint(img, blur(ell(W, H, ex - 16 * tilt, 184, 11, 6), 2.5), (255, 120, 210), 0.55)
    paint(img, stroke(W, H, bezier((181, 194), (199, 180), (217, 194), 16), 5.5), ink)
    paint(img, poly(W, H, [(203, 187), (213, 191), (206, 201)]), WHITE)
    # little crackles under the cloud
    for x0, flip in ((124, 1), (262, -1)):
        bm = poly(W, H, zigzag(x0, 238, 1.08, flip))
        glow(img, bm, (255, 226, 120), 6, 1.4)
        paint(img, bm, vgrad(img.size, (255, 252, 225), (255, 205, 80)))
    save(img, "storm_cloud", W, H, fade=10)


def puff(i):
    W, H = 512, 256
    rnd = random.Random(i * 7 + 3)
    img = canvas(W, H)
    circles = [(rnd.uniform(110, 400), rnd.uniform(120, 160), rnd.uniform(50, 95)) for _ in range(7)]
    circles += [(rnd.uniform(70, 440), 180, rnd.uniform(40, 60)) for _ in range(4)]
    cm = blur(mask(W, H, lambda d, sc: blob(d, sc, circles)), 5)
    flat = mask(W, H, lambda d, sc: d.rectangle([0, 0, W * sc, 205 * sc], fill=255))
    cm = ImageChops.multiply(cm, blur(flat, 10))
    base = vgrad(img.size, (255, 255, 255), (186, 204, 243))
    paint(img, cm, base)
    # soft volume only: these sit behind the action and must never compete with rings and storms
    puffy(img, cm, circles, base, WHITE, (158, 180, 230), hi=0.5, lo=0.26, soft=22)
    save(img, f"puff_{i}", W, H)


def bolt():
    W, H = 96, 768
    img = canvas(W, H)
    rnd = random.Random(9)
    pts, x = [], 48
    for y in range(0, 769, 48):
        pts.append((x, y))
        x = max(18, min(78, x + rnd.choice([-1, 1]) * rnd.uniform(10, 24)))
    # short forks peel off the main strike
    for k, sx in ((3, 1), (6, -1), (9, 1), (12, -1)):
        px, py = pts[k]
        tip = (max(12, min(84, px + 26 * sx)), py + 46)
        fork = [(px, py), ((px + tip[0]) / 2 + 5 * sx, py + 18), tip]
        fm = stroke(W, H, fork, 3)
        glow(img, fm, (255, 236, 140), 5, 1.2)
        paint(img, fm, (255, 250, 220), 0.9)
    bm = stroke(W, H, pts, 9)
    glow(img, bm, (255, 226, 120), 14, 1.6)
    glow(img, bm, (255, 250, 220), 4, 1.5)
    paint(img, stroke(W, H, pts, 5), WHITE)
    save(img, "bolt", W, H)


def sparkle():
    W = H = 128
    img = canvas(W, H)

    def cross(r, w, turn):   # four straight points of length r on a waist of w
        pts = [((r if i % 2 == 0 else w * 1.414), turn + i * math.pi / 4) for i in range(8)]
        return poly(W, H, [(64 + d * math.cos(a), 64 + d * math.sin(a)) for d, a in pts])

    paint(img, blur(cross(34, 5, math.pi / 4), 0.6), WHITE, 0.6)   # short diagonal rays behind the main ones
    sm = cross(58, 7, 0)
    glow(img, sm, WHITE, 8, 1.0)
    glow(img, ell(W, H, 64, 64, 10), WHITE, 6, 0.9)
    paint(img, sm, WHITE)
    save(img, "sparkle", W, H)


def soft_dot():
    W = H = 64
    img = canvas(W, H)
    m = blur(mask(W, H, lambda d, sc: d.ellipse([20 * sc, 20 * sc, 44 * sc, 44 * sc], fill=255)), 6)
    paint(img, m, WHITE)
    save(img, "soft", W, H)


def streak():
    W, H = 16, 128
    img = canvas(W, H)
    m = mask(W, H, lambda d, sc: d.line([(8 * sc, 4 * sc), (8 * sc, 124 * sc)], fill=255, width=3 * sc))
    paint(img, blur(m, 0.6), vgrad(img.size, (255, 255, 255), (255, 255, 255)), 1)
    fade = vgrad(img.size, (0, 0, 0), (255, 255, 255)).getchannel("R")
    a = ImageChops.multiply(img.getchannel("A"), fade)
    img.putalpha(a)
    save(img, "streak", W, H)


def aurora():
    """Three curtains of light: a bright wavy hem with folded rays rising out of it."""
    W, H = 1024, 384
    out = canvas(W, H)
    size = (W, H)   # smooth all over, so it is drawn at 1x and scaled up for save()
    for col, tip, amp, ph, yb, seed in (((90, 255, 200), (120, 160, 255), 34, 0.0, 236, 1), ((150, 120, 255), (255, 130, 220), 42, 1.7, 262, 2),
                                        ((80, 210, 255), (150, 120, 255), 26, 3.1, 284, 3)):
        rnd = random.Random(seed)
        waves = [(rnd.uniform(5, 26), rnd.uniform(0, math.tau)) for _ in range(5)]
        a = Image.new("L", size, 0)
        px = a.load()
        for x in range(W):
            hem = yb + amp * math.sin(x / W * math.tau * 1.3 + ph)
            fold = 0.5 + 0.5 * sum(math.sin(x / W * math.tau * f + p) for f, p in waves) / 2.6
            fold = max(0.12, min(1, fold))
            tall = 120 + 80 * fold
            side = min(1, x / 90, (W - 1 - x) / 90)
            for y in range(max(0, int(hem - tall)), min(H, int(hem + 26))):
                v = 1 - (hem - y) / tall if y < hem else 1 - (y - hem) / 26
                px[x, y] = int(255 * side * (0.35 + 0.65 * fold) * max(0, v) ** 1.7)
        layer = vgrad(size, tip, col)
        layer.putalpha(a.filter(ImageFilter.GaussianBlur(3)).point(lambda v: int(v * 0.62)))
        out.alpha_composite(layer.resize(out.size))
    save(out, "aurora", W, H, fade=8)


def summit_gate():
    W, H = 768, 384
    img = canvas(W, H)
    circles = []
    for i in range(15):
        a = math.pi * i / 14
        circles.append((384 - math.cos(a) * 280, 330 - math.sin(a) * 250, 52 - 10 * math.sin(a)))
    # a thin rainbow tucked under the arch
    for k, col in enumerate(((255, 150, 190), (255, 225, 130), (130, 240, 215), (150, 170, 255))):
        r = 1 - k * 0.042
        pts = [(384 - math.cos(math.pi * t / 40) * 232 * r, 332 - math.sin(math.pi * t / 40) * 204 * r) for t in range(41)]
        paint(img, blur(stroke(W, H, pts, 10), 1.6), col, 0.75)
    cm = mask(W, H, lambda d, sc: blob(d, sc, circles))
    glow(img, cm, GOLD, 26, 1.0)
    base = vgrad(img.size, (255, 246, 212), (244, 158, 60))
    paint(img, cm, base)
    puffy(img, cm, circles, base, (255, 253, 235), (226, 120, 40), hi=0.55, lo=0.45, soft=6)
    top = ImageChops.subtract(cm, ImageChops.offset(cm, 0, 8 * SS))
    paint(img, ImageChops.multiply(blur(top, 3), cm), WHITE, 0.7)
    # the keystone star
    st = poly(W, H, star5(384, 84, 40, 0.5))
    glow(img, st, (214, 96, 30), 5, 1.3)
    paint(img, st, solid(img.size, (255, 196, 60)))
    paint(img, blur(poly(W, H, star5(381, 80, 28, 0.5)), 1.5), (255, 250, 215), 0.95)
    rnd = random.Random(4)
    for i in range(26):
        x, y, r = rnd.uniform(170, 600), rnd.uniform(130, 330), rnd.uniform(2, 5)
        sm = poly(W, H, star4(x, y, r * 2.6, 0.2)) if i % 3 == 0 else ell(W, H, x, y, r * 0.8)
        glow(img, sm, WHITE, 3, 1.4)
        paint(img, sm, WHITE)
    save(img, "summit_gate", W, H)


def sky_fade():
    """White with alpha 0 at the bottom -> 1 at the top: tinted by the camera rig into a 2-colour sky."""
    W, H = 8, 512
    img = Image.new("RGBA", (W, H))
    for y in range(H):
        t = 1 - y / (H - 1)
        a = int(255 * t ** 1.6)
        for x in range(W):
            img.putpixel((x, y), (255, 255, 255, a))
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, "sky_fade.png"))
    print("   sky_fade")


# ---------------------------------------------------------------- UI pieces (9-sliced in Unity)

def ui_panel():
    W = H = 128
    img = canvas(W, H)
    pm = mask(W, H, lambda d, sc: d.rounded_rectangle([4 * sc, 4 * sc, 124 * sc, 124 * sc], radius=30 * sc, fill=255))
    paint(img, pm, vgrad(img.size, (255, 255, 255), (225, 232, 255)))
    save(img, "ui_panel", W, H)


def ui_frame():
    """Hairline border with a brighter top edge: layered over a panel for the glass look."""
    W = H = 128
    img = canvas(W, H)
    outer = mask(W, H, lambda d, sc: d.rounded_rectangle([4 * sc, 4 * sc, 124 * sc, 124 * sc], radius=30 * sc, fill=255))
    edge = ImageChops.subtract(outer, shrink(outer, 2 * SS // 2 + 1))
    paint(img, edge, vgrad(img.size, (255, 255, 255), (255, 255, 255)))
    fade = vgrad(img.size, (255, 255, 255), (70, 70, 70)).getchannel("R")
    img.putalpha(ImageChops.multiply(img.getchannel("A"), fade))
    save(img, "ui_frame", W, H)


def ui_pill():
    W, H = 64, 32
    img = canvas(W, H)
    pm = mask(W, H, lambda d, sc: d.rounded_rectangle([1 * sc, 1 * sc, 63 * sc, 31 * sc], radius=15 * sc, fill=255))
    paint(img, pm, WHITE)
    save(img, "ui_pill", W, H)


def ui_ring():
    W = H = 256
    img = canvas(W, H)
    rm = mask(W, H, lambda d, sc: (d.ellipse([8 * sc, 8 * sc, 248 * sc, 248 * sc], fill=255), d.ellipse([28 * sc, 28 * sc, 228 * sc, 228 * sc], fill=0)))
    paint(img, rm, WHITE)
    save(img, "ui_ring", W, H)


def icon_tail():
    W = H = 128
    img = canvas(W, H)
    for k, y in enumerate((40, 64, 88)):
        m = mask(W, H, lambda d, sc: d.line([(30 * sc, (y + 14) * sc), (64 * sc, (y - 10) * sc), (98 * sc, (y + 14) * sc)], fill=255, width=11 * sc, joint="curve"))
        paint(img, m, WHITE, 1 - k * 0.28)
    save(img, "icon_tail", W, H)


def icon_storm():
    W = H = 128
    img = canvas(W, H)
    m = mask(W, H, lambda d, sc: d.polygon([(74 * sc, 8 * sc), (30 * sc, 72 * sc), (60 * sc, 72 * sc), (50 * sc, 120 * sc), (98 * sc, 50 * sc), (68 * sc, 50 * sc)], fill=255))
    paint(img, m, WHITE)
    save(img, "icon_storm", W, H)


def icon_phone():
    W = H = 128
    img = canvas(W, H)
    m = mask(W, H, lambda d, sc: (d.rounded_rectangle([36 * sc, 10 * sc, 92 * sc, 118 * sc], radius=12 * sc, fill=255),
                                  d.rounded_rectangle([44 * sc, 24 * sc, 84 * sc, 96 * sc], radius=4 * sc, fill=0),
                                  d.ellipse([58 * sc, 101 * sc, 70 * sc, 113 * sc], fill=0)))
    paint(img, m, WHITE)
    save(img, "icon_phone", W, H)


def logo():
    W, H = 1400, 460
    img = canvas(W, H)
    font = None
    for path in ("C:/Windows/Fonts/seguibl.ttf", "C:/Windows/Fonts/bahnschrift.ttf"):
        if os.path.exists(path):
            font = ImageFont.truetype(path, 220 * SS)
            break
    font = font or ImageFont.load_default()
    letters = "UPDRAFT"
    # letters step upward left -> right: the climb is the logo
    x = 70
    tm = Image.new("L", img.size, 0)
    d = ImageDraw.Draw(tm)
    for i, ch in enumerate(letters):
        y = 90 - i * 7
        d.text((x * SS, y * SS), ch, font=font, fill=255)
        x += font.getlength(ch) / SS + 6
    glow(img, tm, CYAN, 22, 0.8)
    # a short extrusion: the letters stand off the sky
    side = tm
    for k in range(1, 11):
        side = ImageChops.lighter(side, ImageChops.offset(tm, 0, k * SS))
    paint(img, side, vgrad(img.size, (70, 120, 225), (92, 62, 190)))
    grad = Image.new("RGBA", img.size)
    hg = Image.new("RGBA", (W, 1))
    for px in range(W):
        t = px / (W - 1)
        c = tuple(int(a + (b - a) * t) for a, b in zip((190, 244, 255), (232, 204, 255)))
        hg.putpixel((px, 0), c + (255,))
    grad.alpha_composite(hg.resize(img.size))
    paint(img, tm, grad)
    shine = ImageChops.multiply(tm, vgrad(img.size, (255, 255, 255), (0, 0, 0)).getchannel("R"))
    paint(img, shine, WHITE, 0.6)
    rim = ImageChops.subtract(tm, ImageChops.offset(tm, 3 * SS, 4 * SS))
    paint(img, blur(rim, 0.8), WHITE, 0.95)
    # wind swoosh underline: thin at the start, full in the middle, thin again
    top, bot = bezier((90, 424), (700, 372), (1330, 326), 40), bezier((90, 424), (700, 396), (1330, 326), 40)
    sw = poly(W, H, top + bot[::-1])
    glow(img, sw, VIOLET, 10, 1.0)
    paint(img, sw, vgrad(img.size, CYAN, VIOLET))
    for cx, cy, r in ((1322, 62, 34), (1362, 118, 16)):
        tw = poly(W, H, star4(cx, cy, r))
        glow(img, tw, CYAN, 8, 1.2)
        paint(img, tw, WHITE)
    save(img, "logo", W // 2, H // 2)


# ---------------------------------------------------------------- crowd specials + reactions

def twister():
    """Storm special: a spinning violet funnel with debris. Drawn upright; the game wobbles and flips it."""
    W, H = 256, 384
    img = canvas(W, H)

    def at(t):   # centre and half-width of the funnel at height t (0 = top)
        return 128 + math.sin(t * 9) * 10 * (1 - t), 110 * (1 - t) ** 1.4 + 8

    left, right = [], []
    for i in range(61):
        t = i / 60
        c, half = at(t)
        half += 4 * math.sin(t * math.tau * 7.4) * (1 - t)   # rolled edges, one bulge per band
        left.append((c - half, 34 + t * 326))
        right.append((c + half, 34 + t * 326))
    fm = ImageChops.lighter(poly(W, H, left + right[::-1]), ell(W, H, 128, 34, 110, 17))
    glow(img, fm, VIOLET, 14, 0.9)
    paint(img, fm, vgrad(img.size, (158, 126, 228), (58, 38, 108)))
    sh = ImageChops.subtract(fm, ImageChops.offset(fm, -14 * SS, 0))
    paint(img, ImageChops.multiply(blur(sh, 6), fm), (36, 20, 76), 0.6)
    li = ImageChops.subtract(fm, ImageChops.offset(fm, 7 * SS, 0))
    paint(img, ImageChops.multiply(blur(li, 3), fm), (214, 190, 255), 0.6)
    paint(img, ell(W, H, 128, 34, 98, 11), (64, 42, 118))       # looking down its throat
    paint(img, blur(ell(W, H, 128, 37, 70, 6), 2), (196, 120, 255), 0.7)
    for k in range(7):   # spiral bands
        t = (24 + k * 44) / 326
        c, half = at(t)
        y0 = 34 + t * 326
        band = mask(W, H, lambda d, sc: d.arc([(c - half) * sc, (y0 - 14) * sc, (c + half) * sc, (y0 + 14) * sc], 14, 166, fill=255, width=5 * sc))
        paint(img, ImageChops.multiply(blur(band, 0.8), fm), (236, 218, 255), 0.75)
    for ex, tilt in ((106, 1), (150, -1)):   # the storm cloud's little brother
        paint(img, ell(W, H, ex, 98, 11, 12), WHITE)
        paint(img, ell(W, H, ex + 3 * tilt, 100, 5.5, 6.5), (24, 14, 44))
        paint(img, stroke(W, H, [(ex - 13, 88 - 5 * tilt), (ex + 13, 88 + 5 * tilt)], 6), (24, 14, 44))
    rnd = random.Random(11)   # debris and sparks
    for _ in range(14):
        x, y, r = rnd.uniform(40, 216), rnd.uniform(150, 330), rnd.uniform(3, 6)
        if rnd.random() < 0.4:
            dm = poly(W, H, star4(x, y, r * 2.2, 0.25))
            glow(img, dm, (255, 226, 120), 3, 1.2)
            paint(img, dm, (255, 246, 190))
        else:
            paint(img, ell(W, H, x, y, r), (96, 74, 150), 0.9)
    save(img, "twister", W, H, fade=10)


def reaction(name, m, c1, c2, details):
    """One sticker: glow, gradient, a shaded lower edge, a lit top; `details(img)` adds what makes it that sticker."""
    img = canvas(128, 128)
    glow(img, m, c1, 8, 1.0)
    paint(img, m, vgrad(img.size, c1, c2))
    low = ImageChops.subtract(m, ImageChops.offset(m, -4 * SS, -6 * SS))
    paint(img, ImageChops.multiply(blur(low, 2.5), m), tuple(int(c * 0.72) for c in c2), 0.5)
    top = ImageChops.subtract(m, ImageChops.offset(m, 2 * SS, 5 * SS))
    paint(img, ImageChops.multiply(blur(top, 1.5), m), WHITE, 0.65)
    details(img)
    save(img, "react_" + name, 128, 128, fade=6)


def reactions():
    W = H = 128

    def eyes(img, y, dx, rx, ry):
        for x in (64 - dx, 64 + dx):
            paint(img, ell(W, H, x, y, rx, ry), NAVY)
            paint(img, ell(W, H, x - rx * 0.3, y - ry * 0.4, rx * 0.38), WHITE)

    def cheeks(img, y, dx):
        for x in (64 - dx, 64 + dx):
            paint(img, blur(ell(W, H, x, y, 6, 3.6), 1.4), (255, 110, 150), 0.65)

    def smile(img, y, w):
        paint(img, stroke(W, H, bezier((64 - w, y), (64, y + w), (64 + w, y), 12), 3.4), NAVY)

    fire = poly(W, H, bezier((64, 8), (110, 60), (96, 104)) + bezier((96, 104), (64, 132), (32, 104)) +
                bezier((32, 104), (18, 64), (48, 40)) + bezier((48, 40), (56, 60), (64, 8)))

    def fire_in(img):
        inner = poly(W, H, bezier((66, 48), (94, 78), (84, 104)) + bezier((84, 104), (64, 122), (44, 104)) + bezier((44, 104), (38, 82), (66, 48)))
        paint(img, blur(inner, 1.5), vgrad(img.size, (255, 200, 60), (255, 244, 170)), 0.95)
        eyes(img, 92, 10, 4, 5.4)
        smile(img, 101, 5)
    reaction("fire", fire, (255, 214, 90), (255, 78, 60), fire_in)

    heart = mask(W, H, lambda d, sc: (d.ellipse([14 * sc, 20 * sc, 66 * sc, 72 * sc], fill=255), d.ellipse([62 * sc, 20 * sc, 114 * sc, 72 * sc], fill=255),
                 d.polygon([(x * sc, y * sc) for x, y in bezier((17, 58), (30, 88), (64, 112)) + bezier((64, 112), (98, 88), (111, 58))], fill=255)))

    def heart_in(img):
        paint(img, blur(stroke(W, H, bezier((25, 50), (24, 34), (38, 29), 12), 7), 1), WHITE, 0.95)
        paint(img, ell(W, H, 28, 61, 3.4), WHITE, 0.9)
        eyes(img, 62, 13, 4.2, 5.6)
        cheeks(img, 71, 23)
        smile(img, 70, 6)
    reaction("heart", heart, (255, 140, 196), (228, 48, 130), heart_in)

    def star_in(img):
        eyes(img, 66, 11, 4.2, 5.8)
        cheeks(img, 75, 20)
        smile(img, 74, 6)
    reaction("star", poly(W, H, star5(64, 68, 60, 0.52)), (255, 246, 170), (246, 160, 40), star_in)

    def wow_in(img):
        for x in (46, 82):
            paint(img, ell(W, H, x, 50, 9, 11.5), NAVY)
            paint(img, ell(W, H, x - 3, 45, 3.4), WHITE)
            paint(img, ell(W, H, x + 3, 55, 1.6), WHITE)
            paint(img, stroke(W, H, bezier((x - 8, 32), (x, 26), (x + 8, 32), 10), 3.4), NAVY)
        cheeks(img, 68, 34)
        om = ell(W, H, 64, 85, 12, 15)
        paint(img, om, NAVY)
        paint(img, ImageChops.multiply(ell(W, H, 64, 98, 9, 8), om), (255, 110, 150))
    reaction("wow", ell(W, H, 64, 64, 54), (190, 244, 255), (60, 156, 240), wow_in)


def feather():
    """Today's Golden Feather: a curved quill with a bright, notched vane, a pale shaft and a soft gold halo."""
    W, H = 128, 256
    img = canvas(W, H)
    left = bezier((64, 18), (8, 90), (52, 232))
    right = bezier((52, 232), (122, 120), (64, 18))
    vm = poly(W, H, left + right)
    # two splits in the vane, like a real feather
    for cut in ([(18, 142), (44, 122), (21, 131)], [(95, 116), (64, 140), (91, 128)], [(31, 186), (49, 164), (28, 176)]):
        vm = ImageChops.subtract(vm, poly(W, H, cut))
    glow(img, vm, GOLD, 13, 1.3)
    paint(img, vm, vgrad(img.size, (255, 246, 190), (238, 136, 36)))
    # the right half of the vane turns away from the light
    turn = poly(W, H, bezier((64, 14), (54, 120), (50, 248)) + [(128, 248), (128, 14)])
    paint(img, ImageChops.multiply(blur(turn, 1.5), vm), (222, 116, 30), 0.38)
    for k in range(13):   # barbs: fine notches across the vane
        y = 44 + k * 13.5
        for a, b in (((58, y), (16, y - 20)), ((60, y), (106, y - 22))):
            bm = stroke(W, H, bezier(a, ((a[0] + b[0]) / 2, a[1] - 3), b, 8), 1.5)
            paint(img, ImageChops.multiply(blur(bm, 0.5), vm), (196, 100, 24), 0.42)
    rim = ImageChops.subtract(vm, ImageChops.offset(vm, 3 * SS, 4 * SS))
    paint(img, ImageChops.multiply(blur(rim, 1.2), vm), WHITE, 0.75)
    gloss = stroke(W, H, bezier((54, 44), (32, 100), (44, 180)), 6)
    paint(img, ImageChops.multiply(blur(gloss, 2.2), vm), WHITE, 0.6)
    shaft = bezier((64, 14), (54, 120), (50, 246))
    paint(img, blur(stroke(W, H, [(x + 2, y + 1) for x, y in shaft], 4), 0.8), (190, 96, 24), 0.5)
    paint(img, stroke(W, H, shaft, 4), (255, 251, 226))
    # twinkles, so it reads as treasure at a glance
    for cx, cy, r in ((80, 26, 20), (101, 58, 9), (22, 208, 8)):
        tw = poly(W, H, star4(cx, cy, r))
        glow(img, tw, (255, 240, 180), 5, 1.4)
        paint(img, tw, WHITE)
    save(img, "feather", W, H)


if __name__ == "__main__":
    print("UPDRAFT art ->", os.path.abspath(OUT))
    jobs = [(flyer, f, face) for f in range(3) for face in (True, False)] + [(puff, i) for i in range(3)] + [
        (ring, "ring", CYAN, (16, 90, 170), CYAN), (ring, "ring_gold", GOLD, (170, 90, 20), GOLD, True)] + [(fn,) for fn in (
            faces, storm_cloud, bolt, sparkle, soft_dot, streak, aurora, summit_gate, sky_fade, ui_panel, ui_frame, ui_pill,
            ui_ring, icon_tail, icon_storm, icon_phone, logo, twister, reactions, feather)]
    with ProcessPoolExecutor(max_workers=4) as pool:
        for done in [pool.submit(*job) for job in jobs]:
            done.result()   # re-raise anything a sprite threw
