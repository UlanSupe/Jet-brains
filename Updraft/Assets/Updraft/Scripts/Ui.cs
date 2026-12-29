using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Updraft
{
    // All screens on one 1920x1080 canvas, laid out in pixels from the top-left (cx, cy = element centre).
    // Left glass panel = the flyer, right glass panel = the crowd, the middle column stays clear for play.
    public class Ui
    {
        public static readonly Color Ink = new(0.94f, 0.96f, 1f);
        public static readonly Color Dim = new(0.62f, 0.68f, 0.86f);
        public static readonly Color Glass = new(0.04f, 0.06f, 0.18f, 0.74f);
        public static readonly Color Navy = new(0.04f, 0.06f, 0.16f);

        // screens
        public CanvasGroup Attract, Initials, Hud, Results, CountdownRoot;
        // attract
        public Image Logo;
        public TextMeshProUGUI Tagline, Prompt, BoardTitle, Board, JoinUrl, CrowdCount, Ghost;
        public RawImage Qr;
        public RectTransform PromptPill;
        // initials
        public TextMeshProUGUI[] Slots = new TextMeshProUGUI[3];
        public Image[] SlotFrames = new Image[3];
        public TextMeshProUGUI SlotUp, SlotDown, InitialsTitle, SkinName, AssistChip;
        public CanvasGroup LettersGroup, SkinsGroup;
        public RectTransform NextPill, AssistPill;
        public Image[] SkinFrames = new Image[4];
        public Image[] SkinWisps = new Image[4];
        public TextMeshProUGUI SkyChip, HudSky;
        // hud: flyer
        public TextMeshProUGUI Time, Altitude, LayerName, GhostDelta, Chase, Combo, Ticker;
        public Image ComboBar;
        public CanvasGroup ComboGroup;
        public Image TimeRing;
        public Image[] Pips = new Image[Tuning.MaxStamina];
        public RectTransform AltTrack, AltPlayer, AltGhost, AltPar;
        // hud: crowd
        public TextMeshProUGUI CrowdHeader, TailCount, StormCount, Feed, VoteTitle, VoteA, VoteB, MiniJoin, Secrets;
        public Image TailBar, StormBar, VoteABar, VoteBBar, VoteTimer;
        public CanvasGroup VotePanel;
        public RawImage MiniQr;
        // overlays
        public TextMeshProUGUI Countdown, Banner;
        public CanvasGroup BannerGroup;
        public Image Flash;
        // results
        public TextMeshProUGUI ResultsKicker, ResultsTitle, ResultsLayer, ResultsStats, ResultsBadges, ResultsVerdict, ResultsPrompt, CardLabel;
        public Image VerdictStrip;
        public RawImage CardQr;

        readonly Dictionary<CanvasGroup, float> _target = new();
        float _t;

        public static Ui Build(Transform parent)
        {
            var ui = new Ui();
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(parent, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1;
            var root = (RectTransform)canvasGo.transform;

            ui.BuildHud(root);
            ui.BuildAttract(root);
            ui.BuildInitials(root);
            ui.BuildResults(root);

            ui.CountdownRoot = Group(root, "Countdown");
            ui.Countdown = Txt(ui.CountdownRoot.transform, 960, 520, 600, 320, 280, Art.Display);
            // The whole tutorial: one line while the numbers count.
            Pill(ui.CountdownRoot.transform, 960, 780, 860, 120, new Color(0.04f, 0.06f, 0.16f, 0.78f));
            Fit(Txt(ui.CountdownRoot.transform, 960, 780, 800, 100, 30, Art.Display)).text =
                "<color=#5ee1ff>TAP</color> to flap   ·   <color=#5ee1ff>HOLD</color> to glide\n<size=75%><color=#c9d4ff>Steer into the rings, stay out of the dark clouds</color></size>";

            var banner = Group(root, "Banner");
            ui.BannerGroup = banner;
            Pill(banner.transform, 960, 150, 760, 88, new Color(0.04f, 0.06f, 0.16f, 0.78f));
            ui.Banner = Txt(banner.transform, 960, 150, 740, 80, 38, Art.Display);
            ui.Banner.characterSpacing = 6;
            banner.alpha = 0;

            ui.BuildOverlays(root);
            ui.Flash = Fill(root, "Flash", new Color(1, 1, 1, 0));
            return ui;
        }

        void BuildHud(RectTransform root)
        {
            Hud = Group(root, "Hud");
            var h = Hud.transform;

            // ---- left: the flyer ----
            var left = Panel(h, 230, 540, 400, 1000);
            Img(left, "RingBg", Art.Get("ui_ring"), 170, 170, 230, 230, new Color(1, 1, 1, 0.08f));
            TimeRing = Img(left, "Ring", Art.Get("ui_ring"), 170, 170, 230, 230, Tuning.TailColor);
            TimeRing.type = Image.Type.Filled;
            TimeRing.fillMethod = Image.FillMethod.Radial360;
            TimeRing.fillOrigin = (int)Image.Origin360.Top;
            TimeRing.fillClockwise = false;
            Time = Txt(left, 170, 160, 220, 120, 96, Art.Display);
            Txt(left, 170, 228, 220, 30, 18, Art.Body, Dim).text = "SECONDS";
            Altitude = Txt(left, 170, 350, 340, 80, 66, Art.Display);
            LayerName = Fit(Txt(left, 170, 418, 270, 60, 22, Art.Body, Dim));   // clear of the altimeter's numbers
            for (var i = 0; i < Pips.Length; i++)
                Pips[i] = Img(left, "Pip", Art.Get("ui_pill"), 170 + (i - 1.5f) * 64, 486, 54, 16, Tuning.TailColor, sliced: true);
            Txt(left, 170, 512, 300, 24, 15, Art.Body, Dim).text = "FLAP ENERGY";
            var combo = new GameObject("Combo", typeof(RectTransform), typeof(CanvasGroup));
            combo.transform.SetParent(left, false);
            Place((RectTransform)combo.transform, 170, 572, 300, 70);
            ComboGroup = combo.GetComponent<CanvasGroup>();
            Combo = Txt(combo.transform, 150, 22, 300, 44, 34, Art.Display, Tuning.Gold);
            ComboBar = Bar(combo.transform, 150, 58, 200, 8, Tuning.Gold);
            ComboGroup.alpha = 0;
            GhostDelta = Txt(left, 170, 660, 320, 80, 24, Art.Body);
            Chase = Fit(Txt(left, 170, 760, 300, 80, 26, Art.Display));
            HudSky = Txt(left, 170, 860, 320, 50, 17, Art.Display, Tuning.Gold);
            Txt(left, 170, 930, 320, 70, 19, Art.Body, Dim).text = "TAP  flap  ·  HOLD  glide\n◄ ► or mouse  steer";

            // altimeter: the whole climb at a glance, with the crowd's bet line
            AltTrack = Img(left, "AltTrack", Art.Get("ui_pill"), 352, 520, 12, 800, new Color(1, 1, 1, 0.12f), sliced: true).rectTransform;
            for (var l = 1; l <= Tuning.Layers; l++)
            {
                var y = 920 - (l - 1) / (float)Tuning.Layers * 800;
                Img(left, "Tick", null, 352, y, 22, 2, new Color(1, 1, 1, 0.25f));
                Txt(left, 324, y - 44, 30, 30, 16, Art.Body, Dim).text = l.ToString();
            }
            AltPar = Img(left, "Par", Art.Get("ui_pill"), 352, 520, 44, 6, Tuning.Gold, sliced: true).rectTransform;
            var parLbl = Txt(AltPar, 0, 0, 70, 20, 12, Art.Body, Tuning.Gold);
            parLbl.text = "WIN LINE";
            parLbl.rectTransform.anchorMin = parLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            parLbl.rectTransform.anchoredPosition = new Vector2(-10, 15);
            AltGhost = Img(left, "AltGhost", Art.Get("ui_ring"), 352, 920, 26, 26, new Color(1, 1, 1, 0.7f)).rectTransform;
            var dot = Img(left, "AltPlayer", Art.Soft, 352, 920, 60, 60, Tuning.TailColor);
            AltPlayer = dot.rectTransform;
            Img(AltPlayer, "Core", Art.Get("ui_ring"), 0, 0, 22, 22, Color.white, centred: true);

            // ---- right: the crowd ----
            var right = Panel(h, 1690, 540, 400, 1000);
            Img(right, "Phone", Art.Get("icon_phone"), 70, 70, 34, 34, Ink);
            CrowdHeader = Txt(right, 245, 70, 290, 50, 30, Art.Display, Ink, TextAlignmentOptions.Left);
            TailCount = TeamRow(right, 160, "icon_tail", "TAILWIND", Tuning.TailColor, out TailBar);
            StormCount = TeamRow(right, 262, "icon_storm", "STORM", Tuning.StormColor, out StormBar);
            Secrets = Txt(right, 200, 338, 360, 34, 22, Art.Display, Tuning.Gold);

            var vote = Panel(right, 200, 485, 360, 250, new Color(0.1f, 0.08f, 0.02f, 0.55f), Tuning.Gold);
            VotePanel = vote.gameObject.AddComponent<CanvasGroup>();
            VoteTitle = Txt(vote, 180, 38, 320, 40, 24, Art.Display, Tuning.Gold);
            VoteTimer = Bar(vote, 180, 68, 300, 6, Tuning.Gold);
            VoteA = Txt(vote, 180, 108, 320, 40, 24, Art.Body, Ink, TextAlignmentOptions.Left);
            VoteABar = Bar(vote, 180, 140, 300, 12, Tuning.TailColor);
            VoteB = Txt(vote, 180, 180, 320, 40, 24, Art.Body, Ink, TextAlignmentOptions.Left);
            VoteBBar = Bar(vote, 180, 212, 300, 12, Tuning.StormColor);

            Feed = Txt(right, 200, 745, 360, 230, 21, Art.Body, Ink, TextAlignmentOptions.Top);
            Feed.lineSpacing = 12;

            var qrCard = Img(right, "QrCard", Art.Get("ui_panel"), 100, 925, 150, 150, Color.white, sliced: true);
            MiniQr = Raw(qrCard.rectTransform, 0, 0, 132, 132);
            MiniJoin = Txt(right, 292, 925, 190, 110, 20, Art.Body, Ink, TextAlignmentOptions.Left);
            MiniJoin.text = "Scan to join\n<color=#9aa6d6>be the wind</color>";
        }

        TextMeshProUGUI TeamRow(RectTransform parent, float y, string icon, string label, Color c, out Image bar)
        {
            Img(parent, "Icon", Art.Get(icon), 44, y, 34, 34, c);
            Txt(parent, 160, y, 200, 40, 24, Art.Display, c, TextAlignmentOptions.Left).text = label;
            var count = Txt(parent, 330, y, 100, 40, 24, Art.Body, Ink, TextAlignmentOptions.Right);
            bar = Bar(parent, 200, y + 42, 320, 14, c);
            return count;
        }

        void BuildOverlays(RectTransform root)
        {
            // Sky announcer ticker under the play column
            Ticker = Txt(root, 960, 1030, 900, 50, 26, Art.Body, Ink);
            Ticker.fontStyle = FontStyles.Italic;
            Ticker.alpha = 0;
        }

        void BuildAttract(RectTransform root)
        {
            Attract = Group(root, "Attract");
            var a = Attract.transform;
            Fill(a, "Dim", new Color(0.02f, 0.03f, 0.1f, 0.35f));
            Img(a, "Halo", Art.Soft, 960, 400, 1500, 820, new Color(0.03f, 0.05f, 0.16f, 0.6f));
            Logo = Img(a, "Logo", Art.Get("logo"), 960, 300, 900, 296, Color.white);
            Logo.preserveAspect = true;
            Tagline = Txt(a, 960, 505, 900, 110, 36, Art.Body);
            Tagline.text = "Climb nine skies in 75 seconds.\n<color=#c9d4ff>Everyone in line is the weather.</color>";

            Pill(a, 960, 640, 760, 54, new Color(1f, 0.82f, 0.35f, 0.16f));
            SkyChip = Fit(Txt(a, 960, 640, 720, 50, 22, Art.Body, Tuning.Gold));
            PromptPill = Img(a, "PromptPill", Art.Get("ui_pill"), 960, 860, 520, 92, Tuning.TailColor, sliced: true).rectTransform;
            Prompt = Fit(Txt(PromptPill, 0, 0, 470, 80, 36, Art.Display, Navy));
            Prompt.rectTransform.anchorMin = Prompt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            Prompt.rectTransform.anchoredPosition = Vector2.zero;
            Prompt.text = "SPACE OR CLICK TO FLY";
            Prompt.characterSpacing = 4;
            Ghost = Txt(a, 960, 950, 900, 40, 22, Art.Body, Dim);

            var board = Panel(a, 230, 540, 400, 780);
            BoardTitle = Txt(board, 200, 64, 360, 50, 26, Art.Display);
            Board = Fit(Txt(board, 200, 420, 352, 600, 27, Art.Body, Ink, TextAlignmentOptions.TopLeft));
            Board.lineSpacing = 18;

            var join = Panel(a, 1690, 540, 400, 780);
            Txt(join, 200, 64, 360, 50, 26, Art.Display).text = "SCAN TO BE THE WIND";
            var card = Img(join, "QrCard", Art.Get("ui_panel"), 200, 270, 310, 310, Color.white, sliced: true);
            Qr = Raw(card.rectTransform, 0, 0, 280, 280);
            var steps = Fit(Txt(join, 200, 520, 340, 170, 22, Art.Body, Ink, TextAlignmentOptions.Left));
            steps.text = "<color=#5ee1ff>1</color>  Scan with your phone camera\n<color=#5ee1ff>2</color>  Pick <color=#5ee1ff>Tailwind</color> or <color=#c77dff>Storm</color>\n<color=#5ee1ff>3</color>  Charge the ring, then tap a lane";
            steps.lineSpacing = 22;
            JoinUrl = Txt(join, 200, 650, 360, 30, 16, Art.Body, Dim);
            JoinUrl.enableAutoSizing = true;
            JoinUrl.fontSizeMin = 10;
            JoinUrl.fontSizeMax = 16;
            CrowdCount = Txt(join, 200, 712, 360, 40, 22, Art.Display, Tuning.TailColor);
        }

        void BuildInitials(RectTransform root)
        {
            Initials = Group(root, "Initials");
            var t = Initials.transform;
            Fill(t, "Dim", new Color(0.02f, 0.03f, 0.1f, 0.7f));
            var card = Panel(t, 960, 540, 780, 660);
            InitialsTitle = Txt(card, 390, 80, 700, 50, 34, Art.Display);
            LettersGroup = SubGroup(card, "Letters");
            var lg = LettersGroup.transform;
            for (var i = 0; i < 3; i++)
            {
                var x = 390 + (i - 1) * 200;
                SlotFrames[i] = Img(lg, "Slot", Art.Get("ui_panel"), x, 285, 168, 210, new Color(1, 1, 1, 0.08f), sliced: true);
                Slots[i] = Txt(lg, x, 290, 168, 200, 150, Art.Display);
            }
            SlotUp = Txt(lg, 390, 152, 60, 40, 30, Art.Body, Tuning.TailColor);
            SlotUp.text = "▲";
            SlotDown = Txt(lg, 390, 418, 60, 40, 30, Art.Body, Tuning.TailColor);
            SlotDown.text = "▼";
            Txt(lg, 390, 498, 700, 40, 21, Art.Body, Dim).text = "type A–Z   ·   ▲ ▼ ◄ ►   ·   or click a letter";

            // Works for both steps, so the whole start can be done with one mouse button or a finger.
            NextPill = Img(card, "Next", Art.Get("ui_pill"), 390, 585, 340, 76, Tuning.TailColor, sliced: true).rectTransform;
            Txt(NextPill, 170, 38, 320, 60, 28, Art.Display, Navy).text = "NEXT";

            SkinsGroup = SubGroup(card, "Skins");
            var sg = SkinsGroup.transform;
            for (var i = 0; i < Skins.Names.Length; i++)
            {
                var x = 390 + (i - 1.5f) * 170;
                SkinFrames[i] = Img(sg, "SkinSlot", Art.Get("ui_panel"), x, 260, 150, 170, new Color(1, 1, 1, 0.08f), sliced: true);
                SkinWisps[i] = Img(sg, "Wisp", Art.Flyer(1), x, 255, 140, 140, Skins.Tints[i]);
                SkinWisps[i].preserveAspect = true;
            }
            SkinName = Txt(sg, 390, 380, 700, 44, 30, Art.Display, Tuning.TailColor);
            AssistChip = Txt(sg, 390, 432, 700, 40, 22, Art.Body, Dim);
            AssistPill = AssistChip.rectTransform;
            Txt(sg, 390, 498, 700, 40, 21, Art.Body, Dim).text = "◄ ► colour   ·   ▼ assist   ·   or click";
        }

        void BuildResults(RectTransform root)
        {
            Results = Group(root, "Results");
            var r = Results.transform;
            Fill(r, "Dim", new Color(0.02f, 0.03f, 0.1f, 0.62f));
            var card = Panel(r, 960, 540, 1120, 780, new Color(0.04f, 0.06f, 0.17f, 0.97f));
            ResultsKicker = Txt(card, 380, 86, 680, 40, 24, Art.Display, Tuning.Gold);
            ResultsKicker.characterSpacing = 8;
            ResultsTitle = Txt(card, 380, 185, 700, 140, 118, Art.Display);
            ResultsLayer = Txt(card, 380, 280, 700, 40, 26, Art.Body, Dim);
            ResultsStats = Fit(Txt(card, 380, 360, 720, 120, 28, Art.Body));
            ResultsStats.lineSpacing = 8;
            ResultsBadges = Txt(card, 380, 462, 720, 60, 18, Art.Display, Tuning.Gold);
            ResultsBadges.characterSpacing = 3;
            VerdictStrip = Img(card, "Verdict", Art.Get("ui_panel"), 380, 560, 640, 140, Tuning.TailColor, sliced: true);
            ResultsVerdict = Fit(Txt(card, 380, 560, 600, 120, 27, Art.Body));
            ResultsPrompt = Txt(card, 380, 700, 700, 40, 22, Art.Body, Dim);

            var qrCard = Img(card, "QrCard", Art.Get("ui_panel"), 900, 330, 300, 300, Color.white, sliced: true);
            CardQr = Raw(qrCard.rectTransform, 0, 0, 270, 270);
            CardLabel = Txt(card, 900, 530, 300, 90, 22, Art.Display);
        }

        // ------------------------------------------------------------------ screen flow

        public void Show(CanvasGroup screen)
        {
            foreach (var g in new[] { Attract, Initials, Hud, Results, CountdownRoot })
            {
                var on = g == screen || (g == Hud && (screen == CountdownRoot || screen == Results));
                _target[g] = on ? 1 : 0;
                if (on && !g.gameObject.activeSelf) { g.gameObject.SetActive(true); g.alpha = 0; }
            }
        }

        // Cross-fades screens and gives new cards a small rise-in; call every frame.
        public void Tick(float dt)
        {
            _t += dt;
            foreach (var (g, target) in _target)
            {
                g.alpha = Mathf.MoveTowards(g.alpha, target, dt * 4);
                if (g.alpha <= 0 && target <= 0 && g.gameObject.activeSelf) g.gameObject.SetActive(false);
                var rt = (RectTransform)g.transform;
                rt.anchoredPosition = new Vector2(0, (1 - g.alpha) * -24);
            }
            Logo.rectTransform.anchoredPosition = new Vector2(960, -300 + Mathf.Sin(_t * 1.3f) * 10);
            PromptPill.localScale = Vector3.one * (1 + Mathf.Sin(_t * 4) * 0.03f);
        }

        public static void SetBar(Image bar, float fill)
        {
            var rt = bar.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Lerp(0.06f, 1, Mathf.Clamp01(fill)), 1);
            bar.enabled = fill > 0.001f;
        }

        // ------------------------------------------------------------------ builders

        static CanvasGroup Group(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var cg = go.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;
            return cg;
        }

        static CanvasGroup SubGroup(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return go.GetComponent<CanvasGroup>();
        }

        static Image Fill(Transform parent, string name, Color c)
        {
            var img = new GameObject(name, typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            img.color = c;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return img;
        }

        // Glass card: tinted rounded panel + hairline frame (brighter on the top edge).
        static RectTransform Panel(Transform parent, float cx, float cy, float w, float h, Color? tint = null, Color? frame = null)
        {
            var p = Img(parent, "Panel", Art.Get("ui_panel"), cx, cy, w, h, tint ?? Glass, sliced: true);
            var f = Img(p.rectTransform, "Frame", Art.Get("ui_frame"), 0, 0, 0, 0, frame.HasValue ? frame.Value * new Color(1, 1, 1, 0.5f) : new Color(1, 1, 1, 0.16f), sliced: true);
            var frt = f.rectTransform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = frt.offsetMax = Vector2.zero;
            return p.rectTransform;
        }

        static void Pill(Transform parent, float cx, float cy, float w, float h, Color c) => Img(parent, "Pill", Art.Get("ui_pill"), cx, cy, w, h, c, sliced: true);

        static Image Bar(Transform parent, float cx, float cy, float w, float h, Color c)
        {
            var track = Img(parent, "Track", Art.Get("ui_pill"), cx, cy, w, h, new Color(1, 1, 1, 0.1f), sliced: true);
            var fill = Img(track.rectTransform, "Fill", Art.Get("ui_pill"), 0, 0, 0, 0, c, sliced: true);
            var rt = fill.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(0, 1); rt.offsetMin = rt.offsetMax = Vector2.zero;
            fill.enabled = false;
            return fill;
        }

        static Image Img(Transform parent, string name, Sprite sprite, float cx, float cy, float w, float h, Color c, bool sliced = false, bool centred = false)
        {
            var img = new GameObject(name, typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = sprite;
            img.color = c;
            img.raycastTarget = false;
            if (sliced) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1.6f; }
            Place(img.rectTransform, cx, cy, w, h, centred);
            return img;
        }

        static RawImage Raw(RectTransform parent, float cx, float cy, float w, float h)
        {
            var img = new GameObject("Qr", typeof(RawImage)).GetComponent<RawImage>();
            img.transform.SetParent(parent, false);
            img.color = Color.clear;
            img.raycastTarget = false;
            Place(img.rectTransform, cx, cy, w, h, centred: true);
            return img;
        }

        static TextMeshProUGUI Txt(Transform parent, float cx, float cy, float w, float h, float size, TMP_FontAsset font, Color? color = null,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = new GameObject("Text", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            t.transform.SetParent(parent, false);
            t.font = font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color ?? Ink;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            Place(t.rectTransform, cx, cy, w, h);
            return t;
        }

        // Never wraps: a line too long for its box shrinks instead.
        static TextMeshProUGUI Fit(TextMeshProUGUI t)
        {
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMin = t.fontSize * 0.6f;
            t.fontSizeMax = t.fontSize;
            return t;
        }

        // Pixel layout from the parent's top-left corner (or its centre when `centred`).
        static void Place(RectTransform rt, float cx, float cy, float w, float h, bool centred = false)
        {
            rt.anchorMin = rt.anchorMax = centred ? new Vector2(0.5f, 0.5f) : new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = centred ? new Vector2(cx, cy) : new Vector2(cx, -cy);
        }
    }
}
