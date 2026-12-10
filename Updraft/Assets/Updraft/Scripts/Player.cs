using UnityEngine;

namespace Updraft
{
    // The flyer. Tap to flap (costs stamina), hold to glide, steer left/right.
    public class Player : MonoBehaviour
    {
        const float BodyScale = 2.4f;   // sprite is 1 unit wide (wingspan); body hitbox stays ~1 unit
        public Vector2 Velocity;
        public float Stamina;
        public float Stun;
        public float MaxY;
        public float GravityScale = 1;   // Feather Day
        public float SizeMult = 1;       // secret callsigns BIG / TNY (visual only)
        public bool Rainbow;             // secret callsign RGB
        Color _tint = Color.white;

        SpriteRenderer _body, _glow;
        TrailRenderer _trail;
        float _regen, _squash, _flapAnim, _bob;
        Sprite[] _frames;

        // The wisp's face lives on its own layer so it can react: joy on a boost, ><  when hit, a nervous glance when
        // a secret is close (squall and updraft alike, so it hints without telling), and a blink now and then.
        SpriteRenderer _face;
        Sprite _idle, _blink, _joy, _hurt, _wary;
        float _joyT, _blinkT = 3, _waryUntil;
        public void Wary() => _waryUntil = Time.time + 0.2f;

        public static Player Create(Transform parent, Sprite bodyOverride)
        {
            var go = new GameObject("Flyer");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Player>();
            // Faceless body frames + face layer when the art has them; else the classic frames with the smile baked in.
            var faceless = bodyOverride ? null : Resources.Load<Sprite>("Art/flyer_body_0");
            p._frames = bodyOverride ? new[] { bodyOverride, bodyOverride, bodyOverride }
                : faceless ? new[] { faceless, Resources.Load<Sprite>("Art/flyer_body_1"), Resources.Load<Sprite>("Art/flyer_body_2") }
                : new[] { Art.Flyer(0), Art.Flyer(1), Art.Flyer(2) };
            p._glow = Art.Spr("Glow", go.transform, Art.Soft, new Color(0.6f, 0.95f, 1f, 0.55f), 3.4f, 9);
            p._body = Art.Spr("Body", go.transform, p._frames[1], Color.white, BodyScale, 10);
            if (faceless)
            {
                p._idle = Resources.Load<Sprite>("Art/face_idle");
                p._blink = Resources.Load<Sprite>("Art/face_blink");
                p._joy = Resources.Load<Sprite>("Art/face_joy");
                p._hurt = Resources.Load<Sprite>("Art/face_hurt");
                p._wary = Resources.Load<Sprite>("Art/face_wary");
                var face = new GameObject("Face");
                face.transform.SetParent(p._body.transform, false);
                p._face = face.AddComponent<SpriteRenderer>();
                p._face.sprite = p._idle;
                p._face.sharedMaterial = p._body.sharedMaterial;
                p._face.sortingOrder = 11;
            }
            p._trail = go.AddComponent<TrailRenderer>();
            p._trail.time = 0.55f;
            p._trail.widthCurve = AnimationCurve.Linear(0, 0.35f, 1, 0);
            p._trail.colorGradient = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Tuning.TailColor, 0), new GradientColorKey(Color.white, 1) },
                alphaKeys = new[] { new GradientAlphaKey(0.8f, 0), new GradientAlphaKey(0, 1) }
            };
            p._trail.sharedMaterial = p._body.sharedMaterial;
            p._trail.sortingOrder = 8;
            return p;
        }

        public void ResetAt(Vector2 pos)
        {
            transform.position = pos;
            Velocity = Vector2.zero;
            Stamina = Tuning.MaxStamina;
            Stun = 0;
            MaxY = pos.y;
            _trail.Clear();
        }

        // Returns true when a flap actually happened (for sound/fx).
        public bool Tick(float dt, float steer, bool flapPressed, bool flapHeld, Vector2 wind)
        {
            var flapped = false;
            Stun = Mathf.Max(0, Stun - dt);
            var canAct = Stun <= 0;

            _regen += dt;
            if (_regen >= Tuning.StaminaRegen) { _regen = 0; Stamina = Mathf.Min(Tuning.MaxStamina, Stamina + 1); }

            if (canAct && flapPressed && Stamina >= 1)
            {
                Stamina -= 1;
                Velocity.y = Mathf.Min(Mathf.Max(Velocity.y, 0) + Tuning.FlapImpulse, Tuning.MaxRise);
                _squash = 1;
                _flapAnim = 0.22f;
                flapped = true;
            }

            var gliding = canAct && flapHeld && Velocity.y < 0;
            Velocity.y -= (gliding ? Tuning.GlideGravity : Tuning.Gravity) * GravityScale * dt;
            if (gliding) Velocity.y = Mathf.Max(Velocity.y, Tuning.GlideMaxFall);

            var target = canAct ? steer * Tuning.SteerMax : 0;
            Velocity.x = Mathf.MoveTowards(Velocity.x, target, Tuning.SteerAccel * dt);

            var pos = (Vector2)transform.position + (Velocity + wind) * dt;
            if (Mathf.Abs(pos.x) > Tuning.HalfWidth) { pos.x = Mathf.Sign(pos.x) * Tuning.HalfWidth; Velocity.x *= -0.4f; }
            if (pos.y < 0) { pos.y = 0; Velocity.y = Mathf.Max(0, Velocity.y); }
            transform.position = pos;
            MaxY = Mathf.Max(MaxY, pos.y);

            // Downstroke on flap, wings spread while gliding, wings up while dropping; lean into steering.
            _flapAnim -= dt;
            _bob += dt * 3;
            var frame = _flapAnim > 0.1f ? 2 : _flapAnim > 0 ? 1 : gliding || Velocity.y > 0 ? 1 : (int)Mathf.Repeat(_bob * 2, 2) * 2;
            _body.sprite = _frames[frame];
            if (_face)
            {
                _joyT -= dt;
                if ((_blinkT -= dt) < -0.12f) _blinkT = Random.Range(2.5f, 5f);
                _face.sprite = Stun > 0 ? _hurt : _joyT > 0 ? _joy : Time.time < _waryUntil ? _wary : _blinkT < 0 ? _blink : _idle;
            }
            _squash = Mathf.MoveTowards(_squash, 0, dt * 6);
            _body.transform.localRotation = Quaternion.Euler(0, 0, -Velocity.x * 3f);
            _body.transform.localPosition = new Vector3(0, Mathf.Sin(_bob) * 0.06f, 0);
            _body.transform.localScale = new Vector3(BodyScale * SizeMult * (1 + _squash * 0.12f), BodyScale * SizeMult * (1 - _squash * 0.1f), 1);
            _glow.transform.localScale = Vector3.one * 3.4f * SizeMult;
            _body.color = Stun > 0 && Mathf.Repeat(Stun, 0.16f) < 0.08f ? new Color(1, 0.5f, 0.9f) : Rainbow ? Color.HSVToRGB(Mathf.Repeat(_bob * 0.12f, 1), 0.45f, 1) : _tint;
            _glow.color = new Color(0.6f, 0.95f, 1f, 0.25f + 0.1f * Stamina);
            return flapped;
        }

        public void SetTint(Color c)
        {
            _tint = c;
            _body.color = c;
        }

        // Trail heats up with the ring combo: cyan -> gold -> hot pink.
        public void SetHeat(int combo)
        {
            var c = combo >= 4 ? new Color(1f, 0.45f, 0.75f) : combo >= 2 ? Tuning.Gold : Tuning.TailColor;
            _trail.colorGradient = new Gradient
            {
                colorKeys = Rainbow ? RainbowKeys : new[] { new GradientColorKey(c, 0), new GradientColorKey(Color.white, 1) },
                alphaKeys = new[] { new GradientAlphaKey(0.85f, 0), new GradientAlphaKey(0, 1) }
            };
            _trail.widthMultiplier = 1 + combo * 0.15f;
        }

        static readonly GradientColorKey[] RainbowKeys =
        {
            new(new Color(1f, 0.45f, 0.5f), 0), new(new Color(1f, 0.85f, 0.35f), 0.25f), new(new Color(0.45f, 1f, 0.6f), 0.5f),
            new(new Color(0.4f, 0.75f, 1f), 0.75f), new(new Color(0.8f, 0.55f, 1f), 1)
        };

        public void Boost(float power = Tuning.RingBoost)
        {
            Velocity.y = Mathf.Max(Velocity.y, power);
            _joyT = 0.7f;
            Stamina = Tuning.MaxStamina;
            _squash = 1;
        }

        public void Hit(float stun, float knockDown, int staminaLoss)
        {
            Stun = Mathf.Max(Stun, stun);
            Velocity.y = Mathf.Min(Velocity.y, -knockDown);
            Stamina = Mathf.Max(0, Stamina - staminaLoss);
        }
    }
}
