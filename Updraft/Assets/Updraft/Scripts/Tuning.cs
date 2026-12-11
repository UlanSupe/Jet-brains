using UnityEngine;

namespace Updraft
{
    // Every gameplay number in one place, so a booth tuning pass is one file.
    public static class Tuning
    {
        public const float RunSeconds = 75f;
        public const int Layers = 9;
        public const float LayerHeight = 60f;
        public const float SummitY = Layers * LayerHeight;
        public const float MetersPerUnit = 10f;        // 540 units -> 5,400 m summit
        public const float HalfWidth = 8f;             // playfield is x in [-8, 8]

        public const float Gravity = 13f;
        public const float GlideGravity = 4f;
        public const float GlideMaxFall = -3f;
        public const float FlapImpulse = 8.5f;
        public const float MaxRise = 13f;
        public const int MaxStamina = 4;
        public const float StaminaRegen = 0.45f;        // seconds per pip
        public const float SteerAccel = 34f;
        public const float SteerMax = 8.5f;

        public const float RingBoost = 18f;
        public const float StunSeconds = 0.8f;

        public const float FinalSeconds = 10f;   // FINAL 10: every phone's perfect band doubles

        // CHARGE & DROP: charge the ring, flick into one of three lanes above the flyer. The phone judges its own timing.
        // ponytail: tuned against the autopilot and the crowd sim; retune after a real booth test.
        public const int Lanes = 3;
        public const float LaneWidth = HalfWidth * 2 / Lanes;
        public const float DropLead = 1.75f;                        // seconds ahead of the flyer a drop lands
        public const float DropMinAhead = 6f, DropMaxAhead = 20f;   // ...kept inside the phone's view
        // The green zone opens 0.6 s after the press, so no real charge flicks faster; anything quicker is a script.
        public const float DropMinInterval = 0.3f;
        public const float DropCloudSting = 0.75f;                  // a phone's cloud stuns for this share of a sky cloud's stun
        public const int DropsPerTeam = 6;                          // live drops ahead of the flyer; a 7th retires the oldest
        public const float SkyBelow = 4f, SkyAbove = 24f;                         // the slice of sky the phones see

        // Tailwind wins the crowd bet if the flyer passes half the sky.
        public const float ParY = SummitY * 0.5f;

        public static int LayerOf(float y) => Mathf.Clamp(Mathf.FloorToInt(y / LayerHeight) + 1, 1, Layers);
        public static int Meters(float y) => Mathf.Max(0, Mathf.RoundToInt(y * MetersPerUnit));

        public static readonly string[] LayerNames =
        {
            "MISTFIELD", "DRIZZLE DECK", "CUMULUS REACH", "GALE SHELF", "THUNDERHEAD",
            "HAIL SPIRE", "AURORA VEIL", "STRATOS", "CLOUD NINE"
        };

        public static readonly Color[] LayerSky =
        {
            new(0.62f, 0.77f, 0.91f), new(0.50f, 0.66f, 0.85f), new(0.37f, 0.53f, 0.79f),
            new(0.29f, 0.41f, 0.71f), new(0.23f, 0.29f, 0.58f), new(0.18f, 0.21f, 0.47f),
            new(0.16f, 0.14f, 0.38f), new(0.10f, 0.09f, 0.25f), new(0.05f, 0.04f, 0.14f)
        };

        public static Color SkyAt(float y)
        {
            var f = Mathf.Clamp(y / LayerHeight - 0.5f, 0, Layers - 1);
            var i = Mathf.FloorToInt(f);
            return Color.Lerp(LayerSky[i], LayerSky[Mathf.Min(i + 1, Layers - 1)], f - i);
        }

        public static readonly Color TailColor = new(0.37f, 0.88f, 1f);
        public static readonly Color StormColor = new(0.78f, 0.49f, 1f);
        public static readonly Color Gold = new(1f, 0.82f, 0.35f);
    }
}
