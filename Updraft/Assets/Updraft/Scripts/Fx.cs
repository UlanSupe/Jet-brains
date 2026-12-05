using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Updraft
{
    // Sparks, floating text and camera shake. Pooled sprites, no ParticleSystem asset to configure.
    public class Fx : MonoBehaviour
    {
        class Spark { public SpriteRenderer Sr; public Vector2 V; public float Life, Max; public Color C; }
        class Float { public TextMeshPro T; public float Life; }
        class Riser { public SpriteRenderer Sr; public TextMeshPro Name; public float Life, Seed; }

        readonly List<Spark> _sparks = new();
        readonly List<Float> _floats = new();
        readonly List<Riser> _risers = new();
        float _shake;
        public Vector3 ShakeOffset { get; private set; }

        public void Burst(Vector2 at, Color c, int count, float speed = 6f, float size = 0.35f)
        {
            for (var i = 0; i < count; i++)
            {
                var s = _sparks.Find(x => x.Life <= 0);
                if (s == null) _sparks.Add(s = new Spark { Sr = Art.Spr("spark", transform, Art.Soft, c, size, 50) });
                s.Sr.sprite = i % 3 == 0 ? Art.Sparkle : Art.Soft;
                s.Sr.gameObject.SetActive(true);
                s.Sr.transform.position = at;
                s.Sr.transform.localScale = Vector3.one * size * Random.Range(0.6f, 1.4f);
                s.V = Random.insideUnitCircle.normalized * speed * Random.Range(0.3f, 1f);
                s.Max = s.Life = Random.Range(0.35f, 0.8f);
                s.C = c;
            }
        }

        public void Text(Vector2 at, string text, Color c, float size = 5f)
        {
            var f = _floats.Find(x => x.Life <= 0);
            if (f == null) { _floats.Add(f = new Float { T = Art.Label(transform, "", c, size, 60) }); f.T.font = Art.Display; f.T.characterSpacing = 4; }
            f.T.gameObject.SetActive(true);
            f.T.text = text;
            f.T.color = c;
            f.T.fontSize = size;
            f.T.transform.position = at;
            f.Life = 1.4f;
        }

        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        // A crowd reaction drifting up the screen from the bottom edge, with the sender's name under it.
        public void Rise(Sprite sprite, Vector2 at, string name)
        {
            var r = _risers.Find(x => x.Life <= 0);
            if (r == null)
            {
                _risers.Add(r = new Riser { Sr = Art.Spr("Reaction", transform, sprite, Color.white, 1.3f, 55) });
                r.Name = Art.Label(r.Sr.transform, "", Color.white, 2.4f, 56);
                r.Name.transform.localPosition = new Vector3(0, -0.75f, 0);
                r.Name.transform.localScale = Vector3.one / 1.3f;
            }
            r.Sr.gameObject.SetActive(true);
            r.Sr.sprite = sprite;
            r.Sr.transform.position = at;
            r.Name.text = name;
            r.Life = 2.6f;
            r.Seed = Random.value * 10;
        }

        // Party time: a fountain of multicoloured sparkles.
        public void Confetti(Vector2 at)
        {
            Color[] cols = { Tuning.TailColor, Tuning.StormColor, Tuning.Gold, Color.white, new(1, 0.5f, 0.7f) };
            for (var i = 0; i < 5; i++) Burst(at + Random.insideUnitCircle * 3, cols[i], 14, 12, 0.45f);
        }

        void Update()
        {
            var dt = Time.deltaTime;
            foreach (var s in _sparks)
            {
                if (s.Life <= 0) continue;
                s.Life -= dt;
                s.V *= 1 - 3f * dt;
                s.Sr.transform.position += (Vector3)(s.V * dt);
                s.Sr.transform.Rotate(0, 0, dt * 180);
                var c = s.C;
                c.a = Mathf.Clamp01(s.Life / s.Max);
                s.Sr.color = c;
                if (s.Life <= 0) s.Sr.gameObject.SetActive(false);
            }
            foreach (var f in _floats)
            {
                if (f.Life <= 0) continue;
                f.Life -= dt;
                f.T.transform.position += Vector3.up * (1.5f * dt);
                f.T.alpha = Mathf.Clamp01(f.Life / 0.5f);
                if (f.Life <= 0) f.T.gameObject.SetActive(false);
            }
            foreach (var r in _risers)
            {
                if (r.Life <= 0) continue;
                r.Life -= dt;
                var p = r.Sr.transform.position;
                r.Sr.transform.position = new Vector3(p.x + Mathf.Sin(Time.time * 3 + r.Seed) * dt * 1.2f, p.y + dt * 4.5f, 0);
                r.Sr.transform.localScale = Vector3.one * (1.3f + Mathf.Sin(Time.time * 6 + r.Seed) * 0.08f);
                var a = Mathf.Clamp01(r.Life / 0.6f);
                r.Sr.color = new Color(1, 1, 1, a);
                r.Name.alpha = a;
                if (r.Life <= 0) r.Sr.gameObject.SetActive(false);
            }
            _shake = Mathf.MoveTowards(_shake, 0, dt * 2.5f);
            ShakeOffset = (Vector3)(Random.insideUnitCircle * _shake);
        }
    }
}
