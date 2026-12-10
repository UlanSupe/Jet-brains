"""UPDRAFT art pipeline: every in-game sprite drawn in code, 4x supersampled.

    python tools/make_art.py            -> Updraft/Assets/Updraft/Resources/Art/*.png

One palette, one light direction (top-left), soft rim light, no outlines. Re-run after tweaking.
"""
import math
import os
import random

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


# ---------------------------------------------------------------- sprites

def flyer(frame, with_face=True):
    """The Wisp: a little sky spirit with three-feather wings. frame 0=wings up, 1=mid, 2=down.

    The body stays near-white because skins tint it by multiplication; contrast comes from shape and shading:
    scalloped wings, a cool shadow on the lower right, a bright top-left rim, big eyes.
    """
    W = H = 256
    img = canvas(W, H)
    s = SS
    lift = [-34, -6, 22][frame]
    halo = (175, 232, 255)  # pale glow: stays true under every skin tint

    def feather_lobe(d, sc, sx, k):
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
        pts = bezier(root, c1, tip) + bezier(tip, c2, root)
        d.polygon([(x * sc, y * sc) for x, y in pts], fill=255)

    for sx in (-1, 1):
        for k in (2, 1, 0):  # back to front
            lm = mask(W, H, lambda d, sc: feather_lobe(d, sc, sx, k))
            glow(img, lm, halo, 6, 0.7)
            shade = [(196, 222, 255), (222, 238, 255), (248, 252, 255)][k]
            paint(img, lm, vgrad(img.size, WHITE, shade), 0.97)
            edge = ImageChops.subtract(lm, shrink(lm, 2 * s))
            low = ImageChops.subtract(lm, ImageChops.offset(lm, -3 * s * sx, -4 * s))
            paint(img, blur(low, 1.2), (70, 120, 200), 0.55)
            paint(img, blur(edge, 0.8), (90, 140, 215), 0.35)
            hi = ImageChops.subtract(lm, ImageChops.offset(lm, 2 * s * sx, 3 * s))
            paint(img, blur(hi, 0.8), WHITE, 0.9)

    def body(d, sc):
        d.ellipse([88 * sc, 56 * sc, 168 * sc, 136 * sc], fill=255)
        d.polygon(bezier((92 * sc, 110 * sc), (104 * sc, 168 * sc), (128 * sc, 206 * sc)) +
                  bezier((128 * sc, 206 * sc), (152 * sc, 168 * sc), (164 * sc, 110 * sc)), fill=255)

    # tail: one flame tongue with a bright core
    tm = mask(W, H, lambda d, sc: d.polygon([(x * sc, y * sc) for x, y in bezier((112, 184), (128, 256), (144, 184))], fill=255))
    glow(img, tm, halo, 7, 1.0)
    paint(img, tm, vgrad(img.size, WHITE, (160, 215, 255)), 0.9)
    core = mask(W, H, lambda d, sc: d.polygon([(x * sc, y * sc) for x, y in bezier((122, 186), (128, 230), (134, 186))], fill=255))
    paint(img, blur(core, 1.5), WHITE, 0.95)

    bm = mask(W, H, body)
    glow(img, bm, halo, 16, 1.25)
    paint(img, bm, rgrad(img.size, (112 * s, 82 * s), 120 * s, (255, 255, 255), (214, 236, 255)))
    shade = ImageChops.subtract(bm, ImageChops.offset(bm, -9 * s, -9 * s))
    paint(img, blur(shade, 3), (60, 110, 195), 0.55)
    edge = ImageChops.subtract(bm, shrink(bm, 2 * s))
    paint(img, blur(edge, 0.8), (80, 130, 210), 0.4)
    rim = ImageChops.subtract(bm, ImageChops.offset(bm, 4 * s, 5 * s))
    paint(img, blur(rim, 1), WHITE, 1.0)
    # specular gleam on the head
    gm = mask(W, H, lambda d, sc: d.ellipse([100 * sc, 66 * sc, 120 * sc, 80 * sc], fill=255))
    paint(img, blur(gm, 2), WHITE, 0.9)

    if not with_face:   # the game layers an expressive face on top (see faces())
        save(img, f"flyer_body_{frame}", W, H)
        return
    # face: big eyes with two catchlights, pink cheeks, a small smile
    for ex in (113, 143):
        em = mask(W, H, lambda d, sc: d.ellipse([(ex - 9) * sc, 86 * sc, (ex + 9) * sc, 110 * sc], fill=255))
        paint(img, em, NAVY)
        for hx, hy, r in ((-3, 92, 4), (3, 103, 1.8)):
            hm = mask(W, H, lambda d, sc: d.ellipse([(ex + hx - r) * sc, (hy - r) * sc, (ex + hx + r) * sc, (hy + r) * sc], fill=255))
            paint(img, hm, WHITE)
        cm = mask(W, H, lambda d, sc: d.ellipse([(ex - 10) * sc, 112 * sc, (ex + 6) * sc, 120 * sc], fill=255))
        paint(img, blur(cm, 1.6), (255, 120, 180), 0.6)
    sm = mask(W, H, lambda d, sc: d.arc([121 * sc, 108 * sc, 135 * sc, 120 * sc], 20, 160, fill=255, width=3 * sc))
    paint(img, sm, NAVY, 0.85)
    save(img, f"flyer_{frame}", W, H)


def faces():
    """The wisp's moods, drawn on their own canvas in the same spot as the baked face, so the game can swap them:
    idle (the classic smile), blink, joy (squeezed happy eyes, open grin), hurt (>< eyes, wobbly mouth) and wary
    (eyes darting sideways, a small 'o'): the wisp gets nervous near a secret it can't see."""
    W = H = 256

    def cheeks(img, opacity=0.6):
        for ex in (113, 143):
            cm = mask(W, H, lambda d, sc: d.ellipse([(ex - 10) * sc, 112 * sc, (ex + 6) * sc, 120 * sc], fill=255))
            paint(img, blur(cm, 1.6), (255, 120, 180), opacity)

    def eyes(img, dx=0, h=1.0):
        for ex in (113 + dx, 143 + dx):
            top, bot = 98 - 12 * h, 98 + 12 * h
            em = mask(W, H, lambda d, sc: d.ellipse([(ex - 9) * sc, top * sc, (ex + 9) * sc, bot * sc], fill=255))
            paint(img, em, NAVY)
            for hx, hy, r in ((-3, 92, 4), (3, 103, 1.8)):
                hy = 98 + (hy - 98) * h
                hm = mask(W, H, lambda d, sc: d.ellipse([(ex + hx - r) * sc, (hy - r) * sc, (ex + hx + r) * sc, (hy + r) * sc], fill=255))
                paint(img, hm, WHITE)

    def line(img, pts, width=3, opacity=0.9):
        lm = mask(W, H, lambda d, sc: d.line([(x * sc, y * sc) for x, y in pts], fill=255, width=width * sc, joint="curve"))
        paint(img, lm, NAVY, opacity)

    def smile(img):
        sm = mask(W, H, lambda d, sc: d.arc([121 * sc, 108 * sc, 135 * sc, 120 * sc], 20, 160, fill=255, width=3 * sc))
        paint(img, sm, NAVY, 0.85)

    img = canvas(W, H); cheeks(img); eyes(img); smile(img); save(img, "face_idle", W, H)

    img = canvas(W, H); cheeks(img)
    for ex in (113, 143):
        line(img, bezier((ex - 9, 99), (ex, 105), (ex + 9, 99), 12), 4)
    smile(img); save(img, "face_blink", W, H)

    img = canvas(W, H); cheeks(img, 0.85)
    for ex in (113, 143):
        line(img, bezier((ex - 9, 102), (ex, 88), (ex + 9, 102), 12), 4)
    gm = mask(W, H, lambda d, sc: d.chord([118 * sc, 104 * sc, 138 * sc, 126 * sc], 0, 180, fill=255))
    paint(img, gm, NAVY)
    tm = mask(W, H, lambda d, sc: d.ellipse([123 * sc, 116 * sc, 133 * sc, 124 * sc], fill=255))
    paint(img, tm, (255, 110, 150))
    save(img, "face_joy", W, H)

    img = canvas(W, H); cheeks(img, 0.4)
    for ex, sx in ((113, 1), (143, -1)):
        line(img, [(ex - 8 * sx, 90), (ex + 6 * sx, 98), (ex - 8 * sx, 106)], 4)
    line(img, [(119, 117), (123, 113), (128, 117), (133, 113), (137, 117)], 3)
    save(img, "face_hurt", W, H)

    img = canvas(W, H); cheeks(img, 0.35); eyes(img, dx=-4, h=1.12)
    for ex in (109, 139):
        line(img, [(ex - 9, 80), (ex + 8, 84)], 3, 0.8)
    om = mask(W, H, lambda d, sc: d.ellipse([124 * sc, 112 * sc, 132 * sc, 121 * sc], fill=255))
    paint(img, om, NAVY, 0.9)
    save(img, "face_wary", W, H)


def ring(name, c_main, c_deep, c_glow):
    W = H = 256
    img = canvas(W, H)
    s = SS
    rm = mask(W, H, lambda d, sc: (d.ellipse([28 * sc, 28 * sc, 228 * sc, 228 * sc], fill=255),
                                   d.ellipse([66 * sc, 66 * sc, 190 * sc, 190 * sc], fill=0)))
    glow(img, rm, c_glow, 14, 1.3)
    # inner air: faint swirl fill
    im = mask(W, H, lambda d, sc: d.ellipse([66 * sc, 66 * sc, 190 * sc, 190 * sc], fill=255))
    paint(img, blur(im, 8), c_main, 0.18)
    # tube shading: dark edges, bright middle of the band
    band = Image.new("RGBA", img.size)
    band.alpha_composite(rgrad(img.size, (128 * s, 128 * s), 100 * s, c_deep, c_deep))
    paint(img, rm, band)
    core = mask(W, H, lambda d, sc: (d.ellipse([40 * sc, 40 * sc, 216 * sc, 216 * sc], fill=255),
                                     d.ellipse([56 * sc, 56 * sc, 200 * sc, 200 * sc], fill=0)))
    paint(img, blur(core, 3), c_main)
    # specular arc top-left
    sm = mask(W, H, lambda d, sc: d.arc([38 * sc, 38 * sc, 218 * sc, 218 * sc], 200, 290, fill=255, width=7 * sc))
    paint(img, blur(sm, 1.5), WHITE, 0.95)
    # rising swirl streaks inside
    for k, (a0, a1) in enumerate([(20, 80), (140, 200), (260, 320)]):
        st = mask(W, H, lambda d, sc: d.arc([78 * sc, 78 * sc, 178 * sc, 178 * sc], a0, a1, fill=255, width=4 * sc))
        paint(img, blur(st, 1), WHITE, 0.55)
    # up-chevron in the middle: reads as "lift"
    ch = mask(W, H, lambda d, sc: d.line([(108 * sc, 140 * sc), (128 * sc, 118 * sc), (148 * sc, 140 * sc)], fill=255, width=7 * sc, joint="curve"))
    glow(img, ch, c_glow, 4, 1)
    paint(img, ch, WHITE, 0.9)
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
    paint(img, cm, vgrad(img.size, STORM_TOP, STORM_BOT))
    # top light catches the puffs
    top = ImageChops.subtract(cm, ImageChops.offset(cm, 0, 10 * s))
    paint(img, blur(top, 4), (190, 160, 255), 0.55)
    # inner charge glowing from the belly
    inner = mask(W, H, lambda d, sc: d.ellipse([120 * sc, 170 * sc, 280 * sc, 250 * sc], fill=255))
    paint(img, ImageChops.multiply(blur(inner, 18), cm), (240, 120, 255), 0.6)
    # grumpy face
    for ex, tilt in ((168, 1), (230, -1)):
        em = mask(W, H, lambda d, sc: d.ellipse([(ex - 13) * sc, 146 * sc, (ex + 13) * sc, 172 * sc], fill=255))
        paint(img, em, (255, 244, 255))
        pm = mask(W, H, lambda d, sc: d.ellipse([(ex - 6 + 3 * tilt) * sc, 154 * sc, (ex + 6 + 3 * tilt) * sc, 168 * sc], fill=255))
        paint(img, pm, NAVY)
        bm = mask(W, H, lambda d, sc: d.line([((ex - 18) * sc, (134 - 8 * tilt) * sc), ((ex + 18) * sc, (134 + 8 * tilt) * sc)], fill=255, width=7 * sc))
        paint(img, bm, (24, 14, 44))
    mm = mask(W, H, lambda d, sc: d.arc([180 * sc, 182 * sc, 218 * sc, 204 * sc], 200, 340, fill=255, width=5 * sc))
    paint(img, mm, (24, 14, 44))
    # little crackles under the cloud
    for x0 in (130, 262):
        bolt = [(x0, 238), (x0 - 10, 262), (x0 + 4, 260), (x0 - 6, 284)]
        bm = mask(W, H, lambda d, sc: d.line([(x * sc, y * sc) for x, y in bolt], fill=255, width=5 * sc, joint="curve"))
        glow(img, bm, (255, 240, 150), 5, 1.4)
        paint(img, bm, (255, 252, 220))
    save(img, "storm_cloud", W, H, fade=10)


def puff(i):
    W, H = 512, 256
    rnd = random.Random(i * 7 + 3)
    img = canvas(W, H)
    circles = [(rnd.uniform(110, 400), rnd.uniform(120, 160), rnd.uniform(50, 95)) for _ in range(7)]
    circles += [(rnd.uniform(70, 440), 180, rnd.uniform(40, 60)) for _ in range(4)]
    cm = blur(mask(W, H, lambda d, sc: blob(d, sc, circles)), 6)
    flat = mask(W, H, lambda d, sc: d.rectangle([0, 0, W * sc, 205 * sc], fill=255))
    cm = ImageChops.multiply(cm, blur(flat, 10))
    paint(img, cm, vgrad(img.size, (255, 255, 255), (196, 214, 245)))
    save(img, f"puff_{i}", W, H)


def bolt():
    W, H = 96, 768
    img = canvas(W, H)
    rnd = random.Random(9)
    pts, x = [], 48
    for y in range(0, 769, 48):
        pts.append((x, y))
        x = max(18, min(78, x + rnd.choice([-1, 1]) * rnd.uniform(10, 24)))
    bm = mask(W, H, lambda d, sc: d.line([(px * sc, py * sc) for px, py in pts], fill=255, width=9 * sc, joint="curve"))
    glow(img, bm, (255, 236, 140), 14, 1.6)
    glow(img, bm, (255, 250, 220), 4, 1.5)
    core = mask(W, H, lambda d, sc: d.line([(px * sc, py * sc) for px, py in pts], fill=255, width=4 * sc, joint="curve"))
    paint(img, core, WHITE)
    save(img, "bolt", W, H)


def sparkle():
    W = H = 128
    img = canvas(W, H)
    sm = mask(W, H, lambda d, sc: [d.polygon([(64 * sc, 6 * sc), (72 * sc, 56 * sc), (122 * sc, 64 * sc), (72 * sc, 72 * sc),
                                              (64 * sc, 122 * sc), (56 * sc, 72 * sc), (6 * sc, 64 * sc), (56 * sc, 56 * sc)], fill=255)])
    glow(img, sm, WHITE, 8, 1.0)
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
    W, H = 1024, 384
    img = canvas(W, H)
    for k, (col, amp, ph, yb) in enumerate([((90, 255, 200), 40, 0.0, 170), ((150, 120, 255), 50, 1.7, 210), ((80, 210, 255), 30, 3.1, 240)]):
        pts = [(x, yb + amp * math.sin(x / 1024 * math.tau * 1.3 + ph)) for x in range(0, 1025, 16)]
        m = mask(W, H, lambda d, sc: d.line([(x * sc, y * sc) for x, y in pts], fill=255, width=26 * sc, joint="curve"))
        m = blur(m, 16)
        curtain = vgrad(img.size, (0, 0, 0), (255, 255, 255)).getchannel("R")
        m2 = ImageChops.multiply(blur(ImageChops.offset(m, 0, -60 * SS), 30), curtain)
        paint(img, m, col, 0.65)
        paint(img, m2, col, 0.35)
    save(img, "aurora", W, H)


def summit_gate():
    W, H = 768, 384
    img = canvas(W, H)
    circles = []
    for i in range(15):
        a = math.pi * i / 14
        circles.append((384 - math.cos(a) * 280, 330 - math.sin(a) * 250, 52 - 10 * math.sin(a)))
    cm = mask(W, H, lambda d, sc: blob(d, sc, circles))
    glow(img, cm, GOLD, 26, 1.0)
    paint(img, cm, vgrad(img.size, (255, 245, 205), GOLD_DEEP))
    top = ImageChops.subtract(cm, ImageChops.offset(cm, 0, 12 * SS))
    paint(img, blur(top, 4), WHITE, 0.7)
    rnd = random.Random(4)
    for _ in range(26):
        x, y, r = rnd.uniform(170, 600), rnd.uniform(130, 330), rnd.uniform(2, 5)
        sm = mask(W, H, lambda d, sc: d.ellipse([(x - r) * sc, (y - r) * sc, (x + r) * sc, (y + r) * sc], fill=255))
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
    grad = Image.new("RGBA", img.size)
    hg = Image.new("RGBA", (W, 1))
    for px in range(W):
        t = px / (W - 1)
        c = tuple(int(a + (b - a) * t) for a, b in zip((205, 248, 255), (236, 214, 255)))
        hg.putpixel((px, 0), c + (255,))
    grad.alpha_composite(hg.resize(img.size))
    paint(img, tm, grad)
    shine = ImageChops.multiply(tm, vgrad(img.size, (255, 255, 255), (0, 0, 0)).getchannel("R"))
    paint(img, shine, WHITE, 0.5)
    # wind swoosh underline
    pts = bezier((90, 420), (700, 380), (1320, 330), 40)
    sw = mask(W, H, lambda d2, sc: d2.line([(px * sc, py * sc) for px, py in pts], fill=255, width=10 * sc, joint="curve"))
    glow(img, sw, VIOLET, 10, 1.0)
    paint(img, sw, vgrad(img.size, CYAN, VIOLET))
    save(img, "logo", W // 2, H // 2)


# ---------------------------------------------------------------- crowd specials + reactions

def twister():
    """Storm special: a spinning violet funnel with debris. Drawn upright; the game wobbles and flips it."""
    W, H = 256, 384
    img = canvas(W, H)
    pts_l, pts_r = [], []
    for i in range(21):
        t = i / 20
        y = 20 + t * 340
        half = 110 * (1 - t) ** 1.4 + 8
        wob = math.sin(t * 9) * 10 * (1 - t)
        pts_l.append((128 - half + wob, y))
        pts_r.append((128 + half + wob, y))
    fm = mask(W, H, lambda d, sc: d.polygon([(x * sc, y * sc) for x, y in pts_l + pts_r[::-1]], fill=255))
    glow(img, fm, VIOLET, 14, 0.9)
    paint(img, fm, vgrad(img.size, (150, 120, 220), (60, 40, 110)))
    # spiral bands
    for k in range(7):
        y0 = 40 + k * 46
        t = (y0 - 20) / 340
        half = 110 * (1 - t) ** 1.4 + 8
        band = mask(W, H, lambda d, sc: d.arc([(128 - half) * sc, (y0 - 14) * sc, (128 + half) * sc, (y0 + 14) * sc], 10, 170, fill=255, width=5 * sc))
        paint(img, ImageChops.multiply(blur(band, 1), fm), (230, 210, 255), 0.75)
    # debris and sparks
    rnd = random.Random(11)
    for _ in range(14):
        x, y, r = rnd.uniform(40, 216), rnd.uniform(30, 300), rnd.uniform(3, 7)
        dm = mask(W, H, lambda d, sc: d.ellipse([(x - r) * sc, (y - r) * sc, (x + r) * sc, (y + r) * sc], fill=255))
        paint(img, dm, (255, 240, 170) if rnd.random() < 0.3 else (90, 70, 140), 0.9)
    save(img, "twister", W, H, fade=10)


def reaction(name, draw_fn, c1, c2, features=None):
    W = H = 128
    img = canvas(W, H)
    m = mask(W, H, draw_fn)
    glow(img, m, c1, 8, 1.0)
    paint(img, m, vgrad(img.size, c1, c2))
    top = ImageChops.subtract(m, ImageChops.offset(m, 0, 6 * SS))
    paint(img, blur(top, 2), WHITE, 0.5)
    if features:
        paint(img, mask(W, H, features), NAVY)
    save(img, "react_" + name, W, H, fade=6)


def reactions():
    def fire(d, sc):
        d.polygon(bezier((64 * sc, 8 * sc), (110 * sc, 60 * sc), (96 * sc, 104 * sc)) +
                  bezier((96 * sc, 104 * sc), (64 * sc, 132 * sc), (32 * sc, 104 * sc)) +
                  bezier((32 * sc, 104 * sc), (18 * sc, 64 * sc), (48 * sc, 40 * sc)) +
                  bezier((48 * sc, 40 * sc), (56 * sc, 60 * sc), (64 * sc, 8 * sc)), fill=255)
    reaction("fire", fire, (255, 236, 120), (255, 90, 60))

    def heart(d, sc):
        d.ellipse([14 * sc, 20 * sc, 66 * sc, 72 * sc], fill=255)
        d.ellipse([62 * sc, 20 * sc, 114 * sc, 72 * sc], fill=255)
        d.polygon([(18 * sc, 58 * sc), (110 * sc, 58 * sc), (64 * sc, 112 * sc)], fill=255)
    reaction("heart", heart, (255, 150, 200), (230, 60, 140))

    def star(d, sc):
        pts = []
        for i in range(10):
            a = -math.pi / 2 + i * math.pi / 5
            r = 56 if i % 2 == 0 else 24
            pts.append(((64 + r * math.cos(a)) * sc, (68 + r * math.sin(a)) * sc))
        d.polygon(pts, fill=255)
    reaction("star", star, (255, 245, 170), GOLD_DEEP)

    def wow(d, sc):
        d.ellipse([10 * sc, 10 * sc, 118 * sc, 118 * sc], fill=255)

    def wow_face(d, sc):
        d.ellipse([38 * sc, 40 * sc, 54 * sc, 60 * sc], fill=255)
        d.ellipse([74 * sc, 40 * sc, 90 * sc, 60 * sc], fill=255)
        d.ellipse([52 * sc, 72 * sc, 76 * sc, 100 * sc], fill=255)
    reaction("wow", wow, (180, 240, 255), (60, 160, 240), wow_face)


def feather():
    """Today's Golden Feather: a curved quill with a bright vane, a darker shaft and a soft gold halo."""
    W, H = 128, 256
    img = canvas(W, H)
    left = bezier((64, 18), (8, 90), (52, 232))
    right = bezier((52, 232), (122, 120), (64, 18))
    vm = mask(W, H, lambda d, sc: d.polygon([(x * sc, y * sc) for x, y in left + right], fill=255))
    glow(img, vm, GOLD, 13, 1.3)
    paint(img, vm, vgrad(img.size, (255, 240, 170), GOLD_DEEP))
    # barbs: thin darker notches across the vane
    for k in range(9):
        y = 50 + k * 19
        bm = mask(W, H, lambda d, sc: d.line([(58 * sc, y * sc), (20 * sc, (y + 16) * sc)], fill=255, width=2 * sc))
        paint(img, ImageChops.multiply(blur(bm, 0.6), vm), (200, 110, 30), 0.55)
        bm = mask(W, H, lambda d, sc: d.line([(62 * sc, (y - 6) * sc), (104 * sc, (y + 6) * sc)], fill=255, width=2 * sc))
        paint(img, ImageChops.multiply(blur(bm, 0.6), vm), (200, 110, 30), 0.45)
    shaft = bezier((64, 14), (54, 120), (50, 248))
    sm = mask(W, H, lambda d, sc: d.line([(x * sc, y * sc) for x, y in shaft], fill=255, width=4 * sc))
    paint(img, sm, (255, 250, 220))
    rim = ImageChops.subtract(vm, ImageChops.offset(vm, 4 * SS, 4 * SS))
    paint(img, blur(rim, 1.5), WHITE, 0.6)
    # a glossy stripe down the left vane and a twinkle at the tip, so it reads as treasure at a glance
    gloss = mask(W, H, lambda d, sc: d.line([(x * sc, y * sc) for x, y in bezier((56, 40), (30, 100), (46, 190))], fill=255, width=6 * sc))
    paint(img, ImageChops.multiply(blur(gloss, 2), vm), WHITE, 0.7)
    tw = mask(W, H, lambda d, sc: d.polygon([(x * sc, y * sc) for x, y in
              [(80, 8), (84, 22), (98, 26), (84, 30), (80, 44), (76, 30), (62, 26), (76, 22)]], fill=255))
    glow(img, tw, (255, 240, 180), 5, 1.4)
    paint(img, tw, WHITE)
    save(img, "feather", W, H)


if __name__ == "__main__":
    print("UPDRAFT art ->", os.path.abspath(OUT))
    for f in range(3):
        flyer(f)
        flyer(f, with_face=False)
    faces()
    ring("ring", CYAN, (16, 90, 170), CYAN)
    ring("ring_gold", GOLD, (170, 90, 20), GOLD)
    storm_cloud()
    for i in range(3):
        puff(i)
    bolt()
    sparkle()
    soft_dot()
    streak()
    aurora()
    summit_gate()
    sky_fade()
    ui_panel()
    ui_frame()
    ui_pill()
    ui_ring()
    icon_tail()
    icon_storm()
    icon_phone()
    logo()
    twister()
    reactions()
    feather()
