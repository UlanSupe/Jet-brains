using System;
using System.Collections.Generic;
using System.Linq;

namespace Updraft
{
    public class CrowdMember
    {
        public int Id;
        public string Name;
        public string Team;      // "tail" | "storm"
        public int Points;       // points this run
        public int Total;        // points across the day (crowd leaderboard)
        public int Drops;        // drops thrown this flight
        public bool Prophet;     // called the flyer's altitude right this flight
        public float LastDrop = float.NegativeInfinity;
    }

    // CHARGE & DROP: a phone charges its ring and flicks into one of three lanes above the flyer.
    // Tailwind drops a thermal, Storm a thundercloud; a PERFECT charge drops a bigger one.
    public class Drop
    {
        public int Id, Owner;
        public string Team, By;
        public int Lane;          // 0 left, 1 centre, 2 right: fixed thirds of the sky
        public bool Perfect;
    }

    public static class Drops
    {
        public static float LaneX(int lane) => (lane - 1) * Tuning.LaneWidth;
        public static int LaneOf(float x) => Math.Clamp((int)Math.Floor((x + Tuning.HalfWidth) / Tuning.LaneWidth), 0, Tuning.Lanes - 1);

        // How far above the flyer a drop lands: where it will be in DropLead seconds at its current climb.
        public static float Ahead(float vy) => Math.Clamp(Math.Max(0, vy) * Tuning.DropLead, Tuning.DropMinAhead, Tuning.DropMaxAhead);

        // Points for the thrower when the drop does its job on the flyer.
        public static int Points(Drop d) => d.Team == Crowd.Storm ? (d.Perfect ? 16 : 10) : (d.Perfect ? 14 : 8);
    }

    // The queue's side of the game. Pure C#: the booth screen feeds it relay messages; it takes the drops,
    // runs CALL IT and scores the crowd at the end of a run. A real phone is never refused.
    public class Crowd
    {
        public const string Tail = "tail", Storm = "storm";

        public readonly Dictionary<int, CrowdMember> Members = new();

        // CALL IT: before take-off the crowd predicts how high the flyer gets.
        public static readonly string[] Brackets = { "LAYER 1-3", "LAYER 4-5", "LAYER 6-7", "LAYER 8-9" };
        public readonly Dictionary<int, int> Predictions = new();
        public bool PredictionsOpen { get; private set; }
        public static int Bracket(int layer) => layer <= 3 ? 0 : layer <= 5 ? 1 : layer <= 7 ? 2 : 3;

        public void OpenPredictions() { Predictions.Clear(); PredictionsOpen = true; }
        public void ClosePredictions() => PredictionsOpen = false;

        public void Predict(int id, int option)
        {
            if (PredictionsOpen && Members.ContainsKey(id) && option >= 0 && option < Brackets.Length) Predictions[id] = option;
        }

        // Call before Award(): prophets get their bonus inside this flight's points.
        public List<CrowdMember> AwardPredictions(int layer)
        {
            var hit = Bracket(layer);
            var prophets = new List<CrowdMember>();
            foreach (var (id, opt) in Predictions)
                if (opt == hit && Members.TryGetValue(id, out var m)) { m.Prophet = true; m.Points += 20; prophets.Add(m); }
            return prophets;
        }

        int _dropId;

        // Sky spirits are bot phones (negative ids) that play a side nobody in the line is playing. They throw and
        // score like phones, but never count as people: not in team counts, boards, badges or over a person as MVP.
        public static bool IsSpirit(int id) => id < 0;
        public IEnumerable<CrowdMember> People => Members.Values.Where(m => !IsSpirit(m.Id));
        public int Count(string team) => People.Count(m => m.Team == team);
        public string[] EmptySides() => new[] { Tail, Storm }.Where(t => Count(t) == 0).ToArray();

        // A flick from a phone. Null for an unknown phone, a lane that doesn't exist, or a second drop faster than
        // any real charge (only a script can do that: the phone itself never sends one).
        public Drop TryDrop(int id, int lane, bool perfect, float now)
        {
            if (!Members.TryGetValue(id, out var m) || lane < 0 || lane >= Tuning.Lanes || now - m.LastDrop < Tuning.DropMinInterval) return null;
            m.LastDrop = now;
            m.Drops++;
            return new Drop { Id = ++_dropId, Owner = id, Team = m.Team, By = m.Name, Lane = lane, Perfect = perfect };
        }

        public CrowdMember Credit(Drop d, int points)
        {
            if (!Members.TryGetValue(d.Owner, out var m)) return null;
            m.Points += points;
            return m;
        }

        public CrowdMember Join(int id, string name, string team)
        {
            if (!Members.TryGetValue(id, out var m)) Members[id] = m = new CrowdMember { Id = id };
            m.Name = name;
            m.Team = team == Storm ? Storm : Tail;
            return m;
        }

        public void Leave(int id) => Members.Remove(id);

        public static string Verdict(float maxY, float parY) => maxY >= parY ? Tail : Storm;

        // Winning side gets a flat bonus; everyone keeps what their drops earned.
        public void Award(string verdict)
        {
            foreach (var m in Members.Values)
            {
                if (m.Team == verdict && m.Drops > 0) m.Points += 10;
                m.Total += m.Points;
            }
        }

        public CrowdMember Mvp(string team) =>
            Members.Values.Where(m => m.Team == team && m.Points > 0)
                .OrderBy(m => IsSpirit(m.Id)).ThenByDescending(m => m.Points).ThenByDescending(m => m.Drops).FirstOrDefault();

        public void ResetRun()
        {
            foreach (var m in Members.Values) { m.Points = m.Drops = 0; m.Prophet = false; m.LastDrop = float.NegativeInfinity; }
            Predictions.Clear();
            PredictionsOpen = false;
        }
    }
}
