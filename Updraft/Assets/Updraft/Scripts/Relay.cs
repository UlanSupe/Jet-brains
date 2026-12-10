using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Updraft
{
    // Wire format shared with relay/Program.cs and relay/wwwroot/index.html.
    [Serializable] public class InMsg { public string t; public int id; public string name; public string team; public int vid; public int opt; public string r; public string cmd; public string text; public string card; public int x; public int y; public string token; }
    [Serializable] public class StateMsg { public string t = "state"; public string phase; public string player; public int alt; public int layer; public float time; public float tail; public float storm; public int crowd; public int par; public int top; }
    [Serializable] public class VoteOpenMsg { public string t = "vote_open"; public int vid; public string a; public string b; public int secs; }
    [Serializable] public class VoteCloseMsg { public string t = "vote_close"; public int vid; public int winner; }
    [Serializable] public class SpawnMsg { public string t = "spawn"; public int id; public string kind; }
    [Serializable] public class CrowdResult { public int id; public int gusts; public int plays; public int pts; public int total; public int rank; public bool prophet; }
    // The phones' live sky map (tenths of a unit): flyer position and velocity, objects as [kind, x, y, owner] runs,
    // each team's live cards and cap, and how many secrets the big screen isn't showing.
    [Serializable] public class SkyMsg { public string t = "sky"; public float rt; public int fx; public int fy; public int vx; public int vy; public int[] o; public int tl; public int tc; public int sl; public int sc; public int sec; }
    // One phone's own numbers; the relay delivers it to that phone only. e = energy in tenths; why = a refused play.
    [Serializable] public class YouMsg { public string t = "you"; public int id; public int e; public int pts; public bool ok; public string card; public string why; }
    [Serializable] public class WindPost { public string name; public string team; public int pts; public int total; }
    [Serializable] public class RunPost { public string room; public string name; public int score; public int meters; public int layer; public bool summit; public string verdict; public string mvp; public int crowd; public int rank; public string day; public int top; public int par; public int[] path; public WindPost[] winds; public int style; public string[] badges; public string sky; public bool assist; public string token; }
    [Serializable] public class RunPostReply { public string id; }
    [Serializable] public class SpecialMsg { public string t = "special"; public int id; public string kind; public string name; }
    [Serializable] public class PredictOpenMsg { public string t = "predict_open"; public string player; public string[] options; public int secs; }
    [Serializable] public class PredictCloseMsg { public string t = "predict_close"; public int count; }
    [Serializable] public class RunStartMsg { public string t = "run_start"; public string player; }
    [Serializable] public class RunEndMsg { public string t = "run_end"; public string verdict; public string player; public int alt; public CrowdResult[] crowd; }

    // Booth screen <-> relay. Desktop: socket work on a background task. WebGL: the browser's WebSocket via
    // Plugins/WebGL/UpdraftSocket.jslib. Either way the game calls Pump() then drains Inbox on the main thread.
    public class Relay : IDisposable
    {
        public readonly ConcurrentQueue<string> Inbox = new();
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void UpdraftSocketOpen(string url);
        [DllImport("__Internal")] static extern int UpdraftSocketConnected();
        [DllImport("__Internal")] static extern void UpdraftSocketSend(string msg);
        [DllImport("__Internal")] static extern string UpdraftSocketRecv();

        public bool Connected => UpdraftSocketConnected() == 1;
        public Relay(string wsUrl) => UpdraftSocketOpen(wsUrl);
        public void Send(object msg) { if (Connected) UpdraftSocketSend(JsonUtility.ToJson(msg)); }
        public void Pump() { string m; while ((m = UpdraftSocketRecv()) != null) Inbox.Enqueue(m); }
        public void Dispose() { }
#else
        public void Pump() { }
        readonly BlockingCollection<string> _outbox = new(256);
        readonly CancellationTokenSource _cts = new();
        public volatile bool Connected;

        public Relay(string wsUrl) => Task.Run(() => Loop(new Uri(wsUrl)));

        public void Send(object msg)
        {
            if (Connected) _outbox.TryAdd(JsonUtility.ToJson(msg));
        }

        async Task Loop(Uri uri)
        {
            while (!_cts.IsCancellationRequested)
            {
                using var ws = new ClientWebSocket();
                try
                {
                    await ws.ConnectAsync(uri, _cts.Token);
                    Connected = true;
                    var sender = Task.Run(async () =>
                    {
                        foreach (var m in _outbox.GetConsumingEnumerable(_cts.Token))
                        {
                            if (ws.State != WebSocketState.Open) break;
                            await ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(m)), WebSocketMessageType.Text, true, _cts.Token);
                        }
                    });
                    var buf = new byte[8192];
                    var sb = new StringBuilder();
                    while (ws.State == WebSocketState.Open)
                    {
                        var r = await ws.ReceiveAsync(new ArraySegment<byte>(buf), _cts.Token);
                        if (r.MessageType == WebSocketMessageType.Close) break;
                        sb.Append(Encoding.UTF8.GetString(buf, 0, r.Count));
                        if (!r.EndOfMessage) continue;
                        Inbox.Enqueue(sb.ToString());
                        sb.Clear();
                    }
                }
                catch (OperationCanceledException) { return; }
                catch (Exception ex) { Debug.Log($"Relay offline ({ex.Message}), retrying"); }
                Connected = false;
                while (_outbox.TryTake(out _)) { }   // stale state isn't worth replaying
                try { await Task.Delay(2000, _cts.Token); } catch (OperationCanceledException) { return; }
            }
        }

        public void Dispose()
        {
            _cts.Cancel();
            Connected = false;
        }
#endif
    }
}
