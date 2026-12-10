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

        public const float VoteEvery = 15f;
        public const float VoteOpenSeconds = 6f;
        public const float FirstVoteAt = 10f;

        public const float FinalSeconds = 10f;   // Final Gust: the crowd's taps push the flyer directly
        public const float FinalMaxLift = 9f;
        public const int SpecialPoints = 25;     // wind points a phone earns this flight before its Jet Stream / Twister unlocks

        // THE LINE KNOWS: every phone holds a hand of cards and plays them onto the sky ahead of the flyer.
        public const float EnergyMax = 10, EnergyStart = 5, EnergyRegen = 0.8f;   // per phone, per second
        public const float PlayMinAhead = 4.5f, PlayMaxAhead = 17f;              // where cards may land above the flyer
        public const float PlayHalfWidth = 7.5f, PlaySpacing = 2.2f;
        public const float SkyBelow = 4f, SkyAbove = 24f;                         // the slice of sky the phones see
        // Live cards a team may hold at once: a big team can't carpet the sky.
        // ponytail: tuned against the autopilot and the crowd sim (3 phones a side); retune after a real booth test.
        public static int TeamCap(int members) => Mathf.Min(6, 2 + members / 2);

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
