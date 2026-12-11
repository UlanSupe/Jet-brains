using System.Collections.Generic;
using UnityEngine;

namespace Updraft
{
    // -democrowd (or ?democrowd in a browser): four bot phones play CHARGE & DROP inside the game, so the crowd
    // mechanic shows with no relay and no phones. Their names start with DEMO so nobody mistakes them for people.
    public class DemoCrowd
    {
        static readonly (int id, string name, string team)[] Bots =
        {
            (-1, "DEMO Ember", Crowd.Tail), (-2, "DEMO Rook", Crowd.Storm), (-3, "DEMO Nova", Crowd.Tail), (-4, "DEMO Kite", Crowd.Storm),
        };
        readonly float[] _next = { 1.2f, 1.9f, 2.6f, 3.3f };
        readonly System.Random _rng = new(7);

        public List<(int id, int lane, bool perfect)> Tick(float dt, Vector2 flyer, Vector2 velocity, Crowd crowd)
        {
            var drops = new List<(int, int, bool)>();
            for (var i = 0; i < Bots.Length; i++)
            {
                var (id, name, team) = Bots[i];
                if (!crowd.Members.ContainsKey(id)) crowd.Join(id, name, team);
                if ((_next[i] -= dt) > 0) continue;
                _next[i] = 2.2f + (float)_rng.NextDouble() * 1.6f;
                // Read the flyer like a person would: where it's drifting. Storm half the time blocks the escape lane.
                var lane = Drops.LaneOf(flyer.x + velocity.x * Tuning.DropLead);
                if (team == Crowd.Storm && _rng.NextDouble() < 0.5) lane = Mathf.Clamp(lane + (_rng.NextDouble() < 0.5 ? -1 : 1), 0, Tuning.Lanes - 1);
                drops.Add((id, lane, _rng.NextDouble() < 0.3));
            }
            return drops;
        }
    }
}
