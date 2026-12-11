using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Updraft
{
    // Sky spirits: bot phones that play CHARGE & DROP for any side nobody in the line is playing, so a flyer who walks
    // up alone still meets a crowd (both sides), and a lone Tailwind phone still has a Storm to beat. -democrowd (or
    // ?democrowd in a browser) puts them on both sides every flight. Their names start with "Sky" and they never
    // count as people (see Crowd.IsSpirit).
    public class DemoCrowd
    {
        static readonly (int id, string name, string team)[] Bots =
        {
            (-1, "Sky Ember", Crowd.Tail), (-2, "Sky Rook", Crowd.Storm), (-3, "Sky Nova", Crowd.Tail), (-4, "Sky Kite", Crowd.Storm),
        };
        public string[] Sides = { };   // the sides the spirits play this flight
        readonly float[] _next = { 1.2f, 1.9f, 2.6f, 3.3f };
        readonly System.Random _rng = new(7);

        public List<(int id, int lane, bool perfect)> Tick(float dt, Vector2 flyer, Vector2 velocity, Crowd crowd)
        {
            var drops = new List<(int, int, bool)>();
            for (var i = 0; i < Bots.Length; i++)
            {
                var (id, name, team) = Bots[i];
                if (!Sides.Contains(team)) continue;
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
