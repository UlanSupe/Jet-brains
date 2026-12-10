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
        public float Energy = Tuning.EnergyStart;   // spent on cards, refills over time
        public int Plays;          // cards played this flight
        public bool Prophet;       // called the flyer's altitude right this flight
    }

    // The phone's hand. Tailwind helps the flyer, Storm hunts them; secrets never show on the big screen.
    public static class Cards
    {
        public const string Thermal = "thermal", Updraft = "updraft", Flare = "flare", Cloud = "cloud", Squall = "squall", Mirage = "mirage";
        public static readonly string[] TailHand = { Thermal, Updraft, Flare }, StormHand = { Cloud, Squall, Mirage };

        public static int Cost(string card) => card switch { Thermal or Cloud => 2, Updraft or Squall or Mirage => 4, Flare => 5, _ => 99 };
        public static string TeamOf(string card) => Array.IndexOf(TailHand, card) >= 0 ? Crowd.Tail : Array.IndexOf(StormHand, card) >= 0 ? Crowd.Storm : null;

        // Wind points when a card does its job on the flyer.
        public static int Points(string card) => card switch { Thermal => 8, Cloud => 10, Updraft or Squall => 15, Mirage => 20, _ => 0 };
        public const int FlarePointsPerSecret = 5;
    }

    // The queue's side of the game. Pure C#: the booth screen feeds it relay messages, it checks and pays for card
    // plays, tallies crowd calls and scores the crowd at the end of a run.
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

        int _voteId;
        bool _voteOpen;
        readonly Dictionary<int, int> _ballots = new();

        public int Count(string team) => Members.Values.Count(m => m.Team == team);

        public int Cap(string team) => Tuning.TeamCap(Count(team));

        public void Tick(float dt)
        {
            foreach (var m in Members.Values) m.Energy = Math.Min(Tuning.EnergyMax, m.Energy + Tuning.EnergyRegen * dt);
        }

        // Why a play can't happen ("team", "energy", "full"), or null when it can. Placement is the world's call.
        public string CheckPlay(int id, string card, int teamLive, out CrowdMember m)
        {
            if (!Members.TryGetValue(id, out m)) return "team";
            if (Cards.TeamOf(card) != m.Team) return "team";
            if (m.Energy < Cards.Cost(card)) return "energy";
            return teamLive >= Cap(m.Team) ? "full" : null;
        }

        public void Spend(CrowdMember m, string card)
        {
            m.Energy -= Cards.Cost(card);
            m.Plays++;
        }

        public CrowdMember Credit(int id, int points)
        {
            if (!Members.TryGetValue(id, out var m)) return null;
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

        // Final Gust: the last seconds are a tap race; taps count toward the phone's gusts.
        public CrowdMember Tap(int id)
        {
            if (!Members.TryGetValue(id, out var m)) return null;
            m.Gusts++;
            return m;
        }

        // A phone whose cards earned SpecialPoints this flight may fire its team special once.
        public bool TrySpecial(int id, out CrowdMember m)
        {
            if (!Members.TryGetValue(id, out m) || m.SpecialUsed || m.Points < Tuning.SpecialPoints) return false;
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

        // Winning side gets a flat bonus; everyone keeps what their cards earned.
        public void Award(string verdict)
        {
            foreach (var m in Members.Values)
            {
                if (m.Team == verdict && (m.Plays > 0 || m.Gusts > 0)) m.Points += 10;
                m.Total += m.Points;
            }
        }

        public CrowdMember Mvp(string team) =>
            Members.Values.Where(m => m.Team == team && m.Points > 0).OrderByDescending(m => m.Points).ThenByDescending(m => m.Plays).FirstOrDefault();

        public void ResetRun()
        {
            _voteOpen = false;
            _ballots.Clear();
            foreach (var m in Members.Values) { m.Gusts = m.Points = m.Plays = 0; m.SpecialUsed = m.Prophet = false; m.Energy = Tuning.EnergyStart; }
            Predictions.Clear();
            PredictionsOpen = false;
        }
    }
}
