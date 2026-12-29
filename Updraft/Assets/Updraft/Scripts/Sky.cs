using UnityEngine;

namespace Updraft
{
    // "Today's sky": one modifier per event day (from the date seed), so a 3-day booth plays three different games.
    // Staff can switch it live from the dashboard.
    public class SkyModifier
    {
        public string Name, Blurb;
        public float GoldChance;          // share of natural thermals that spawn golden (double style)
        public float CloudScale = 1;      // natural storm cloud count multiplier
        public float GravityScale = 1;
        public float AltitudeMult = 1;    // altitude part of the score
        public int StormFromLayer = 5;    // natural lightning starts here
        // The win line of the crowd bet, in metres: Tailwind wins if the flyer passes it. Each sky has its own, set near
        // the median climb of a beginner bot there, so neither side starts ahead (measured with -soak, see README).
        public int Par = 3000;
        public float ParY => Par / Tuning.MetersPerUnit;
    }

    public static class Sky
    {
        public static readonly SkyModifier[] All =
        {
            new() { Name = "GOLDEN HOUR", Blurb = "Golden thermals everywhere · double style", GoldChance = 0.4f },
            new() { Name = "STORM SEASON", Blurb = "Angrier skies · altitude scores x1.25", CloudScale = 1.5f, StormFromLayer = 3, AltitudeMult = 1.25f, Par = 2600 },
            new() { Name = "FEATHER DAY", Blurb = "Light air · everyone flies higher", GoldChance = 0.1f, GravityScale = 0.85f, Par = 3100 },
        };

        public static SkyModifier ForDay(int dateSeed) => All[Mathf.Abs(dateSeed) % All.Length];

        public static SkyModifier ByName(string name)
        {
            foreach (var m in All)
                if (m.Name == name) return m;
            return null;
        }
    }

    // Wisp colours picked after the callsign. Tints over the white sprite, trail keeps its combo heat.
    // Booth rumours: three secret callsigns change the flyer's look. Cosmetic only, hitbox and score are untouched.
    public static class Secrets
    {
        public static string For(string callsign) => callsign switch
        {
            "BIG" => "BIG HEAD MODE", "TNY" => "TINY MODE", "RGB" => "RAINBOW MODE", _ => null
        };
    }

    public static class Skins
    {
        public static readonly string[] Names = { "SKY", "SUNBURST", "BLOSSOM", "MINT" };
        public static readonly Color[] Tints =
        {
            Color.white, new(1f, 0.84f, 0.45f), new(1f, 0.62f, 0.86f), new(0.62f, 1f, 0.82f)
        };
    }
}
