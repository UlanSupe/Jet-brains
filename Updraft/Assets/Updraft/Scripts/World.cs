using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Updraft
{
    // The sky: nine layers generated from the day's seed (so everyone, and the ghost, flies the same sky),
    // plus whatever the crowd throws in. Owns collisions between the flyer and everything up here,
    // and the camera-attached sky rig (gradient, stars, aurora, per-layer weather, speed lines).
    public class World : MonoBehaviour
    {
        // Drop: the phone drop this came from (null = the sky's own). Size scales a thermal's reach and lift.
        class Ring { public Transform T; public Vector2 P; public bool Gold; public float Size = 1; public Drop Drop; public bool Alive = true; }
        class Cloud { public Transform T; public Vector2 Home; public Vector2 P; public float R, Phase, Amp; public bool Homing, Near, Touched, Rewarded; public Drop Drop; public bool Alive = true; }
        class Strike { public float X, Warn, Flash; public SpriteRenderer Warning, Bolt; public bool Fired; }
        class Decor { public Transform T; public float BaseY, K; }
        class Mote { public SpriteRenderer Sr; public Vector2 P; public float Seed; }

        public event Action<Vector2, bool, string> RingTaken;   // pos, gold, by
        public event Action<Vector2> CloudHit;
        public event Action<Vector2> Zapped;                    // y = NaN when the bolt missed
        public event Action<int> LayerEntered;
        public event Action<Vector2> CloseCall;    // skimmed past a storm cloud or a lightning bolt untouched
        public event Action<Vector2> FeatherTaken;
        public event Action<Drop, Vector2> DropHit;                 // a phone's drop did its job on the flyer

        public Sprite RingSprite, CloudSprite;   // optional inspector overrides

        readonly List<Ring> _rings = new();
        readonly List<Cloud> _clouds = new();
        readonly List<Strike> _strikes = new();
        readonly List<Decor> _decor = new();
        SpriteRenderer[] _laneGuides;
        int _seed, _generated, _layer;
        float _time, _naturalStrike;
        Random _fxRng = new(1);

        // sky rig (children of the camera)
        Transform _rig;
        SpriteRenderer _skyTop;
        readonly List<Mote> _stars = new(), _weather = new(), _speed = new();
        SpriteRenderer[] _aurora;
        int _weatherLayer = -1;

        public Vector2 Wind { get; private set; }
        Transform _feather;
        Vector2 _featherP;
        public SkyModifier Modifier = Sky.All[0];

        public void ResetSky(int seed)
        {
            foreach (Transform c in transform) Destroy(c.gameObject);
            _rings.Clear(); _clouds.Clear(); _strikes.Clear(); _decor.Clear(); _laneGuides = null;
            _feather = null;
            _seed = seed; _generated = 0; _layer = 1; _time = 0; _naturalStrike = 6;
            _fxRng = new Random(seed);
        }

        public void Tick(float dt, float focusY, Player player)
        {
            _time += dt;
            while (_generated < Tuning.Layers && _generated < Tuning.LayerOf(focusY) + 1) Generate(++_generated);

            var layer = Tuning.LayerOf(player ? player.transform.position.y : focusY);
            if (layer > _layer) { _layer = layer; LayerEntered?.Invoke(layer); }

            var sway = Mathf.Sin(_time * 0.35f) * Mathf.Max(0, _layer - 2) * 0.45f;
            Wind = new Vector2(sway, 0);

            foreach (var d in _decor) d.T.position = new Vector3(d.T.position.x, d.BaseY + focusY * d.K, 0);

            var pp = player ? (Vector2)player.transform.position : new Vector2(0, focusY);
            foreach (var c in _clouds)
            {
                if (!c.Alive) continue;
                if (c.Homing) c.Home.x = Mathf.MoveTowards(c.Home.x, pp.x, dt * 1.2f);
                c.P = c.Home + new Vector2(Mathf.Sin(_time * 0.8f + c.Phase) * c.Amp, Mathf.Cos(_time * 0.6f + c.Phase) * 0.3f);
                c.T.position = c.P;
                c.T.localScale = new Vector3(1 + Mathf.Sin(_time * 2 + c.Phase) * 0.03f, 1 - Mathf.Sin(_time * 2 + c.Phase) * 0.03f, 1);
                if (!player) continue;
                var dist = (pp - c.P).magnitude;
                if (player.Stun <= 0 && dist < c.R * 0.8f)
                {
                    c.Touched = true;
                    // A phone's cloud stings but doesn't floor the flyer: a crowd of Storm phones must slow a climb,
                    // never stop it (the booth player still has to get somewhere in 75 s).
                    if (c.Drop != null) player.Hit(Tuning.StunSeconds * Tuning.DropCloudSting, 5, 1);
                    else player.Hit(Tuning.StunSeconds, 6, 1);
                    CloudHit?.Invoke(pp);
                    // A phone's cloud strikes once and bursts, so a few clouds can't pin the flyer in place.
                    if (c.Drop != null)
                    {
                        c.Alive = false;
                        c.T.gameObject.SetActive(false);
                        DropHit?.Invoke(c.Drop, pp);
                        continue;
                    }
                }
                // Close call: climb past a storm cloud with it right beside you, without touching it.
                if (dist < c.R * 1.3f) c.Near = true;
                if (c.Near && !c.Touched && !c.Rewarded && pp.y > c.P.y + c.R * 0.9f) { c.Rewarded = true; CloseCall?.Invoke(pp); }
            }

            foreach (var r in _rings)
            {
                if (!r.Alive) continue;
                r.T.localScale = Vector3.one * (2.3f * r.Size + Mathf.Sin(_time * 4 + r.P.y) * 0.08f);
                if (player && (pp - r.P).magnitude < 1.3f * r.Size)
                {
                    r.Alive = false;
                    r.T.gameObject.SetActive(false);
                    player.Boost(Tuning.RingBoost * (r.Drop is { Perfect: true } ? 1.3f : 1));
                    RingTaken?.Invoke(r.P, r.Gold, r.T.name);
                    if (r.Drop != null) DropHit?.Invoke(r.Drop, r.P);
                }
            }

            if (_feather)
            {
                _feather.position = _featherP + Vector2.up * (Mathf.Sin(_time * 2) * 0.25f);
                _feather.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_time * 1.5f) * 18);
                if (player && (pp - _featherP).magnitude < 1.4f)
                {
                    Destroy(_feather.gameObject);
                    _feather = null;
                    player.Boost();
                    FeatherTaken?.Invoke(_featherP);
                }
            }

            // Natural lightning from the Thunderhead up; telegraphed so it's dodgeable.
            if (player && _layer >= Modifier.StormFromLayer && (_naturalStrike -= dt) <= 0)
            {
                _naturalStrike = Mathf.Max(2.5f, 12f - _layer);
                AddStrike(pp.x + (float)(_fxRng.NextDouble() * 6 - 3), 1.1f);
            }

            for (var i = _strikes.Count - 1; i >= 0; i--)
            {
                var s = _strikes[i];
                s.Warning.transform.position = new Vector3(s.X, focusY, 0);
                s.Bolt.transform.position = new Vector3(s.X, focusY, 0);
                if (!s.Fired)
                {
                    s.Warn -= dt;
                    s.Warning.color = new Color(1, 0.95f, 0.6f, 0.1f + 0.22f * Mathf.Repeat(_time * 6, 1));
                    if (s.Warn > 0) continue;
                    s.Fired = true;
                    s.Flash = 0.3f;
                    s.Warning.enabled = false;
                    if (player && Mathf.Abs(pp.x - s.X) < 0.9f)
                    {
                        player.Hit(1.1f, 9, 2);
                        Zapped?.Invoke(pp);
                    }
                    else
                    {
                        Zapped?.Invoke(new Vector2(s.X, float.NaN));
                        if (player && Mathf.Abs(pp.x - s.X) < 2.4f) CloseCall?.Invoke(pp);
                    }
                }
                s.Flash -= dt;
                s.Bolt.color = new Color(1, 1, 1, Mathf.Clamp01(s.Flash * 4));
                s.Bolt.flipX = Mathf.Repeat(_time * 30, 2) > 1;   // flicker
                if (s.Flash <= 0) { Destroy(s.Warning.gameObject); Destroy(s.Bolt.gameObject); _strikes.RemoveAt(i); }
            }

            _rings.RemoveAll(r => Cull(r.T, r.P.y, focusY));
            _clouds.RemoveAll(c => Cull(c.T, c.P.y, focusY));
        }

        static bool Cull(Transform t, float y, float focusY)
        {
            if (y > focusY - 30) return false;
            Destroy(t.gameObject);
            return true;
        }

        void Generate(int layer)
        {
            var rng = new Random(_seed * 97 + layer);
            var y0 = (layer - 1) * Tuning.LayerHeight;
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            var rings = Mathf.Max(3, 7 - layer / 2);
            for (var i = 0; i < rings; i++)
                AddRing(new Vector2(R(-6.5f, 6.5f), y0 + Tuning.LayerHeight * (i + R(0.2f, 0.8f)) / rings + (layer == 1 ? 6 : 0)), R(0, 1) < Modifier.GoldChance, null);

            var clouds = layer == 1 ? 0 : Mathf.RoundToInt((1 + layer * 0.8f) * Modifier.CloudScale);
            for (var i = 0; i < clouds; i++)
                AddCloud(new Vector2(R(-7, 7), y0 + Tuning.LayerHeight * (i + R(0.1f, 0.9f)) / clouds), R(1.3f, 2.1f), R(0.5f, 2.5f), false, null);

            var tint = Color.Lerp(Color.white, Tuning.LayerSky[layer - 1], 0.35f + layer * 0.04f);
            for (var i = 0; i < 6; i++)
            {
                var k = R(0.25f, 0.65f);
                var a = Mathf.Lerp(0.35f, 0.12f, (layer - 1) / 8f) * (1 - k * 0.6f);
                var sr = Art.Spr("Puff", transform, CloudSprite ? CloudSprite : Art.Puff(i % 3), new Color(tint.r, tint.g, tint.b, a), R(9, 16), -20 - (int)(k * 10));
                sr.flipX = R(0, 1) > 0.5f;
                var baseY = (y0 + R(0, Tuning.LayerHeight)) * (1 - k);
                sr.transform.position = new Vector3(R(-18, 18), baseY, 0);
                _decor.Add(new Decor { T = sr.transform, BaseY = baseY, K = k });
            }

            // Today's Golden Feather: one per day in layer 3-7, tucked against a wall. Same spot all day.
            if (layer == 3 + _seed % 5)
            {
                _featherP = new Vector2((_seed / 5 % 2 == 0 ? -1 : 1) * (Tuning.HalfWidth - 0.9f), y0 + Tuning.LayerHeight * R(0.3f, 0.7f));
                var f = Art.Spr("GoldenFeather", transform, Art.Feather, Color.white, 1.6f, 6);
                f.transform.position = _featherP;
                _feather = f.transform;
            }

            if (layer > 1) Marker(y0, $"LAYER {layer}  ·  {Tuning.LayerNames[layer - 1]}", new Color(1, 1, 1, 0.55f));
            if (layer == Tuning.Layers)
            {
                var gate = Art.Spr("SummitGate", transform, Art.SummitGate, Color.white, 17, -4);
                gate.transform.position = new Vector3(0, Tuning.SummitY + 3.5f, 0);
                Marker(Tuning.SummitY, "CLOUD NINE  ·  SUMMIT", Tuning.Gold);
            }
        }

        void Marker(float y, string text, Color c)
        {
            for (var x = -Tuning.HalfWidth; x <= Tuning.HalfWidth; x += 0.8f)
            {
                var dash = Art.Spr("Dash", transform, Art.Pixel, new Color(c.r, c.g, c.b, c.a * 0.6f), 1, -5);
                dash.transform.position = new Vector3(x, y, 0);
                dash.transform.localScale = new Vector3(0.4f, 0.05f, 1);
            }
            var t = Art.Label(transform, text, c, 5, -5);
            t.font = Art.Display;
            t.characterSpacing = 8;
            t.transform.position = new Vector3(0, y + 0.8f, 0);
        }

        public void AddRing(Vector2 p, bool gold, string by, Drop drop = null, float size = 1)
        {
            var sr = Art.Spr(by ?? "", transform, RingSprite ? RingSprite : gold ? Art.GoldRing : Art.Ring, Color.white, 2.3f * size, 5);
            sr.transform.position = p;
            if (by != null) Tag(sr.transform, by, Tuning.TailColor);
            _rings.Add(new Ring { T = sr.transform, P = p, Gold = gold, Size = size, Drop = drop });
        }

        // A phone's drop lands in its lane: a thermal for Tailwind, a thundercloud for Storm, bigger when PERFECT,
        // signed with who threw it. A team past its limit loses its oldest drop instead of being refused.
        public Vector2 DropIn(Drop d, Vector2 at)
        {
            var tail = d.Team == Crowd.Tail;
            var live = tail ? _rings.Where(r => r.Alive && r.Drop != null && r.P.y > at.y - 25).Select(r => r.Drop.Id).ToList()
                            : _clouds.Where(c => c.Alive && c.Drop != null && c.P.y > at.y - 25).Select(c => c.Drop.Id).ToList();
            if (live.Count >= Tuning.DropsPerTeam) Retire(live.Min());
            // Never on top of another drop: a busy lane stacks upward instead of piling into one unreadable blob.
            for (var tries = 0; tries < 6 && Crowded(at); tries++) at.y += 2.6f;
            if (tail) AddRing(at, d.Perfect, d.By, d, d.Perfect ? 1.6f : 1.3f);   // PERFECT lift is gold: worth double to the flyer too
            else AddCloud(at, d.Perfect ? 2.1f : 1.45f, d.Perfect ? 1.2f : 0.5f, d.Perfect, d.By, d);
            return at;
        }

        bool Crowded(Vector2 p)
        {
            foreach (var r in _rings) if (r.Alive && r.Drop != null && (r.P - p).sqrMagnitude < 2.4f * 2.4f) return true;
            foreach (var c in _clouds) if (c.Alive && c.Drop != null && (c.P - p).sqrMagnitude < 2.4f * 2.4f) return true;
            return false;
        }

        void Retire(int dropId)
        {
            foreach (var r in _rings) if (r.Alive && r.Drop?.Id == dropId) { r.Alive = false; r.T.gameObject.SetActive(false); }
            foreach (var c in _clouds) if (c.Alive && c.Drop?.Id == dropId) { c.Alive = false; c.T.gameObject.SetActive(false); }
        }

        // A Storm drop waiting just ahead in the flyer's path: the wisp looks nervous (it's a hint the flyer can read).
        public bool StormAhead(Vector2 p)
        {
            foreach (var c in _clouds)
                if (c.Alive && c.Drop != null && c.P.y > p.y && c.P.y < p.y + 9 && Mathf.Abs(c.P.x - p.x) < 3) return true;
            return false;
        }

        // The three lanes the phones throw into, faint above the flyer during a run.
        public void ShowLanes(float flyerY, bool on)
        {
            if (_laneGuides == null)
            {
                _laneGuides = new SpriteRenderer[Tuning.Lanes - 1];
                for (var i = 0; i < _laneGuides.Length; i++) _laneGuides[i] = Art.Spr("Lane", transform, Art.Streak, Color.clear, 1, -6);
            }
            for (var i = 0; i < _laneGuides.Length; i++)
            {
                var g = _laneGuides[i];
                g.transform.position = new Vector3(-Tuning.HalfWidth + Tuning.LaneWidth * (i + 1), flyerY + 13, 0);
                g.transform.localScale = new Vector3(0.12f, 22, 1);
                g.color = new Color(1, 1, 1, on ? 0.16f : 0);
            }
        }

        // The phones' sky map: [kind, x*10, y*10, size*10] per object near the flyer. Kinds: 0 Tailwind thermal,
        // 1 Storm cloud (+10 when PERFECT), 5 sky ring, 6 sky cloud, 7 gold ring.
        public void WriteSky(List<int> o, Vector2 f)
        {
            bool Near(Vector2 p) => p.y > f.y - Tuning.SkyBelow && p.y < f.y + Tuning.SkyAbove;
            void Add(int kind, Vector2 p, float size) { o.Add(kind); o.Add(Mathf.RoundToInt(p.x * 10)); o.Add(Mathf.RoundToInt(p.y * 10)); o.Add(Mathf.RoundToInt(size * 10)); }
            foreach (var r in _rings) if (r.Alive && Near(r.P)) Add(r.Drop == null ? (r.Gold ? 7 : 5) : r.Drop.Perfect ? 10 : 0, r.P, r.Size);
            foreach (var c in _clouds) if (c.Alive && Near(c.P)) Add(c.Drop == null ? 6 : c.Drop.Perfect ? 11 : 1, c.P, c.R / 1.5f);
        }

        public void AddCloud(Vector2 p, float r, float amp, bool homing, string by, Drop drop = null)
        {
            var root = new GameObject(by ?? "StormCloud").transform;
            root.SetParent(transform, false);
            root.position = p;
            var body = Art.Spr("Body", root, CloudSprite ? CloudSprite : Art.StormCloud, Color.white, r * 2.4f, 3);
            body.flipX = _fxRng.NextDouble() > 0.5;
            if (by != null) Tag(root, by, Tuning.StormColor, -r * 0.9f);
            _clouds.Add(new Cloud { T = root, Home = p, P = p, R = r, Amp = amp, Phase = (float)_fxRng.NextDouble() * 6, Homing = homing, Drop = drop });
        }

        static void Tag(Transform parent, string by, Color c, float y = -1.5f)
        {
            var t = Art.Label(parent, by, c, 3.4f, 20);
            t.transform.localPosition = new Vector3(0, y / Mathf.Max(0.01f, parent.localScale.y), 0);
            t.transform.localScale = Vector3.one / Mathf.Max(0.01f, parent.localScale.x);
        }

        public void AddStrike(float x, float warn)
        {
            var warning = Art.Spr("StrikeWarn", transform, Art.Pixel, Color.clear, 1, 30);
            warning.transform.localScale = new Vector3(0.5f, 44, 1);
            var bolt = Art.Spr("Bolt", transform, Art.Bolt, Color.clear, 2.6f, 31);
            bolt.transform.localScale = new Vector3(2.6f, 3f, 1);
            _strikes.Add(new Strike { X = Mathf.Clamp(x, -Tuning.HalfWidth, Tuning.HalfWidth), Warn = warn, Warning = warning, Bolt = bolt });
        }

        public float? NearestRingAbove(Vector2 p)
        {
            Ring best = null;
            foreach (var r in _rings)
                if (r.Alive && r.P.y > p.y - 1 && r.P.y < p.y + 14 && (best == null || (r.P - p).sqrMagnitude < (best.P - p).sqrMagnitude)) best = r;
            return best?.P.x;
        }

        // --- Sky rig -----------------------------------------------------------------------------
        // Two-colour gradient (camera clear colour + tinted fade sprite), stars from Stratos up,
        // aurora around layer 7, weather that changes per layer, speed lines when the flyer rockets.
        public void UpdateSky(Camera cam, float camY, Player player, float dt)
        {
            if (_rig == null) BuildRig(cam);
            var view = cam.orthographicSize;
            cam.backgroundColor = Tuning.SkyAt(camY - 12);
            _skyTop.color = Tuning.SkyAt(camY + 40);

            var starA = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Tuning.LayerHeight * 5.5f, Tuning.LayerHeight * 7.5f, camY));
            foreach (var s in _stars)
            {
                var y = Mathf.Repeat(s.P.y - camY * 0.08f + view, view * 2.2f) - view * 1.1f;
                s.Sr.transform.localPosition = new Vector3(s.P.x, y, 20);
                s.Sr.color = new Color(1, 1, 1, starA * (0.45f + 0.55f * Mathf.Sin(_time * (1.5f + s.Seed) + s.Seed * 10)));
            }

            var auroraA = Mathf.InverseLerp(Tuning.LayerHeight * 5.4f, Tuning.LayerHeight * 6.4f, camY) * (1 - Mathf.InverseLerp(Tuning.LayerHeight * 7.6f, Tuning.LayerHeight * 8.6f, camY));
            for (var i = 0; i < _aurora.Length; i++)
            {
                _aurora[i].color = new Color(1, 1, 1, auroraA * (0.55f + 0.25f * Mathf.Sin(_time * 0.5f + i * 2)));
                _aurora[i].transform.localPosition = new Vector3(Mathf.Sin(_time * 0.1f + i) * 3, 2 + i * 4 - (camY * 0.05f % 3), 19);
            }

            WeatherTick(Tuning.LayerOf(camY - 3), view, dt);
            SpeedLines(player, dt);
        }

        void BuildRig(Camera cam)
        {
            _rig = new GameObject("SkyRig").transform;
            _rig.SetParent(cam.transform, false);
            _skyTop = Art.Spr("SkyTop", _rig, Art.SkyFade, Color.white, 1, -100);
            _skyTop.transform.localPosition = new Vector3(0, 0, 30);
            _skyTop.transform.localScale = new Vector3(60, cam.orthographicSize * 2.2f / 64f, 1);   // sky_fade is 1x64 units

            var rnd = new Random(7);
            for (var i = 0; i < 110; i++)
            {
                var big = i % 9 == 0;
                var sr = Art.Spr("Star", _rig, big ? Art.Sparkle : Art.Soft, Color.clear, big ? 0.5f : (float)(0.1 + rnd.NextDouble() * 0.18), -95);
                _stars.Add(new Mote { Sr = sr, P = new Vector2((float)(rnd.NextDouble() * 40 - 20), (float)(rnd.NextDouble() * 24 - 12)), Seed = (float)rnd.NextDouble() * 3 });
            }
            _aurora = new SpriteRenderer[2];
            for (var i = 0; i < 2; i++)
            {
                _aurora[i] = Art.Spr("Aurora", _rig, Art.Aurora, Color.clear, 44, -90);
                _aurora[i].flipX = i == 1;
            }
            for (var i = 0; i < 60; i++) _weather.Add(new Mote { Sr = Art.Spr("Weather", _rig, Art.Streak, Color.clear, 1, -15), Seed = (float)rnd.NextDouble() });
            for (var i = 0; i < 14; i++) _speed.Add(new Mote { Sr = Art.Spr("Speed", transform.parent, Art.Streak, Color.clear, 1, 6), Seed = (float)rnd.NextDouble() });
        }

        // Per-layer ambience: motes (calm), rain (Drizzle), gusts (Gale), sparks (Thunderhead), hail (Hail Spire).
        void WeatherTick(int layer, float view, float dt)
        {
            var kind = layer switch { 2 => 1, 4 => 2, 5 => 3, 6 => 4, _ => 0 };
            if (kind != _weatherLayer)
            {
                _weatherLayer = kind;
                var rnd = new Random(kind);
                foreach (var m in _weather) m.P = new Vector2((float)(rnd.NextDouble() * 34 - 17), (float)(rnd.NextDouble() * view * 2.4 - view * 1.2));
            }
            foreach (var m in _weather)
            {
                Vector2 v; Vector3 scale; float rot; Color c;
                switch (kind)
                {
                    case 1: v = new Vector2(-4, -26); scale = new Vector3(0.09f, 0.16f, 1); rot = -9; c = new Color(0.85f, 0.93f, 1, 0.35f); break;
                    case 2: v = new Vector2(Mathf.Sign(Wind.x + 0.01f) * (22 + m.Seed * 10), 0); scale = new Vector3(0.07f, 0.3f + m.Seed * 0.2f, 1); rot = 90; c = new Color(1, 1, 1, 0.22f); break;
                    case 3: v = new Vector2(0, 3 + m.Seed * 3); scale = new Vector3(0.12f, 0.03f, 1); rot = 0; c = new Color(0.9f, 0.7f, 1, 0.5f * (0.5f + 0.5f * Mathf.Sin(_time * 8 + m.Seed * 20))); break;
                    case 4: v = new Vector2(-1.5f, -15 - m.Seed * 6); scale = new Vector3(0.1f, 0.03f, 1); rot = 0; c = new Color(0.9f, 0.97f, 1, 0.7f); break;
                    default: v = new Vector2(Mathf.Sin(_time * 0.5f + m.Seed * 9) * 0.4f, 0.8f + m.Seed); scale = new Vector3(0.08f, 0.012f, 1); rot = 0; c = new Color(1, 1, 1, 0.25f); break;
                }
                m.P += v * dt;
                m.P.x = Mathf.Repeat(m.P.x + 17, 34) - 17;
                m.P.y = Mathf.Repeat(m.P.y + view * 1.2f, view * 2.4f) - view * 1.2f;
                m.Sr.transform.localPosition = new Vector3(m.P.x, m.P.y, 15);
                m.Sr.transform.localScale = scale;
                m.Sr.transform.localRotation = Quaternion.Euler(0, 0, rot);
                m.Sr.color = c;
            }
        }

        void SpeedLines(Player player, float dt)
        {
            var speed = player && player.gameObject.activeSelf ? Mathf.InverseLerp(10, 17, player.Velocity.y) : 0;
            foreach (var m in _speed)
            {
                if (speed <= 0) { m.Sr.color = Color.clear; continue; }
                m.P.y -= dt * 40;
                if (m.P.y < -6) m.P = new Vector2((m.Seed - 0.5f) * 5, 4 + m.Seed * 3);
                m.Sr.transform.position = player.transform.position + (Vector3)m.P;
                m.Sr.transform.localScale = new Vector3(0.05f, 0.25f, 1);
                m.Sr.color = new Color(1, 1, 1, 0.5f * speed);
            }
        }
    }
}
