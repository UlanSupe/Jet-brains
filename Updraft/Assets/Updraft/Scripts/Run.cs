using System.Collections.Generic;
using UnityEngine;

namespace Updraft
{
    // One flight's skill stats: ring combo chain, close calls, style points, and the badges they earn.
    // Pure C# so the scoring rules are unit-tested.
    public class RunStats
    {
        public const float ComboWindow = 4f;   // seconds to reach the next ring and keep the chain
        public const int MaxComboLevel = 5;

        public const int FeatherPoints = 100;
        public int Rings, Hits, CloseCalls, Combo, MaxCombo, Style, CrowdDrops;   // CrowdDrops: drops the line threw this flight
        public bool Feather;
        float _lastRing = -99;

        // Returns the style points this ring was worth.
        public int Ring(float t, bool gold = false)
        {
            Combo = t - _lastRing <= ComboWindow ? Mathf.Min(Combo + 1, MaxComboLevel) : 1;
            _lastRing = t;
            Rings++;
            MaxCombo = Mathf.Max(MaxCombo, Combo);
            var pts = 10 * Combo * (gold ? 2 : 1);
            Style += pts;
            return pts;
        }

        public int CloseCall()
        {
            CloseCalls++;
            var pts = 15 * Mathf.Max(1, Combo);
            Style += pts;
            return pts;
        }

        public int FoundFeather()
        {
            if (Feather) return 0;
            Feather = true;
            Style += FeatherPoints;
            return FeatherPoints;
        }

        public void Hit()
        {
            Hits++;
            Combo = 0;
        }

        public void Tick(float t)
        {
            if (Combo > 0 && t - _lastRing > ComboWindow) Combo = 0;
        }

        public float ComboLeft(float t) => Combo == 0 ? 0 : Mathf.Clamp01(1 - (t - _lastRing) / ComboWindow);

        public static List<string> Badges(RunStats s, int layer, bool summit, bool beatGhost)
        {
            var b = new List<string>();
            if (summit) b.Add("CLOUD NINE");
            if (beatGhost) b.Add("GHOSTBUSTER");
            if (s.Hits == 0 && layer >= 3) b.Add("UNTOUCHABLE");
            if (s.MaxCombo >= MaxComboLevel) b.Add("COMBO KING");
            if (s.Rings >= 8) b.Add("THERMAL SURFER");
            if (s.CloseCalls >= 3) b.Add("DAREDEVIL");
            if (s.Hits >= 3 && layer >= 5) b.Add("STORM SURVIVOR");
            if (s.CrowdDrops >= 10) b.Add("CROWD FAVOURITE");
            if (s.Feather) b.Add("FEATHER FINDER");
            return b;
        }
    }
}
