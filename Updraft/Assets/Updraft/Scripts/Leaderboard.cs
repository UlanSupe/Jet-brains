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
            if (entries.Count > 100) entries.RemoveRange(100, entries.Count - 100);
            return rank;
        }

        public IEnumerable<ScoreEntry> Top(int n) => entries.Where(x => x.day == Today).Take(n);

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
