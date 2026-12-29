using System;
using System.IO;
using UnityEngine;

namespace Updraft
{
    // Endurance and balance check: `-soak 200 [-soakOut file.csv] [-skill casual]` lets the autopilot fly N whole booth
    // loops (attract, callsign, flight, results) on a fixed 60 fps game clock, as fast as the PC can go, then quits.
    // One CSV line per flight. Boards stay in memory, so the booth's own scores are never touched.
    public static class Soak
    {
        public static bool On { get; private set; }
        static int _left, _flight, _errors;
        static string _file;

        public static void Begin(int flights, string file)
        {
            On = true;
            _left = flights;
            _file = file;
            QualitySettings.vSyncCount = 0;
            Time.captureDeltaTime = 1f / 60;
            Application.logMessageReceivedThreaded += (_, _, type) => { if (type is LogType.Error or LogType.Exception or LogType.Assert) _errors++; };
            File.WriteAllText(_file, "flight,score,meters,layer,verdict,hits,rings,seconds,wall,heapMB,errors\n");
        }

        public static void Flight(int score, int meters, int layer, string verdict, RunStats s, float seconds)
        {
            var heap = GC.GetTotalMemory(true) / 1048576f;
            File.AppendAllText(_file, FormattableString.Invariant($"{++_flight},{score},{meters},{layer},{verdict},{s.Hits},{s.Rings},{seconds:0.0},{Time.realtimeSinceStartup:0},{heap:0.00},{_errors}\n"));
            if (--_left <= 0) Application.Quit();
        }
    }
}
