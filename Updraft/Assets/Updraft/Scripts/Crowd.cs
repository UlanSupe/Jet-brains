using System;
using System.Collections.Generic;
using System.Linq;

namespace Updraft
{
    public class CrowdMember
    {
        public int Id;
        public string Name;
        public string Team;   // "tail" | "storm"
        public int Gusts;     // taps this run
        public int Points;    // points this run
        public int Total;     // points across the day (crowd leaderboard)
        public bool SpecialUsed;   // one Jet Stream / Twister per flight
        public bool Prophet;       // called the flyer's altitude right this flight
    }

    // The queue's side of the game. Pure C#: the booth screen feeds it relay messages, it decides
    // when a team's meter fills, tallies crowd calls and scores the crowd at the end of a run.
    public class Crowd
    {
        public const string Tail = "tail", Storm = "storm";

        public readonly Dictionary<int, CrowdMember> Members = new();
        public float TailCharge, StormCharge;   // taps toward the next spawn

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

        int _voteId;
        bool _voteOpen;
        readonly Dictionary<int, int> _ballots = new();

        public int Count(string team) => Members.Values.Count(m => m.Team == team);

        // Bigger teams need more taps, so a crowd of 20 can't bury the flyer in storms.
        // ponytail: tuned for 3-10 phones per team at ~6 taps/s (one spawn every ~3 s); retune after a real booth test.
        public float Threshold(string team) => 20 + 8 * Count(team);

        public float Fill(string team) => Math.Min(1f, (team == Tail ? TailCharge : StormCharge) / Threshold(team));

        public CrowdMember Join(int id, string name, string team)
        {
            if (!Members.TryGetValue(id, out var m)) Members[id] = m = new CrowdMember { Id = id };
            m.Name = name;
            m.Team = team == Storm ? Storm : Tail;
            return m;
        }

        public void Leave(int id) => Members.Remove(id);

        // Returns the member whose tap filled their team's meter (that tap spawns something), else null.
        public CrowdMember Gust(int id)
        {
            if (!Members.TryGetValue(id, out var m)) return null;
            m.Gusts++;
            var threshold = Threshold(m.Team);
            if (m.Team == Tail)
            {
                if (++TailCharge < threshold) return null;
                TailCharge = 0;
            }
            else
            {
                if (++StormCharge < threshold) return null;
                StormCharge = 0;
            }
            m.Points += 5;
            return m;
        }

        // Final Gust: taps no longer fill meters, they only count toward the player's gusts.
        public CrowdMember Tap(int id)
        {
            if (!Members.TryGetValue(id, out var m)) return null;
            m.Gusts++;
            return m;
        }

        // A phone that tapped SpecialCharge gusts this flight may fire its team special once.
        public bool TrySpecial(int id, out CrowdMember m)
        {
            if (!Members.TryGetValue(id, out m) || m.SpecialUsed || m.Gusts < Tuning.SpecialCharge) return false;
            m.SpecialUsed = true;
            m.Points += 15;
            return true;
        }

        public int OpenVote()
        {
            _ballots.Clear();
            _voteOpen = true;
            return ++_voteId;
        }

        public bool VoteIsOpen => _voteOpen;

        public void Vote(int id, int voteId, int option)
        {
            if (!_voteOpen || voteId != _voteId || !Members.ContainsKey(id)) return;
            _ballots[id] = option == 1 ? 1 : 0;   // last ballot wins, one per phone
        }

        public (int a, int b) Tally() => (_ballots.Values.Count(v => v == 0), _ballots.Values.Count(v => v == 1));

        // Majority wins; a tie (including nobody voting) is a coin flip.
        public int CloseVote(Random rng)
        {
            _voteOpen = false;
            var (a, b) = Tally();
            return a == b ? rng.Next(2) : a > b ? 0 : 1;
        }

        public static string Verdict(float maxY) => maxY >= Tuning.ParY ? Tail : Storm;

        // Winning side gets a flat bonus plus a share for effort; losers keep spawn points only.
        public void Award(string verdict)
        {
            foreach (var m in Members.Values)
            {
                if (m.Team == verdict) m.Points += 10 + m.Gusts / 2;
                m.Total += m.Points;
            }
        }

        public CrowdMember Mvp(string team) =>
            Members.Values.Where(m => m.Team == team && m.Gusts > 0).OrderByDescending(m => m.Points).ThenByDescending(m => m.Gusts).FirstOrDefault();

        public void ResetRun()
        {
            TailCharge = StormCharge = 0;
            _voteOpen = false;
            _ballots.Clear();
            foreach (var m in Members.Values) { m.Gusts = m.Points = 0; m.SpecialUsed = m.Prophet = false; }
            Predictions.Clear();
            PredictionsOpen = false;
        }
    }
}
