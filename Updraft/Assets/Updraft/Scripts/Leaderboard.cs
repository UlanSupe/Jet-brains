using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Updraft
{
    [Serializable]
    public class ScoreEntry
    {
        public string name;
        public int score;
        public int meters;
        public int layer;
        public string day;   // yyyy-MM-dd, the board resets each event day
    }

    [Serializable]
    public class GhostRun
    {
        public string name;
        public int score;
        public string day;
        public bool pro;
        public List<float> xs = new();
        public List<float> ys = new();

        public const float Step = 0.1f;   // seconds between samples

        public Vector2 At(float t)
        {
            if (xs.Count == 0) return Vector2.zero;
            var f = Mathf.Clamp(t / Step, 0, xs.Count - 1);
            var i = Mathf.FloorToInt(f);
            var j = Mathf.Min(i + 1, xs.Count - 1);
            return Vector2.Lerp(new Vector2(xs[i], ys[i]), new Vector2(xs[j], ys[j]), f - i);
        }

        public float Duration => xs.Count * Step;
    }

    // A friend's flight from the link on their flight card: ?duel=KAI.1840.20261229.1.75.0-90-240
    // (callsign, score, day of the sky, today's-sky index, seconds flown, altitudes in metres). Same sky, their climb as
    // the ghost. Anyone can edit a link, so anything a real flight could not have made is null: the normal game starts.
    public class Duel
    {
        public GhostRun Ghost;
        public int Seed;
        public SkyModifier Sky;

        public static Duel Parse(string link)
        {
            var p = (link ?? "").Split('.');
            if (p.Length != 6 || p[0].Length != 3 || p[0].Any(c => c < 'A' || c > 'Z')) return null;
            if (!int.TryParse(p[1], out var score) || score < 1 || score > 30000) return null;
            if (p[2].Length != 8 || !DateTime.TryParseExact(p[2], "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _)) return null;
            if (!int.TryParse(p[3], out var sky) || sky < 0 || sky >= Updraft.Sky.All.Length) return null;
            if (!int.TryParse(p[4], out var secs) || secs < 5 || secs > Tuning.RunSeconds) return null;
            var path = p[5].Split('-').Select(x => int.TryParse(x, out var m) ? m : -1).ToArray();
            if (path.Length < 2 || path.Length > 80 || path.Any(m => m < 0 || m > Tuning.Meters(Tuning.SummitY) + 100)) return null;

            var g = new GhostRun { name = p[0], score = score };
            var n = Mathf.RoundToInt(secs / GhostRun.Step);
            for (var i = 0; i <= n; i++)
            {
                var f = i / (float)n * (path.Length - 1);
                var j = Mathf.Min((int)f, path.Length - 2);
                g.xs.Add(0);   // the card keeps the climb, not the steering
                g.ys.Add(Mathf.Lerp(path[j], path[j + 1], f - j) / Tuning.MetersPerUnit);
            }
            return new Duel { Ghost = g, Seed = int.Parse(p[2]), Sky = Updraft.Sky.All[sky] };
        }
    }

    [Serializable]
    public class Leaderboard
    {
        public List<ScoreEntry> entries = new();
        public GhostRun bestGhost;
        public GhostRun proGhost;

        public static string Today => DateTime.Now.ToString("yyyy-MM-dd");

        // Inserts the run into today's board and returns its 0-based rank.
        public int Submit(ScoreEntry e)
        {
            e.day ??= Today;
            entries.RemoveAll(x => x.day != e.day);
            entries.Add(e);
            entries.Sort((a, b) => b.score.CompareTo(a.score));
            var rank = entries.IndexOf(e);
            if (entries.Count > 1000) entries.RemoveRange(1000, entries.Count - 1000);   // more flights than a booth day holds
            return rank;
        }

        public IEnumerable<ScoreEntry> Top(int n) => entries.Where(x => x.day == Today).Take(n);

        public int CountToday => entries.Count(x => x.day == Today);

        // The next flyer to overtake: the lowest score on today's board still above this one, null for the leader.
        public ScoreEntry NextAbove(int score)
        {
            var today = Today;
            return entries.LastOrDefault(x => x.day == today && x.score > score);
        }

        // Staff reset from the dashboard: today's board and ghosts start over.
        public void ResetToday()
        {
            entries.RemoveAll(x => x.day == Today);
            bestGhost = null;
            proGhost = null;
        }

        public GhostRun GhostToRace => proGhost is { xs: { Count: > 0 } } ? proGhost
            : bestGhost != null && bestGhost.day == Today ? bestGhost : null;

        static string Path => System.IO.Path.Combine(Application.persistentDataPath, "updraft-board.json");

        public static Leaderboard Load()
        {
            try { return File.Exists(Path) ? JsonUtility.FromJson<Leaderboard>(File.ReadAllText(Path)) ?? new Leaderboard() : new Leaderboard(); }
            catch (Exception ex) { Debug.LogWarning($"Leaderboard unreadable, starting fresh: {ex.Message}"); return new Leaderboard(); }
        }

        // Write to a temp file then swap, so a booth power cut mid-save can't wipe the day's board.
        public void Save()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer) { File.WriteAllText(Path, JsonUtility.ToJson(this)); return; }   // IndexedDB-backed FS: no File.Replace
            var tmp = Path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(this));
            if (File.Exists(Path)) File.Replace(tmp, Path, null);
            else File.Move(tmp, Path);
        }
    }
}
