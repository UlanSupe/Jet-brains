using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using Random = UnityEngine.Random;

namespace Updraft
{
    // Booth loop: Attract -> Callsign -> Countdown -> Run (75 s) -> Results -> Attract.
    // Launch args: -relay http://host:5080  -room ABCD  -autopilot  -shots <dir> (saves stills for the README/video)
    public class Game : MonoBehaviour
    {
        [Header("Art overrides (optional: Resources/Art sprites are used otherwise)")]
        public Sprite flyerSprite;
        public Sprite ringSprite;
        public Sprite cloudSprite;

        enum State { Attract, Initials, Countdown, Run, Results }

        static readonly string[,] VotePairs =
        {
            { "THERMAL COLUMN", "LIGHTNING BARRAGE" },
            { "GOLDEN RINGS", "HEADWIND" },
            { "CALM SKIES", "FOG BANK" },
        };

        State _state;
        Ui _ui;
        World _world;
        Player _player;
        Fx _fx;
        Sfx _sfx;
        Camera _cam;
        Relay _relay;
        readonly Crowd _crowd = new();
        Leaderboard _board;
        SpriteRenderer _ghostSr;
        TextMeshPro _ghostLabel;

        string _relayBase = "http://localhost:5080", _room, _shotDir;
        int _seed;
        float _camY, _stateT, _runT, _nextVote, _voteEnds, _sendT, _recT, _bannerT, _fogT, _flashT, _attractT, _boardT, _directorT, _botCooldown, _idleT;
        int _votePair, _voteId, _shotN;
        bool _summit, _recordPro, _autopilot, _showWinds;
        readonly char[] _initials = { 'A', 'A', 'A' };
        int _initialPos;
        string _playerName = "AAA";
        GhostRun _recording, _racing;
        readonly LinkedList<string> _feed = new();
        readonly Dictionary<string, (string team, int total)> _windsToday = new();
        static readonly System.Random VoteRng = new();

        RunStats _stats = new();
        SkyModifier _sky;
        int _skin;
        bool _assist, _skinStep;
        const float PredictSeconds = 8f;   // CALL IT stays open through the countdown and the first seconds of flight
        float _tickerT, _sayCooldown, _tailPush, _stormPush, _hypeCooldown, _skyT;
        readonly List<int> _skyBuf = new();
        string _flightToken;
        int _heat = -1;
        bool _finalOn, _aheadOfGhost;
        float _slowT, _slowScale = 1;
        string _secret;
        List<string> _badges = new();
        readonly Queue<float> _reactTimes = new();
        static readonly string[] ReactionKinds = { "fire", "wow", "heart", "star" };
        static readonly string[] BotNames = { "BOT", "BOT", "BIG", "TNY", "RGB" };   // the demo loop shows off the secrets

        // The sky announcer: short lines for the big moments, {P} = flyer, {N} = a crowd member.
        static readonly Dictionary<string, string[]> Lines = new()
        {
            ["start"] = new[] { "{P} takes off. The whole line is watching.", "Wings out, {P}. Nine skies to go.", "{P} is airborne. Phones ready?" },
            ["combo3"] = new[] { "{P} is chaining thermals!", "Combo x3. Silky flying.", "That's a rhythm, {P}!" },
            ["combo5"] = new[] { "MAX COMBO! {P} is on fire!", "Five in a row. Somebody stop {P}!" },
            ["close"] = new[] { "Whoa, {P} skimmed that storm!", "Inches from the thunder!", "Too close for comfort!" },
            ["hit"] = new[] { "Ouch! Team Storm loves that.", "{P} gets rattled!", "That one stung." },
            ["ghostPass"] = new[] { "{P} just overtook the ghost!", "Ghost? What ghost? {P} is ahead!" },
            ["ghostLost"] = new[] { "The ghost slips ahead again...", "{P} loses the ghost's slipstream." },
            ["final"] = new[] { "TEN SECONDS! Everybody TAP!", "FINAL GUST! Phones up, tap like mad!" },
            ["wild"] = new[] { "Listen to that crowd!", "The queue is losing it!" },
            ["jet"] = new[] { "{N} calls in a JET STREAM!", "Golden lift, courtesy of {N}!" },
            ["twister"] = new[] { "{N} unleashed a TWISTER!", "Here comes {N}'s tornado!" },
            ["layer7"] = new[] { "Aurora Veil! The air gets thin up here.", "Northern lights for {P}!" },
            ["summit"] = new[] { "CLOUD NINE! {P} touched the top of the sky!" },
            ["squall"] = new[] { "A HIDDEN SQUALL! The line saw it coming.", "{N} hid that squall. Did anyone warn you?" },
            ["updraft"] = new[] { "A SECRET UPDRAFT! {N} knew it was there.", "Hidden lift, courtesy of {N}!" },
            ["mirage"] = new[] { "MIRAGE! {N} fooled you.", "That thermal was a lie. Nice one, {N}." },
            ["flare"] = new[] { "{N} fires a FLARE: no more secrets here!", "A flare from {N}. The truth is out." },
            ["feather"] = new[] { "{P} found today's GOLDEN FEATHER! Tell no one where.", "The Golden Feather! {P} knows the secret spot!" },
        };

        void Start()
        {
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            ReadArgs();
            Application.targetFrameRate = 120;
            _cam = Camera.main;
            _seed = int.Parse(DateTime.Now.ToString("yyyyMMdd"));
            _board = Leaderboard.Load();

            _fx = new GameObject("Fx").AddComponent<Fx>();
            _sfx = new GameObject("Sfx").AddComponent<Sfx>();
            _world = new GameObject("World").AddComponent<World>();
            _world.RingSprite = ringSprite;
            _world.CloudSprite = cloudSprite;
            _player = Player.Create(transform, flyerSprite);
            _ghostSr = Art.Spr("Ghost", transform, flyerSprite ? flyerSprite : Art.Flyer(1), new Color(0.85f, 0.95f, 1, 0.35f), 2.4f, 7);
            _ghostLabel = Art.Label(_ghostSr.transform, "", new Color(1, 1, 1, 0.75f), 3, 7);
            _ghostLabel.transform.localPosition = new Vector3(0, 0.55f, 0);
            _ghostLabel.transform.localScale = Vector3.one / 2.4f;
            _ui = Ui.Build(transform);

            _world.RingTaken += OnRing;
            _world.CloudHit += p => { _sfx.Play("hit"); _fx.Shake(0.35f); _fx.Burst(p, Tuning.StormColor, 16); _fx.Text(p + Vector2.up * 1.4f, "OOF!", Tuning.StormColor); PlayerHit(); };
            _world.CloseCall += OnCloseCall;
            _world.TwisterHit += p => { _sfx.Play("zap", 0.8f); _fx.Shake(0.6f); _fx.Burst(p, Tuning.StormColor, 24, 10); _fx.Text(p + Vector2.up * 1.6f, "SPUN OUT!", Tuning.StormColor); PlayerHit(); };
            _world.Zapped += OnZap;
            _world.FeatherTaken += OnFeather;
            _world.LayerEntered += OnLayer;
            _world.CardHit += OnCardHit;
            _world.SecretHit += (p, up, by) =>
            {
                if (_state != State.Run) return;
                _flashT = up ? 0 : 0.15f;
                _fx.Burst(p, up ? Tuning.TailColor : Tuning.StormColor, 28, 11);
                _fx.Text(p + Vector2.up * 1.8f, up ? $"SECRET UPDRAFT! THANKS {by}!" : $"{by}'s HIDDEN SQUALL!", up ? Tuning.TailColor : Tuning.StormColor, 4.4f);
                _sfx.Play(up ? "ring_gold" : "zap", 0.9f);
                if (up) SlowMo(0.5f, 0.25f); else { _fx.Shake(0.6f); PlayerHit(); }
                Banner(up ? $"{by}'s SECRET UPDRAFT" : $"{by}'s HIDDEN SQUALL");
                Say(up ? "updraft" : "squall", by, force: true);
            };
            _world.MirageHit += (p, by) =>
            {
                if (_state != State.Run) return;
                _fx.Burst(p, Tuning.StormColor, 22, 10);
                _fx.Text(p + Vector2.up * 1.8f, "MIRAGE!", Tuning.StormColor, 4.4f);
                _sfx.Play("hit");
                _fx.Shake(0.45f);
                PlayerHit();
                Banner($"MIRAGE! {by} FOOLED YOU");
                Say("mirage", by, force: true);
            };

            ApplySky(Sky.ForDay(_seed));
            _relay = new Relay(_relayBase.Replace("http", "ws") + "/ws?role=game&room=" + _room);
            StartCoroutine(FetchJoinQr());
            EnterAttract();
        }

        void ReadArgs()
        {
            var args = Environment.GetCommandLineArgs().ToList();
            // In a browser there are no launch args: read ?relay=&room=&autopilot from the page URL instead,
            // and default the relay to the server that served the page (the relay hosts /play itself).
            if (Application.platform == RuntimePlatform.WebGLPlayer && Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out var page))
            {
                _relayBase = page.GetLeftPart(UriPartial.Authority);
                foreach (var kv in page.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = kv.Split('=', 2);
                    args.Add("-" + Uri.UnescapeDataString(parts[0]));
                    if (parts.Length > 1) args.Add(Uri.UnescapeDataString(parts[1]));
                }
            }
            for (var i = 0; i < args.Count - 1; i++)
            {
                if (args[i] == "-relay") _relayBase = args[i + 1].TrimEnd('/');
                if (args[i] == "-room") _room = args[i + 1].ToUpperInvariant();
                if (args[i] == "-shots") _shotDir = args[i + 1];
                if (args[i] == "-record")
                {
                    var at = args.IndexOf("-recordSeconds");
                    FrameRecorder.Begin(args[i + 1], at >= 0 && at + 1 < args.Count ? float.Parse(args[at + 1], System.Globalization.CultureInfo.InvariantCulture) : 120);
                }
            }
            _autopilot = args.Contains("-autopilot");
            _room ??= new string(Enumerable.Range(0, 4).Select(_ => "ABCDEFGHJKLMNPQRSTUVWXYZ"[Random.Range(0, 24)]).ToArray());
        }

        IEnumerator FetchJoinQr()
        {
            while (true)
            {
                using (var req = UnityWebRequestTexture.GetTexture($"{_relayBase}/qr?room={_room}"))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        var tex = DownloadHandlerTexture.GetContent(req);
                        tex.filterMode = FilterMode.Point;
                        _ui.Qr.texture = _ui.MiniQr.texture = tex;
                        _ui.Qr.color = _ui.MiniQr.color = Color.white;
                        using var urlReq = UnityWebRequest.Get($"{_relayBase}/join-url?room={_room}");
                        yield return urlReq.SendWebRequest();
                        _ui.JoinUrl.text = urlReq.downloadHandler.text;
                        yield break;
                    }
                }
                _ui.Qr.color = _ui.MiniQr.color = Color.clear;
                _ui.JoinUrl.text = $"<color=#ff9a9a>relay offline ({_relayBase}) · retrying</color>";
                yield return new WaitForSeconds(4);
            }
        }

        void OnDestroy() => _relay?.Dispose();

        // ------------------------------------------------------------------ main loop

        void Update()
        {
            var dt = Time.deltaTime;
            _slowT -= Time.unscaledDeltaTime;
            Time.timeScale = _slowT > 0 ? _slowScale : 1;
            _stateT += dt;
            // The recorder notes each frame's flight time, so phone captures can be lined up frame by frame.
            FrameRecorder.Clock = _state == State.Run ? _runT : _state == State.Results ? -2 : -1;
            _relay.Pump();
            while (_relay.Inbox.TryDequeue(out var raw)) Handle(raw);
            if (Keyboard.current?.f1Key.wasPressedThisFrame == true)
            {
                _recordPro = !_recordPro;
                Banner(_recordPro ? "NEXT RUN RECORDS THE PRO GHOST" : "PRO GHOST RECORDING OFF");
            }

            switch (_state)
            {
                case State.Attract: TickAttract(dt); break;
                case State.Initials:
                    // Walk-away guard: a callsign screen nobody touches for 30 s goes back to attract for the next fan.
                    _idleT = AnyPressed ? 0 : _idleT + dt;
                    if (_idleT > 30) EnterAttract(); else TickInitials();
                    break;
                case State.Countdown: TickCountdown(); break;
                case State.Run: TickRun(dt); break;
                case State.Results: TickResults(dt); break;
            }

            _bannerT -= dt;
            _ui.BannerGroup.alpha = Mathf.Clamp01(_bannerT * 2.5f);
            _ui.BannerGroup.transform.localScale = Vector3.one * (1 + Mathf.Max(0, _bannerT - 2f) * 0.4f);
            _fogT -= dt;
            _ui.Fog.color = new Color(0.1f, 0.07f, 0.2f, Mathf.MoveTowards(_ui.Fog.color.a, _fogT > 0 ? 0.74f : 0, dt * 2));
            // Lightning flash, capped low and short (photosensitivity: no full-white strobes).
            _flashT = Mathf.Max(0, _flashT - dt);
            _ui.Flash.color = new Color(1, 1, 0.92f, _flashT * 0.9f);
            _tickerT -= dt;
            _sayCooldown -= dt;
            _hypeCooldown -= dt;
            _ui.Ticker.alpha = Mathf.Clamp01(_tickerT * 1.5f);
            _ui.Tug.alpha = Mathf.MoveTowards(_ui.Tug.alpha, _finalOn && _state == State.Run ? 1 : 0, dt * 4);
            _cam.transform.position = new Vector3(0, _camY, -10) + _fx.ShakeOffset;
            _world.UpdateSky(_cam, _camY, _player, dt);
            _ui.Tick(dt);

            if ((_sendT -= dt) <= 0)
            {
                _sendT = 0.25f;
                SendState();
            }
        }

        // ------------------------------------------------------------------ attract

        void EnterAttract()
        {
            _state = State.Attract;
            _stateT = _attractT = _boardT = 0;
            _showWinds = false;
            _racing = _board.GhostToRace;
            _world.ResetSky(_seed);
            _player.gameObject.SetActive(false);
            _ui.Show(_ui.Attract);
            _sfx.SetIntensity(0);
            RenderBoard();
            _ui.Ghost.text = _racing != null ? $"Today's ghost to beat: <color=#ffd15a>{_racing.name}</color> · {_racing.score:N0}{(_racing.pro ? "  <color=#5ee1ff>PRO</color>" : "")}" : "";
        }

        void RenderBoard()
        {
            static string Medal(int i) => i switch { 0 => "#ffd15a", 1 => "#d9e2ff", 2 => "#f0a56b", _ => "#9aa6d6" };
            if (!_showWinds)
            {
                _ui.BoardTitle.text = "TODAY'S TOP FLYERS";
                var rows = _board.Top(8).Select((e, i) => $"<color={Medal(i)}><b>{i + 1}</b></color>   {e.name}<pos=78%><color=#ffd15a>{e.score:N0}</color>").ToList();
                _ui.Board.text = rows.Count > 0 ? string.Join("\n", rows) : "<color=#9aa6d6>No flights yet.\nBe the first legend\nof the day.</color>";
            }
            else
            {
                _ui.BoardTitle.text = "TODAY'S TOP WINDS";
                var rows = _windsToday.OrderByDescending(w => w.Value.total).Take(8)
                    .Select((w, i) => $"<color={Medal(i)}><b>{i + 1}</b></color>   <color={(w.Value.team == Crowd.Storm ? "#c77dff" : "#5ee1ff")}>●</color> {w.Key}<pos=78%><color=#ffd15a>{w.Value.total}</color>").ToList();
                _ui.Board.text = rows.Count > 0 ? string.Join("\n", rows) : "<color=#9aa6d6>The crowd scores too.\nScan the code and\nclaim the top spot.</color>";
            }
        }

        void TickAttract(float dt)
        {
            _attractT += dt;
            if ((_boardT += dt) > 7) { _boardT = 0; _showWinds = !_showWinds; RenderBoard(); }
            Vector2 focus;
            if (_racing != null)
            {
                if (_attractT > _racing.Duration + 2) { _attractT = 0; _world.ResetSky(_seed); }
                focus = _racing.At(_attractT);
                ShowGhost(focus, _racing);
            }
            else
            {
                focus = new Vector2(0, Mathf.Repeat(_attractT * 7, Tuning.SummitY));
                if (focus.y < _camY - 50) _world.ResetSky(_seed);
                _ghostSr.gameObject.SetActive(false);
            }
            _camY = Mathf.Max(8, focus.y + 3);
            _world.Tick(dt, _camY, null);
            _ui.CrowdCount.text = _crowd.Members.Count switch { 0 => "Be the first wind", 1 => "1 wind connected", var n => $"{n} winds connected" };
            Shot("1-attract", 4);
            if (FlapPressed || (_autopilot && _stateT > 5)) EnterInitials();
        }

        // ------------------------------------------------------------------ callsign

        void EnterInitials()
        {
            _state = State.Initials;
            _stateT = _idleT = 0;
            _initialPos = 0;
            _skin = 0;
            _assist = false;
            ShowSkinStep(false);
            _ui.Show(_ui.Initials);
            _sfx.Play("ui_confirm");
        }

        void TickInitials()
        {
            if (_autopilot && !_skinStep && _stateT > 1.2f) { BotNames[Random.Range(0, BotNames.Length)].CopyTo(0, _initials, 0, 3); _skin = Random.Range(0, Skins.Names.Length); ShowSkinStep(true); _stateT = 0; return; }
            if (_skinStep) { TickSkin(); return; }
            var kb = Keyboard.current;
            if (kb != null)
                for (var k = Key.A; k <= Key.Z; k++)
                    if (kb[k].wasPressedThisFrame) { _initials[_initialPos] = (char)('A' + (k - Key.A)); _initialPos = Mathf.Min(2, _initialPos + 1); _sfx.Play("ui_move"); }

            if (Pressed(Key.UpArrow, gp => gp.dpad.up)) Cycle(1);
            if (Pressed(Key.DownArrow, gp => gp.dpad.down)) Cycle(-1);
            if (Pressed(Key.LeftArrow, gp => gp.dpad.left)) _initialPos = Mathf.Max(0, _initialPos - 1);
            if (Pressed(Key.RightArrow, gp => gp.dpad.right)) _initialPos = Mathf.Min(2, _initialPos + 1);
            if (Pressed(Key.Backspace, gp => gp.buttonEast) && _stateT > 0.2f) { EnterAttract(); return; }

            for (var i = 0; i < 3; i++)
            {
                var active = i == _initialPos;
                _ui.Slots[i].text = _initials[i].ToString();
                _ui.Slots[i].color = active ? Tuning.TailColor : Ui.Ink;
                _ui.SlotFrames[i].color = active ? new Color(0.37f, 0.88f, 1f, 0.22f + Mathf.Sin(_stateT * 6) * 0.06f) : new Color(1, 1, 1, 0.07f);
            }
            var x = _ui.SlotFrames[_initialPos].rectTransform.anchoredPosition.x;
            _ui.SlotUp.rectTransform.anchoredPosition = new Vector2(x, _ui.SlotUp.rectTransform.anchoredPosition.y);
            _ui.SlotDown.rectTransform.anchoredPosition = new Vector2(x, _ui.SlotDown.rectTransform.anchoredPosition.y);
            Shot("2-callsign", 0.8f);

            if ((Pressed(Key.Space, gp => gp.buttonSouth) || Pressed(Key.Enter, gp => gp.startButton)) && _stateT > 0.2f)
            {
                if (_initialPos < 2 && !(Keyboard.current?.enterKey.wasPressedThisFrame ?? false)) { _initialPos++; _sfx.Play("ui_move"); }
                else { ShowSkinStep(true); _stateT = 0; _sfx.Play("ui_confirm"); }
            }

            void Cycle(int d)
            {
                _initials[_initialPos] = (char)('A' + (_initials[_initialPos] - 'A' + d + 26) % 26);
                _sfx.Play("ui_move");
            }
        }

        // ------------------------------------------------------------------ countdown + run

        void EnterCountdown()
        {
            _state = State.Countdown;
            _stateT = _runT = 0;
            _playerName = new string(_initials);
            _world.ResetSky(_seed);
            _crowd.ResetRun();
            _stats = new RunStats();
            _finalOn = false;
            _tailPush = _stormPush = 0;
            _heat = -1;
            _player.SetHeat(0);
            _player.SetTint(Skins.Tints[_skin]);
            _secret = Secrets.For(_playerName);
            _player.SizeMult = _playerName switch { "BIG" => 1.7f, "TNY" => 0.55f, _ => 1 };
            _player.Rainbow = _playerName == "RGB";
            _player.gameObject.SetActive(true);
            _crowd.OpenPredictions();
            _relay.Send(new PredictOpenMsg { player = new string(_initials), options = Crowd.Brackets, secs = (int)(PredictSeconds + 3.4f) });
            _player.ResetAt(new Vector2(0, 2));
            _camY = 8;
            _racing = _board.GhostToRace;
            _feed.Clear();
            _ui.VotePanel.alpha = 0.25f;
            _ui.Show(_ui.CountdownRoot);
            _sfx.SetIntensity(0.15f);
            Feed($"<color=#ffd15a>{_playerName}</color> is on the runway");
            Feed("<color=#ffd15a>CALL IT!</color> predict the altitude on your phone");
            if (_secret != null) { Banner($"SECRET: {_secret}"); _sfx.Play("secret"); Feed($"<color=#ffd15a>{_playerName}</color> unlocked <b>{_secret}</b>"); }
            UpdateHud();
        }

        void TickCountdown()
        {
            var n = 3 - Mathf.FloorToInt(_stateT);
            var text = n > 0 ? n.ToString() : "GO!";
            if (_ui.Countdown.text != text) { _ui.Countdown.text = text; _sfx.Play(n > 0 ? "countdown" : "go"); }
            var f = Mathf.Repeat(_stateT, 1);
            _ui.Countdown.transform.localScale = Vector3.one * (1.5f - Mathf.Min(f * 3, 1) * 0.5f);
            _ui.Countdown.alpha = 1 - Mathf.Max(0, f - 0.7f) * 3;
            _ui.Countdown.color = n > 0 ? Ui.Ink : Tuning.TailColor;
            _world.Tick(0, _camY, null);
            ShowPredictions();
            Shot("3-countdown", 1.2f);
            if (_stateT >= 3.4f) EnterRun();
        }

        void EnterRun()
        {
            _state = State.Run;
            _stateT = _runT = _recT = _directorT = 0;
            _summit = false;
            _nextVote = Tuning.FirstVoteAt;
            _recording = new GhostRun { name = _playerName, day = Leaderboard.Today, pro = _recordPro };
            _ui.Show(_ui.Hud);
            _relay.Send(new RunStartMsg { player = _playerName });
            foreach (var cm in _crowd.Members.Values) SendYou(cm, true);
            Say("start", force: true);
        }

        void TickRun(float dt)
        {
            _runT += dt;
            _crowd.Tick(dt);
            if ((_skyT -= dt) <= 0) { _skyT = 0.2f; SendSky(); }
            var (steer, flap, held) = _autopilot ? Bot(dt) : (Steer, FlapPressed, FlapHeld);
            if (_assist && Mathf.Abs(steer) < 0.1f) steer = SteerToRing();   // one-button play: we steer, you flap
            if (_crowd.PredictionsOpen && _runT >= PredictSeconds)
            {
                _crowd.ClosePredictions();
                _relay.Send(new PredictCloseMsg { count = _crowd.Predictions.Count });
                if (_crowd.Predictions.Count > 0) Feed($"{_crowd.Predictions.Count} predictions locked in");
            }
            if (_player.Tick(dt, steer, flap, held, _world.Wind))
            {
                _sfx.Play("flap", 0.5f, 0.15f);
                _fx.Burst(_player.transform.position + Vector3.down * 0.7f, new Color(0.8f, 0.95f, 1f), 5, 3, 0.3f);
            }
            _world.Tick(dt, _camY, _player);
            _camY = Mathf.Max(8, Mathf.Lerp(_camY, _player.transform.position.y + 3, 1 - Mathf.Exp(-5 * dt)));

            if ((_recT += dt) >= GhostRun.Step)
            {
                _recT -= GhostRun.Step;
                _recording.xs.Add(_player.transform.position.x);
                _recording.ys.Add(_player.transform.position.y);
            }
            if (_racing != null) ShowGhost(_racing.At(_runT), _racing);
            else _ghostSr.gameObject.SetActive(false);

            // Sky Director: a flyer far behind the Tailwind pace gets an extra thermal now and then,
            // so a rough start still has a story. The crowd can still bury them.
            if ((_directorT += dt) > 7)
            {
                _directorT = 0;
                var pace = _runT / Tuning.RunSeconds * Tuning.ParY;
                if (_player.transform.position.y < pace * 0.75f)
                    _world.AddRing(new Vector2(Mathf.Clamp(_player.transform.position.x + Random.Range(-2f, 2f), -6, 6), _player.transform.position.y + 9), false, null);
            }

            _stats.Tick(_runT);
            if (_stats.Combo != _heat) { _heat = _stats.Combo; _player.SetHeat(_heat); }
            TickFinal(dt);
            if (_racing != null && _runT > 3)
            {
                var ahead = _player.transform.position.y > _racing.At(_runT).y;
                if (ahead != _aheadOfGhost) Say(ahead ? "ghostPass" : "ghostLost");
                _aheadOfGhost = ahead;
            }

            TickVote();
            UpdateHud();
            _sfx.SetIntensity(0.25f + Tuning.LayerOf(_player.transform.position.y) / (float)Tuning.Layers * 0.75f);
            Shot("4-run-early", 8);
            Shot("5-run-mid", 30);
            Shot("6-run-late", 55);
            Shot("7-final-gust", 69);

            if (_player.transform.position.y >= Tuning.SummitY) { _summit = true; Finish(); }
            else if (_runT >= Tuning.RunSeconds) Finish();
        }

        void TickVote()
        {
            if (!_crowd.VoteIsOpen && _runT >= _nextVote && _runT < Tuning.RunSeconds - Tuning.FinalSeconds - Tuning.VoteOpenSeconds)
            {
                _votePair = Random.Range(0, VotePairs.GetLength(0));
                _voteId = _crowd.OpenVote();
                _voteEnds = _runT + Tuning.VoteOpenSeconds;
                _nextVote = _runT + Tuning.VoteEvery;
                _relay.Send(new VoteOpenMsg { vid = _voteId, a = VotePairs[_votePair, 0], b = VotePairs[_votePair, 1], secs = (int)Tuning.VoteOpenSeconds });
                _sfx.Play("vote_open");
                Feed("<color=#ffd15a>CROWD CALL!</color> vote on your phone");
            }
            if (_crowd.PredictionsOpen) { ShowPredictions(); return; }
            _ui.VotePanel.alpha = Mathf.MoveTowards(_ui.VotePanel.alpha, _crowd.VoteIsOpen ? 1 : 0.25f, Time.deltaTime * 4);
            if (!_crowd.VoteIsOpen)
            {
                _ui.VoteTitle.text = $"NEXT CROWD CALL  {Mathf.Max(0, Mathf.CeilToInt(_nextVote - _runT))}s";
                _ui.VoteA.text = _ui.VoteB.text = "";
                Ui.SetBar(_ui.VoteABar, 0);
                Ui.SetBar(_ui.VoteBBar, 0);
                Ui.SetBar(_ui.VoteTimer, 0);
                return;
            }

            var (a, b) = _crowd.Tally();
            var total = Mathf.Max(1, a + b);
            _ui.VoteTitle.text = $"CROWD CALL  {Mathf.CeilToInt(_voteEnds - _runT)}s";
            _ui.VoteA.text = $"{VotePairs[_votePair, 0]}<pos=88%>{a}";
            _ui.VoteB.text = $"{VotePairs[_votePair, 1]}<pos=88%>{b}";
            Ui.SetBar(_ui.VoteABar, (float)a / total);
            Ui.SetBar(_ui.VoteBBar, (float)b / total);
            Ui.SetBar(_ui.VoteTimer, (_voteEnds - _runT) / Tuning.VoteOpenSeconds);
            if (_runT < _voteEnds) return;

            var winner = _crowd.CloseVote(VoteRng);
            _relay.Send(new VoteCloseMsg { vid = _voteId, winner = winner });
            var pos = (Vector2)_player.transform.position;
            switch (_votePair * 2 + winner)
            {
                case 0: _world.ThermalColumn(pos); break;
                case 1: _world.Barrage(pos.x); break;
                case 2: _world.GoldenRings(pos); break;
                case 3: _world.Headwind(4); break;
                case 4: _world.Calm(pos); break;
                case 5: _fogT = 5; break;
            }
            var name = VotePairs[_votePair, winner];
            Banner($"THE CROWD CHOSE {name}");
            Feed($"Crowd chose <color=#{(winner == 0 ? "5ee1ff" : "c77dff")}>{name}</color>  {a}–{b}");
            _sfx.Play(winner == 0 ? "ring" : "zap", 0.7f);
        }

        // ------------------------------------------------------------------ results

        void Finish()
        {
            _state = State.Results;
            _stateT = 0;
            _sfx.Play(_summit ? "summit" : "end");
            if (_summit) SlowMo(0.3f, 1.2f);
            _sfx.SetIntensity(0.1f);
            _crowd.CloseVote(VoteRng);

            var maxY = _player.MaxY;
            var meters = Tuning.Meters(maxY);
            var timeLeft = Mathf.Max(0, Tuning.RunSeconds - _runT);
            var score = Mathf.RoundToInt(meters * _sky.AltitudeMult) + _stats.Style + (_summit ? Mathf.RoundToInt(timeLeft * 100) : 0);
            _world.ExtraLift = 0;
            _finalOn = false;
            if (_summit) Say("summit", force: true);
            var layer = Tuning.LayerOf(maxY);
            var rank = _board.Submit(new ScoreEntry { name = _playerName, score = score, meters = meters, layer = layer });
            if (rank == 0 && !_summit) _sfx.Play("record", 0.9f);

            var verdict = Crowd.Verdict(maxY);
            _crowd.ClosePredictions();
            var prophets = _crowd.AwardPredictions(layer);
            _crowd.Award(verdict);
            foreach (var m in _crowd.Members.Values)
                if (m.Points > 0 || _windsToday.ContainsKey(m.Name))
                    _windsToday[m.Name] = (m.Team, (_windsToday.TryGetValue(m.Name, out var w) ? w.total : 0) + m.Points);
            var mvp = _crowd.Mvp(verdict);
            var windRank = _windsToday.OrderByDescending(w => w.Value.total).Select(w => w.Key).ToList();

            _recording.score = score;
            if (_recordPro) { _board.proGhost = _recording; _recordPro = false; }
            else if (_board.bestGhost == null || _board.bestGhost.day != Leaderboard.Today || score > _board.bestGhost.score) _board.bestGhost = _recording;
            try { _board.Save(); } catch (Exception ex) { Debug.LogError($"Could not save leaderboard: {ex.Message}"); }
            Debug.Log($"UPDRAFT run: {_playerName} score={score} meters={meters} layer={layer} summit={_summit} feather={_stats.Feather} secret={_secret} verdict={verdict} crowd={_crowd.Members.Count}");

            _relay.Send(new RunEndMsg
            {
                verdict = verdict, player = _playerName, alt = meters,
                crowd = _crowd.Members.Values.Select(m => new CrowdResult
                {
                    id = m.Id, gusts = m.Gusts, plays = m.Plays, pts = m.Points,
                    total = _windsToday.TryGetValue(m.Name, out var t) ? t.total : m.Points,
                    rank = windRank.IndexOf(m.Name) + 1,
                    prophet = m.Prophet
                }).ToArray()
            });

            // results card
            _ui.ResultsKicker.text = _summit ? "YOU REACHED CLOUD NINE" : rank == 0 ? "NEW #1 OF THE DAY" : "FLIGHT COMPLETE";
            _ui.ResultsTitle.text = _summit ? "<color=#ffd15a>SUMMIT</color>" : $"{meters:N0} m";
            _ui.ResultsLayer.text = $"{_playerName}  ·  LAYER {layer}  ·  {Tuning.LayerNames[layer - 1]}";
            _badges = RunStats.Badges(_stats, layer, _summit, _racing != null && score > _racing.score);
            if (_secret != null) _badges.Add("SECRET FOUND");
            _ui.ResultsBadges.text = string.Join("  ", _badges.Select(b => $"<mark=#ffd15a33 padding=14,14,6,6> {b} </mark>"))
                                     + (_assist ? "  <color=#9aa6d6><mark=#ffffff22 padding=14,14,6,6> ASSIST </mark></color>" : "");
            if (_badges.Count > 0) _fx.Confetti(_player.transform.position);
            var ghostLine = _racing == null ? "" : score > _racing.score
                ? $"\n<color=#5ee1ff>Beat {_racing.name}'s ghost by {score - _racing.score:N0}</color>"
                : $"\n<color=#9aa6d6>{_racing.name}'s ghost leads by {_racing.score - score:N0}</color>";
            _ui.ResultsStats.text = $"Score <color=#ffd15a>{score:N0}</color>   ·   <b>#{rank + 1}</b> today\n" +
                                    $"<size=80%><color=#9aa6d6>{meters:N0} m climbed{(_sky.AltitudeMult != 1 ? $" x{_sky.AltitudeMult:0.##} {_sky.Name.ToLowerInvariant()}" : "")}  +  {_stats.Style:N0} style  ·  best combo x{_stats.MaxCombo}</color></size>{ghostLine}";
            var tail = verdict == Crowd.Tail;
            _ui.VerdictStrip.color = (tail ? Tuning.TailColor : Tuning.StormColor) * new Color(1, 1, 1, 0.2f);
            _ui.ResultsVerdict.text = _crowd.Members.Count == 0
                ? "<color=#9aa6d6>No crowd this time.\nScan the code next run and become the weather.</color>"
                : $"<color={(tail ? "#5ee1ff>TAILWIND" : "#c77dff>STORM")} WINS THE CROWD BET</color>\n" +
                  (mvp != null ? $"MVP {(tail ? "wind" : "storm")}: <b>{mvp.Name}</b> · {mvp.Points} pts from {mvp.Plays} cards" : $"{_crowd.Members.Count} winds played along") +
                  (prophets.Count > 0 ? $"\n<size=85%><color=#ffd15a>Called it:</color> {string.Join(", ", prophets.Take(4).Select(p => p.Name))}</size>" : "");
            _ui.CardQr.color = Color.clear;
            _ui.CardLabel.text = "";
            _ui.Show(_ui.Results);
            StartCoroutine(PostRun(score, meters, layer, rank, verdict, mvp?.Name));
        }

        // Flight card: the relay stores the run, the results screen shows a QR to it.
        IEnumerator PostRun(int score, int meters, int layer, int rank, string verdict, string mvp)
        {
            var path = new List<int>();
            for (var i = 0; i < _recording.ys.Count; i += 10) path.Add(Tuning.Meters(_recording.ys[i]));
            var body = JsonUtility.ToJson(new RunPost
            {
                room = _room, name = _playerName, score = score, meters = meters, layer = layer, summit = _summit, verdict = verdict, mvp = mvp ?? "",
                crowd = _crowd.Members.Count, rank = rank + 1, day = Leaderboard.Today, top = Tuning.Meters(Tuning.SummitY), par = Tuning.Meters(Tuning.ParY),
                path = path.ToArray(),
                style = _stats.Style, badges = _badges.ToArray(), sky = _sky.Name, assist = _assist, token = _flightToken ?? "",
                winds = _crowd.Members.Values.Select(m => new WindPost { name = m.Name, team = m.Team, pts = m.Points, total = _windsToday.TryGetValue(m.Name, out var t) ? t.total : m.Points }).ToArray()
            });
            using var req = new UnityWebRequest($"{_relayBase}/api/run", "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)),
                downloadHandler = new DownloadHandlerBuffer()
            };
            req.SetRequestHeader("Content-Type", "application/json");
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success || _state != State.Results) yield break;
            var id = JsonUtility.FromJson<RunPostReply>(req.downloadHandler.text)?.id;
            if (string.IsNullOrEmpty(id)) yield break;
            using var qr = UnityWebRequestTexture.GetTexture($"{_relayBase}/qr?card={id}");
            yield return qr.SendWebRequest();
            if (qr.result != UnityWebRequest.Result.Success || _state != State.Results) yield break;
            var tex = DownloadHandlerTexture.GetContent(qr);
            tex.filterMode = FilterMode.Point;
            _ui.CardQr.texture = tex;
            _ui.CardQr.color = Color.white;
            _ui.CardLabel.text = "SCAN FOR YOUR\n<color=#5ee1ff>FLIGHT CARD</color>";
        }

        void TickResults(float dt)
        {
            _world.Tick(dt, _camY, null);
            _ui.ResultsPrompt.text = _stateT > 2 ? "FLAP to continue" : "";
            Shot("8-results", 2.5f);
            if ((_stateT > 2 && FlapPressed) || _stateT > (_autopilot ? 9 : 15)) EnterAttract();
        }

        // ------------------------------------------------------------------ crowd messages

        void Handle(string raw)
        {
            InMsg m;
            try { m = JsonUtility.FromJson<InMsg>(raw); } catch (ArgumentException) { return; }
            switch (m?.t)
            {
                case "join":
                    var isNew = !_crowd.Members.ContainsKey(m.id);
                    var member = _crowd.Join(m.id, m.name, m.team);
                    if (isNew) Feed($"{TeamColor(m.team, m.name)} joined {(m.team == Crowd.Storm ? "Storm" : "Tailwind")}");
                    SendYou(member, true);
                    break;
                case "team":
                    SendYou(_crowd.Join(m.id, m.name, m.team), true);
                    Feed($"{TeamColor(m.team, m.name)} switched sides");
                    break;
                case "leave":
                    _crowd.Leave(m.id);
                    break;
                case "vote":
                    _crowd.Vote(m.id, m.vid, m.opt);
                    break;
                case "gust" when _state == State.Run && _finalOn:
                    var tapper = _crowd.Tap(m.id);
                    if (tapper == null) break;
                    if (tapper.Team == Crowd.Tail) _tailPush += 1f / Mathf.Max(1, _crowd.Count(Crowd.Tail));
                    else _stormPush += 1f / Mathf.Max(1, _crowd.Count(Crowd.Storm));
                    break;
                case "special" when _state == State.Run && !_finalOn:
                    if (!_crowd.TrySpecial(m.id, out var hero)) break;
                    var pp = (Vector2)_player.transform.position;
                    var jet = hero.Team == Crowd.Tail;
                    if (jet) _world.JetStream(pp, hero.Name);
                    else _world.AddTwister(pp, hero.Name);
                    Banner(jet ? $"{hero.Name} CALLED A JET STREAM" : $"{hero.Name} UNLEASHED A TWISTER");
                    Say(jet ? "jet" : "twister", hero.Name, force: true);
                    Feed($"{TeamColor(hero.Team, hero.Name)} used <b>{(jet ? "JET STREAM" : "TWISTER")}</b>");
                    _sfx.Play(jet ? "jet" : "twister", 0.9f);
                    _fx.Shake(jet ? 0.15f : 0.4f);
                    _relay.Send(new SpecialMsg { id = hero.Id, kind = jet ? "jet" : "twister", name = hero.Name });
                    break;
                case "predict":
                    _crowd.Predict(m.id, m.opt);
                    break;
                // The relay's one-time token for this flight: the score post must carry it.
                case "flight":
                    _flightToken = m.token;
                    break;
                case "admin":
                    Admin(m.cmd, m.text);
                    break;
                case "react":
                    if (Array.IndexOf(ReactionKinds, m.r) < 0 || !_crowd.Members.TryGetValue(m.id, out var fan)) break;
                    _fx.Rise(Art.Reaction(m.r), new Vector2(Random.Range(-7.5f, 7.5f), _camY - 9.5f), fan.Name);
                    _sfx.Play("react", 0.35f, 0.15f);
                    if (_state == State.Run) _stats.Reactions++;
                    _reactTimes.Enqueue(Time.time);
                    while (_reactTimes.Count > 0 && Time.time - _reactTimes.Peek() > 3) _reactTimes.Dequeue();
                    if (_reactTimes.Count >= 8 && _hypeCooldown <= 0)
                    {
                        _hypeCooldown = 10;
                        Banner("THE CROWD GOES WILD!");
                        Say("wild", force: true);
                        _fx.Confetti(new Vector2(0, _camY));
                        _sfx.Play("wild");
                    }
                    break;
                case "play" when _state == State.Run && !_finalOn:
                    Play(m.id, m.card, m.x / 10f, m.y / 10f);
                    break;
            }
        }

        // ------------------------------------------------------------------ world events

        void OnRing(Vector2 p, bool gold, string by)
        {
            if (_state == State.Run)
            {
                var pts = _stats.Ring(_runT, gold);
                _sfx.PlayPitch(gold ? "ring_gold" : "ring", 0.8f, 1 + (_stats.Combo - 1) * 0.12f);
                _fx.Text(p + Vector2.up * 2.6f, _stats.Combo > 1 ? $"+{pts}  x{_stats.Combo}" : $"+{pts}", Tuning.Gold, 4);
                if (_stats.Combo == 3) Say("combo3");
                if (_stats.Combo == RunStats.MaxComboLevel) { Say("combo5", force: true); _sfx.Play("combo_max"); SlowMo(0.4f, 0.45f); }
            }
            else _sfx.Play(gold ? "ring_gold" : "ring", 0.8f, 0.1f);
            _fx.Burst(p, gold ? Tuning.Gold : Tuning.TailColor, 20, 9);
            _fx.Text(p + Vector2.up * 1.6f, string.IsNullOrEmpty(by) ? (gold ? "GOLDEN LIFT!" : "LIFT!") : $"THANKS {by}!", gold ? Tuning.Gold : Tuning.TailColor);
        }

        void OnZap(Vector2 p)
        {
            var hitPlayer = !float.IsNaN(p.y);
            _sfx.Play(hitPlayer ? "zap" : "thunder", hitPlayer ? 1 : 0.6f);
            _fx.Shake(hitPlayer ? 0.8f : 0.2f);
            _flashT = hitPlayer ? 0.25f : 0.1f;
            if (hitPlayer) { _fx.Burst(p, new Color(1, 1, 0.7f), 26, 11); _fx.Text(p + Vector2.up * 1.6f, "ZAPPED!", new Color(1, 1, 0.7f)); PlayerHit(); }
        }

        // Today's Golden Feather: hidden at the same spot all day, so the queue learns where to point.
        void OnFeather(Vector2 p)
        {
            if (_state != State.Run) return;
            var pts = _stats.FoundFeather();
            _sfx.Play("feather");
            SlowMo(0.35f, 0.7f);
            _fx.Burst(p, Tuning.Gold, 30, 12);
            _fx.Confetti(p);
            _fx.Text(p + Vector2.up * 2.2f, $"GOLDEN FEATHER! +{pts}", Tuning.Gold, 5);
            Banner("TODAY'S GOLDEN FEATHER FOUND!");
            Say("feather", force: true);
            Feed($"<color=#ffd15a>{_playerName}</color> found the <b>GOLDEN FEATHER</b>");
        }

        // Slow-motion beats for the big moments, in real seconds. A stronger slow-mo already running wins.
        void SlowMo(float scale, float seconds)
        {
            if (_slowT > 0 && scale > _slowScale) return;
            _slowScale = scale;
            _slowT = seconds;
        }

        void OnCloseCall(Vector2 p)
        {
            if (_state != State.Run) return;
            var pts = _stats.CloseCall();
            _sfx.Play("closecall", 0.8f);
            SlowMo(0.5f, 0.2f);
            _fx.Text(p + Vector2.up * 2.2f, $"CLOSE CALL! +{pts}", new Color(1, 0.6f, 0.85f), 4.2f);
            Say("close");
        }

        void PlayerHit()
        {
            if (_state != State.Run) return;
            _stats.Hit();
            SlowMo(0.1f, 0.06f);   // hit-stop
            Say("hit");
        }

        // Final Gust: the last seconds hand the flyer to the crowd. Per-capita taps, so a big team can't win on size alone.
        void TickFinal(float dt)
        {
            var final = _runT >= Tuning.RunSeconds - Tuning.FinalSeconds;
            if (final && !_finalOn)
            {
                _finalOn = true;
                Banner("FINAL GUST · EVERYONE TAP!");
                Say("final", force: true);
                _sfx.Play("final");
                Feed("<color=#ffd15a>FINAL GUST!</color> tap to push the flyer");
            }
            if (!_finalOn) { _world.ExtraLift = 0; return; }
            var decay = Mathf.Exp(-1.6f * dt);
            _tailPush *= decay;
            _stormPush *= decay;
            _world.ExtraLift = Mathf.Clamp((_tailPush - _stormPush) * 2.2f, -Tuning.FinalMaxLift, Tuning.FinalMaxLift);
            var share = _tailPush + _stormPush < 0.01f ? 0.5f : _tailPush / (_tailPush + _stormPush);
            var rt = _ui.TugTail.rectTransform;
            rt.sizeDelta = new Vector2(Mathf.Lerp(rt.sizeDelta.x, Mathf.Lerp(26, 700, share), dt * 8), 26);
        }

        void ApplySky(SkyModifier sky)
        {
            _sky = sky;
            _world.Modifier = sky;
            _player.GravityScale = sky.GravityScale;
            _ui.SkyChip.text = $"TODAY'S SKY · <b>{sky.Name}</b> · <color=#eef3ff>{sky.Blurb}</color>";
            _ui.HudSky.text = $"TODAY'S SKY · {sky.Name}";
        }

        // Booth staff, from the dashboard (PIN checked by the relay).
        void Admin(string cmd, string text)
        {
            if (cmd == null) return;
            if (cmd.StartsWith("sky:") && Sky.ByName(cmd[4..]) is { } sky)
            {
                ApplySky(sky);
                if (_state == State.Attract) _world.ResetSky(_seed);
                Banner($"TODAY'S SKY · {sky.Name}");
            }
            else if (cmd == "pro") { _recordPro = true; Banner("NEXT RUN RECORDS THE PRO GHOST"); }
            else if (cmd == "announce" && !string.IsNullOrWhiteSpace(text)) { Banner(text); _ui.Ticker.text = text; _tickerT = 5; }
            else if (cmd == "reset")
            {
                _board.ResetToday();
                _windsToday.Clear();
                try { _board.Save(); } catch (Exception ex) { Debug.LogError($"Could not save leaderboard: {ex.Message}"); }
                if (_state == State.Attract) EnterAttract();
                Banner("NEW DAY · BOARDS RESET");
            }
        }

        void ShowSkinStep(bool on)
        {
            _skinStep = on;
            _ui.LettersGroup.alpha = on ? 0 : 1;
            _ui.SkinsGroup.alpha = on ? 1 : 0;
            _ui.InitialsTitle.text = on ? "PICK YOUR WISP" : "ENTER YOUR CALLSIGN";
        }

        void TickSkin()
        {
            if (Pressed(Key.LeftArrow, gp => gp.dpad.left)) { _skin = (_skin + Skins.Names.Length - 1) % Skins.Names.Length; _sfx.Play("ui_move"); }
            if (Pressed(Key.RightArrow, gp => gp.dpad.right)) { _skin = (_skin + 1) % Skins.Names.Length; _sfx.Play("ui_move"); }
            if (Pressed(Key.DownArrow, gp => gp.dpad.down)) { _assist = !_assist; _sfx.Play("ui_move"); }
            if (Pressed(Key.Backspace, gp => gp.buttonEast)) { ShowSkinStep(false); return; }
            for (var i = 0; i < Skins.Names.Length; i++)
            {
                var on = i == _skin;
                _ui.SkinFrames[i].color = on ? new Color(0.37f, 0.88f, 1f, 0.22f + Mathf.Sin(_stateT * 6) * 0.06f) : new Color(1, 1, 1, 0.07f);
                _ui.SkinWisps[i].rectTransform.localScale = Vector3.one * (on ? 1.1f + Mathf.Sin(_stateT * 4) * 0.04f : 0.85f);
            }
            _ui.SkinName.text = Skins.Names[_skin];
            _ui.SkinName.color = Skins.Tints[_skin] == Color.white ? Tuning.TailColor : Skins.Tints[_skin];
            _ui.AssistChip.text = _assist ? "<color=#5ee1ff>ASSIST ON</color> · auto-steer, you just flap" : "Assist off · press ▼ for one-button play";
            Shot("2b-wisp", 0.8f);
            if ((FlapPressed && _stateT > 0.25f) || _stateT > 8 || (_autopilot && _stateT > 1.6f)) EnterCountdown();
        }

        // CALL IT shows in the crowd-call card while it's open.
        void ShowPredictions()
        {
            if (!_crowd.PredictionsOpen) return;
            var counts = new int[Crowd.Brackets.Length];
            foreach (var o in _crowd.Predictions.Values) counts[o]++;
            var total = Mathf.Max(1, _crowd.Predictions.Count);
            var top = Array.IndexOf(counts, counts.Max());
            _ui.VotePanel.alpha = Mathf.MoveTowards(_ui.VotePanel.alpha, 1, Time.deltaTime * 4);
            _ui.VoteTitle.text = $"CALL IT  {Mathf.Max(0, Mathf.CeilToInt(PredictSeconds - _runT))}s";
            _ui.VoteA.text = $"How high will {new string(_initials)} fly?";
            _ui.VoteB.text = _crowd.Predictions.Count == 0 ? "<color=#9aa6d6>predict on your phone</color>" : $"Crowd says {Crowd.Brackets[top]}<pos=88%>{counts[top]}";
            Ui.SetBar(_ui.VoteABar, 0);
            Ui.SetBar(_ui.VoteBBar, (float)counts[top] / total);
            Ui.SetBar(_ui.VoteTimer, _state == State.Run ? (PredictSeconds - _runT) / PredictSeconds : 1);
        }

        void Say(string key, string name = null, bool force = false)
        {
            if (!force && _sayCooldown > 0) return;
            var options = Lines[key];
            _ui.Ticker.text = options[Random.Range(0, options.Length)].Replace("{P}", _playerName).Replace("{N}", name ?? "");
            _tickerT = 3.2f;
            _sayCooldown = 2.5f;
        }

        void OnLayer(int layer)
        {
            if (_state != State.Run) return;
            if (layer == 7) Say("layer7");
            _sfx.Play("layer");
            Banner($"LAYER {layer}  ·  {Tuning.LayerNames[layer - 1]}");
            Feed($"{_playerName} reached layer {layer}");
        }

        // ------------------------------------------------------------------ helpers

        void UpdateHud()
        {
            var y = _player.transform.position.y;
            var left = Mathf.Max(0, Tuning.RunSeconds - _runT);
            var hurry = left < 10;
            _ui.Time.text = Mathf.CeilToInt(left).ToString();
            _ui.Time.color = hurry ? new Color(1, 0.6f, 0.6f) : Ui.Ink;
            _ui.TimeRing.fillAmount = left / Tuning.RunSeconds;
            _ui.TimeRing.color = hurry ? new Color(1, 0.45f, 0.5f) : Tuning.TailColor;
            _ui.Altitude.text = $"{Tuning.Meters(y):N0}<size=60%> m</size>";
            var layer = Tuning.LayerOf(y);
            _ui.LayerName.text = $"LAYER {layer}/9  ·  <color=#eef3ff>{Tuning.LayerNames[layer - 1]}</color>";
            for (var i = 0; i < _ui.Pips.Length; i++)
                _ui.Pips[i].color = i < Mathf.FloorToInt(_player.Stamina) ? Tuning.TailColor : new Color(1, 1, 1, 0.12f);

            // altimeter: track runs y=920 (ground) to y=120 (summit) inside the left panel
            float AltY(float wy) => -(920 - Mathf.Clamp01(wy / Tuning.SummitY) * 800);
            _ui.AltPlayer.anchoredPosition = new Vector2(352, AltY(y));
            _ui.AltPar.anchoredPosition = new Vector2(352, AltY(Tuning.ParY));
            _ui.AltGhost.gameObject.SetActive(_racing != null);
            if (_racing != null)
            {
                var gy = _racing.At(_runT).y;
                _ui.AltGhost.anchoredPosition = new Vector2(352, AltY(gy));
                var d = Tuning.Meters(y) - Tuning.Meters(gy);
                _ui.GhostDelta.text = $"<color=#9aa6d6>vs {_racing.name}'s ghost</color>\n" + (d >= 0 ? $"<color=#5ee1ff>+{d:N0} m ahead</color>" : $"<color=#ff9aa2>{-d:N0} m behind</color>");
            }
            else _ui.GhostDelta.text = "<color=#9aa6d6>First flight of the day:\nyou set the ghost.</color>";

            _ui.ComboGroup.alpha = Mathf.MoveTowards(_ui.ComboGroup.alpha, _stats.Combo >= 2 ? 1 : 0, Time.deltaTime * 5);
            if (_stats.Combo >= 2)
            {
                _ui.Combo.text = $"COMBO x{_stats.Combo}";
                _ui.Combo.color = _stats.Combo >= 4 ? new Color(1f, 0.55f, 0.8f) : Tuning.Gold;
                _ui.Combo.transform.localScale = Vector3.one * (1 + _stats.ComboLeft(_runT) * 0.08f);
            }
            Ui.SetBar(_ui.ComboBar, _stats.ComboLeft(_runT));
            _ui.CrowdHeader.text = $"THE CROWD <color=#9aa6d6><size=70%>· {_crowd.Members.Count}</size></color>";
            _ui.TailCount.text = $"{_crowd.Count(Crowd.Tail)}";
            _ui.StormCount.text = $"{_crowd.Count(Crowd.Storm)}";
            var fy = _player.transform.position.y;
            Ui.SetBar(_ui.TailBar, (float)_world.LiveCards(Crowd.Tail, fy) / _crowd.Cap(Crowd.Tail));
            Ui.SetBar(_ui.StormBar, (float)_world.LiveCards(Crowd.Storm, fy) / _crowd.Cap(Crowd.Storm));
            var secrets = _state == State.Run ? _world.SecretsAhead(fy) : 0;
            _ui.Secrets.text = secrets == 0 ? "" : $"THE LINE KNOWS {secrets} SECRET{(secrets == 1 ? "" : "S")}";
            _ui.Secrets.alpha = secrets == 0 ? 0 : 0.75f + 0.25f * Mathf.Sin(Time.time * 5);
            _ui.Feed.text = _feed.Count > 0 ? string.Join("\n", _feed) : "<color=#9aa6d6>Scan the code below to\njoin the crowd mid-flight.</color>";
        }

        void ShowGhost(Vector2 pos, GhostRun g)
        {
            _ghostSr.gameObject.SetActive(true);
            _ghostSr.transform.position = pos;
            _ghostLabel.text = $"{(g.pro ? "PRO" : "GHOST")} · {g.name}";
        }

        void Feed(string line)
        {
            _feed.AddFirst(line);
            while (_feed.Count > 6) _feed.RemoveLast();
        }

        void Banner(string text)
        {
            _ui.Banner.text = text;
            _bannerT = 2.4f;
        }

        static string TeamColor(string team, string name) => $"<color=#{(team == Crowd.Storm ? "c77dff" : "5ee1ff")}>{name}</color>";

        void SendState()
        {
            _relay.Send(new StateMsg
            {
                phase = _state == State.Run ? "run" : _state == State.Results ? "results" : "attract",
                player = _state is State.Run or State.Countdown or State.Results ? _playerName : "",
                alt = Tuning.Meters(_player.transform.position.y),
                layer = Tuning.LayerOf(_player.transform.position.y),
                time = Mathf.Max(0, Tuning.RunSeconds - _runT),
                tail = (float)_world.LiveCards(Crowd.Tail, _player.transform.position.y) / _crowd.Cap(Crowd.Tail),
                storm = (float)_world.LiveCards(Crowd.Storm, _player.transform.position.y) / _crowd.Cap(Crowd.Storm),
                crowd = _crowd.Members.Count,
                par = Tuning.Meters(Tuning.ParY),
                top = Tuning.Meters(Tuning.SummitY)
            });
        }

        void SendSky()
        {
            var f = (Vector2)_player.transform.position;
            _skyBuf.Clear();
            _world.WriteSky(_skyBuf, f);
            _relay.Send(new SkyMsg
            {
                rt = _runT,
                fx = Mathf.RoundToInt(f.x * 10), fy = Mathf.RoundToInt(f.y * 10),
                vx = Mathf.RoundToInt(_player.Velocity.x * 10), vy = Mathf.RoundToInt(_player.Velocity.y * 10),
                o = _skyBuf.ToArray(),
                tl = _world.LiveCards(Crowd.Tail, f.y), tc = _crowd.Cap(Crowd.Tail),
                sl = _world.LiveCards(Crowd.Storm, f.y), sc = _crowd.Cap(Crowd.Storm),
                sec = _world.SecretsAhead(f.y)
            });
        }

        void SendYou(CrowdMember m, bool ok, string card = null, string why = null)
        {
            if (m == null) return;
            _relay.Send(new YouMsg { id = m.Id, e = Mathf.FloorToInt(m.Energy * 10), pts = m.Points, ok = ok, card = card ?? "", why = why ?? "" });
        }

        // THE LINE KNOWS: a phone played a card at (x, height above the flyer). The game is the authority on
        // energy, team caps and spacing; secrets are silent, and a mirage even lies in the feed.
        void Play(int id, string card, float x, float ahead)
        {
            var fy = _player.transform.position.y;
            var team = Cards.TeamOf(card);
            var at = new Vector2(Mathf.Clamp(x, -Tuning.PlayHalfWidth, Tuning.PlayHalfWidth), fy + Mathf.Clamp(ahead, Tuning.PlayMinAhead, Tuning.PlayMaxAhead));
            var why = _crowd.CheckPlay(id, card, team == null || card == Cards.Flare ? 0 : _world.LiveCards(team, fy), out var m);
            if (why == null && card != Cards.Flare && !_world.CanPlace(at)) why = "space";
            if (why != null) { SendYou(m, false, card, why); return; }

            _crowd.Spend(m, card);
            switch (card)
            {
                case Cards.Thermal:
                    _world.AddRing(at, false, m.Name, m.Id);
                    _sfx.Play("spawn_tail", 0.6f);
                    Feed($"{TeamColor(m.Team, m.Name)} opened a thermal");
                    break;
                case Cards.Cloud:
                    _world.AddCloud(at, 1.5f, 0.6f, true, m.Name, m.Id);
                    _sfx.Play("spawn_storm", 0.6f);
                    Feed($"{TeamColor(m.Team, m.Name)} brewed a storm");
                    break;
                case Cards.Updraft:
                case Cards.Squall:
                    _world.AddSecret(at, card == Cards.Updraft, m.Name, m.Id);
                    break;
                case Cards.Mirage:
                    var tails = _crowd.Members.Values.Where(t => t.Team == Crowd.Tail).ToList();
                    var shown = tails.Count > 0 ? tails[Random.Range(0, tails.Count)].Name : null;
                    _world.AddMirage(at, shown, m.Name, m.Id);
                    _sfx.Play("spawn_tail", 0.6f);
                    if (shown != null) Feed($"{TeamColor(Crowd.Tail, shown)} opened a thermal");
                    break;
                case Cards.Flare:
                    var exposed = _world.Flare(at, 3.5f);
                    _fx.Burst(at, Tuning.Gold, 34, 12);
                    _fx.Text(at + Vector2.up * 1.6f, exposed > 0 ? $"FLARE! {exposed} EXPOSED" : "FLARE", Tuning.Gold, 4);
                    _sfx.Play("secret", 0.8f);
                    if (exposed > 0)
                    {
                        m.Points += exposed * Cards.FlarePointsPerSecret;
                        Banner($"{m.Name}'s FLARE EXPOSED {exposed} SECRET{(exposed == 1 ? "" : "S")}");
                        Say("flare", m.Name, force: true);
                    }
                    Feed($"{TeamColor(m.Team, m.Name)} fired a <color=#ffd15a>flare</color>");
                    break;
            }
            _relay.Send(new SpawnMsg { id = m.Id, kind = card });
            SendYou(m, true, card);
        }

        void OnCardHit(int owner, string card, Vector2 p)
        {
            if (_state != State.Run) return;
            var m = _crowd.Credit(owner, Cards.Points(card));
            if (m == null) return;
            _fx.Text(p + Vector2.down * 1.4f, $"+{Cards.Points(card)} {m.Name}", m.Team == Crowd.Tail ? Tuning.TailColor : Tuning.StormColor, 3);
            SendYou(m, true);
        }

        // Stills for README/devpost: -shots <dir> saves one PNG per moment, once.
        readonly HashSet<string> _shotsTaken = new();
        void Shot(string name, float atStateTime)
        {
            if (_shotDir == null || _shotsTaken.Contains(name) || (_state == State.Run ? _runT : _stateT) < atStateTime) return;
            _shotsTaken.Add(name);
            Directory.CreateDirectory(_shotDir);
            ScreenCapture.CaptureScreenshot(Path.Combine(_shotDir, name + ".png"));
        }

        // ------------------------------------------------------------------ input (keyboard, any gamepad, or the bot)

        // Chase the nearest ring overhead, flap whenever falling. Good enough to reach the mid layers.
        (float, bool, bool) Bot(float dt)
        {
            _botCooldown -= dt;
            var flap = _player.Velocity.y < 2 && _player.Stamina >= 1 && _botCooldown <= 0;
            if (flap) _botCooldown = 0.3f;
            return (SteerToRing(), flap, true);
        }

        float SteerToRing()
        {
            var p = (Vector2)_player.transform.position;
            var tx = _world.NearestRingAbove(p) ?? 0;
            return Mathf.Clamp((tx - p.x) * 0.6f, -1, 1);
        }

        static bool FlapPressed =>
            Keyboard.current is { } kb && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
            || Gamepad.current is { } gp && (gp.buttonSouth.wasPressedThisFrame || gp.rightTrigger.wasPressedThisFrame);

        static bool FlapHeld =>
            Keyboard.current is { } kb && (kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed)
            || Gamepad.current is { } gp && (gp.buttonSouth.isPressed || gp.rightTrigger.isPressed);

        static float Steer
        {
            get
            {
                float s = 0;
                if (Keyboard.current is { } kb) s += (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0);
                if (Gamepad.current is { } gp) s += gp.leftStick.x.ReadValue() + gp.dpad.x.ReadValue();
                return Mathf.Clamp(s, -1, 1);
            }
        }

        static bool AnyPressed =>
            Keyboard.current?.anyKey.wasPressedThisFrame == true
            || Gamepad.current is { } gp && gp.allControls.Any(c => c is UnityEngine.InputSystem.Controls.ButtonControl b && b.wasPressedThisFrame);

        static bool Pressed(Key key, Func<Gamepad, UnityEngine.InputSystem.Controls.ButtonControl> pad) =>
            Keyboard.current?[key].wasPressedThisFrame == true || Gamepad.current is { } gp && pad(gp).wasPressedThisFrame;
    }
}
