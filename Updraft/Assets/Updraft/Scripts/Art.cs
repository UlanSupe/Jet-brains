using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Updraft
{
    // Sprites come from Resources/Art (drawn by tools/make_art.py, or hand-painted replacements with the same
    // names). Anything missing falls back to a generated placeholder so the game always runs.
    public static class Art
    {
        static readonly Dictionary<string, Sprite> Cache = new();

        public static Sprite Get(string name, Sprite fallback = null)
        {
            if (Cache.TryGetValue(name, out var s)) return s;
            s = Resources.Load<Sprite>("Art/" + name);
            return Cache[name] = s ? s : fallback ? fallback : Soft;
        }

        public static Sprite Flyer(int frame) => Get("flyer_" + frame, Gen("flyer", 128, FlyerShape));
        public static Sprite Ring => Get("ring", Gen("ring", 128, (u, v) => Edge(0.16f - Mathf.Abs(Len(u, v) - 0.78f), 0.03f)));
        public static Sprite GoldRing => Get("ring_gold", Ring);
        public static Sprite StormCloud => Get("storm_cloud", Gen("cloud", 192, CloudShape));
        public static Sprite Puff(int i) => Get("puff_" + i, Gen("cloud", 192, CloudShape));
        public static Sprite Bolt => Get("bolt", Pixel);
        public static Sprite Sparkle => Get("sparkle", Soft);
        public static Sprite Streak => Get("streak", Pixel);
        public static Sprite Aurora => Get("aurora", Soft);
        public static Sprite SummitGate => Get("summit_gate", Soft);
        public static Sprite SkyFade => Get("sky_fade", Pixel);
        public static Sprite Twister => Get("twister", StormCloud);
        public static Sprite Feather => Get("feather", Sparkle);
        public static Sprite Reaction(string r) => Get("react_" + r, Sparkle);
        public static Sprite Soft => Gen("soft", 128, (u, v) => Mathf.Pow(Mathf.Clamp01(1 - Len(u, v)), 2f));
        public static Sprite Pixel => Gen("pixel", 4, (_, _) => 1);

        // --- generated fallbacks -----------------------------------------------------------------
        static float Len(float u, float v) => Mathf.Sqrt(u * u + v * v);
        static float Edge(float d, float soft) => Mathf.Clamp01(d / soft);

        static float FlyerShape(float u, float v)
        {
            var w = Mathf.Lerp(0.75f, 0.12f, (v + 1) / 2);
            return Edge(w - Mathf.Abs(u) - Mathf.Max(0, -v - 0.55f) * 2f, 0.04f) * Edge(1 - Mathf.Abs(v), 0.04f);
        }

        static float CloudShape(float u, float v)
        {
            float d = 0;
            d = Mathf.Max(d, 1 - Len((u + 0.35f) / 0.55f, (v + 0.15f) / 0.55f));
            d = Mathf.Max(d, 1 - Len((u - 0.35f) / 0.55f, (v + 0.15f) / 0.5f));
            d = Mathf.Max(d, 1 - Len(u / 0.6f, (v - 0.2f) / 0.6f));
            return Mathf.Clamp01(d * 6f);
        }

        static Sprite Gen(string key, int size, System.Func<float, float, float> alpha)
        {
            if (Cache.TryGetValue("gen:" + key, out var s)) return s;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = key };
            var px = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha((x + 0.5f) / size * 2 - 1, (y + 0.5f) / size * 2 - 1)) * 255));
            tex.SetPixels32(px);
            tex.Apply();
            return Cache["gen:" + key] = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        // --- fonts: the booth PC's own Segoe UI Black/Bold (never shipped in the repo), else TMP's default ---
        static TMP_FontAsset _display, _body;
        public static TMP_FontAsset Display => _display ??= SystemFont("seguibl.ttf");
        public static TMP_FontAsset Body => _body ??= SystemFont("segoeuib.ttf");

        static TMP_FontAsset SystemFont(string file)
        {
            var path = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Fonts), file);
            TMP_FontAsset font = null;
            if (File.Exists(path)) font = TMP_FontAsset.CreateFontAsset(path, 0, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
            if (font == null) return TMP_Settings.defaultFontAsset;
            if (TMP_Settings.defaultFontAsset) font.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            return font;
        }

        // --- builders ----------------------------------------------------------------------------
        public static SpriteRenderer Spr(string name, Transform parent, Sprite sprite, Color color, float scale, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        public static TextMeshPro Label(Transform parent, string text, Color color, float size, int order)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshPro>();
            t.font = Body;
            t.text = text;
            t.color = color;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.outlineWidth = 0.18f;
            t.outlineColor = new Color32(10, 14, 30, 200);
            t.sortingOrder = order;
            t.rectTransform.sizeDelta = new Vector2(10, 2);
            return t;
        }
    }
}
