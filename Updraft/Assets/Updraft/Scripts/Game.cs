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
    // Launch args: -relay http://host:5080  -room ABCD  -autopilot  -democrowd (bot phones, no relay needed)
    //              -shots <dir> (saves stills for the README/video)
    public class Game : MonoBehaviour
    {
        [Header("Art overrides (optional: Resources/Art sprites are used otherwise)")]
        public Sprite flyerSprite;
        public Sprite ringSprite;
        public Sprite cloudSprite;

        enum State { Attract, Initials, Countdown, Run, Results }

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
        float _camY, _stateT, _runT, _sendT, _recT, _bannerT, _flashT, _attractT, _boardT, _directorT, _botCooldown, _idleT;
        int _shotN;
        bool _summit, _recordPro, _autopilot, _showWinds, _demoCrowd, _demoRun;
        readonly char[] _initials = { 'A', 'A', 'A' };
        int _initialPos;
        string _playerName = "AAA";
        GhostRun _recording, _racing;
        readonly LinkedList<string> _feed = new();
        readonly Dictionary<string, (string team, int total)> _windsToday = new();

        RunStats _stats = new();
        SkyModifier _sky;
        int _skin;
        bool _assist, _skinStep;
        const float PredictSeconds = 8f;   // CALL IT stays open through the countdown and the first seconds of flight
        float _tickerT, _sayCooldown, _skyT;
        readonly List<int> _skyBuf = new();
        string _flightToken;
        int _heat = -1;
        bool _finalOn, _aheadOfGhost;
        readonly DemoCrowd _demo = new();
        float _slowT, _slowScale = 1;
        Duel _duel;               // a friend's flight from a card link: same sky, their climb as the ghost
        ScoreEntry _chase;        // the next name to beat on today's board
        bool _pointer, _casual;   // the flyer is on the mouse or a touchscreen; -skill casual: a clumsier autopilot
        float _clock, _holdT, _aimT, _aim;
        string _secret;
        List<string> _badges = new();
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
            ["final"] = new[] { "TEN SECONDS! The perfect zone just got bigger!", "FINAL 10! Phones up, every drop counts!" },
            ["perfectTail"] = new[] { "PERFECT lift from {N}!", "{N} reads {P} like a book!" },
            ["perfectStorm"] = new[] { "{N} drops a PERFECT storm!", "Nowhere to hide from {N}!" },
            ["dropTail"] = new[] { "{N}'s thermal lands right on time!", "Lift from the line, thanks {N}!" },
            ["dropStorm"] = new[] { "{N} saw that coming!", "{N}'s cloud cuts {P} off!" },
            ["layer7"] = new[] { "Aurora Veil! The air gets thin up here.", "Northern lights for {P}!" },
            ["passed"] = new[] { "{P} just passed {N}!", "{N} drops a place. Go on, {P}!" },
            ["summit"] = new[] { "CLOUD NINE! {P} touched the top of the sky!" },
            ["feather"] = new[] { "{P} found today's GOLDEN FEATHER! Tell no one where.", "The Golden Feather! {P} knows the secret spot!" },
        };

        void Start()
        {
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            ReadArgs();
            Application.targetFrameRate = Soak.On ? -1 : 120;
            _cam = Camera.main;
            _board = Soak.On ? new Leaderboard() : Leaderboard.Load();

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
            _world.Zapped += OnZap;
            _world.FeatherTaken += OnFeather;
            _world.LayerEntered += OnLayer;
            _world.DropHit += OnDropHit;

            if (_duel != null) { _seed = _duel.Seed; ApplySky(_duel.Sky); }
            _relay = new Relay(_relayBase.Replace("http", "ws") + "/ws?role=game&room=" + _room + "&gk=" + ScreenKey());
            StartCoroutine(FetchJoinQr());
            EnterAttract();
        }

        // A random key this PC (or browser) keeps: the relay lets nobody else take a room over while this screen is live,
        // and a restarted game still gets its own room straight back.
        static string ScreenKey()
        {
            var key = PlayerPrefs.GetString("screen-key", "");
            if (key.Length > 0) return key;
            key = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString("screen-key", key);
            PlayerPrefs.Save();
            return key;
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
                if (args[i] == "-duel") _duel = Duel.Parse(args[i + 1]);
                if (args[i] == "-skill") _casual = args[i + 1] == "casual";
                if (args[i] == "-soak" && int.TryParse(args[i + 1], out var flights))
                {
                    var at = args.IndexOf("-soakOut");
                    Soak.Begin(flights, at >= 0 && at + 1 < args.Count ? args[at + 1] : "soak.csv");
                }
                if (args[i] == "-shots") _shotDir = args[i + 1];
                if (args[i] == "-record")
                {
                    var at = args.IndexOf("-recordSeconds");
                    FrameRecorder.Begin(args[i + 1], at >= 0 && at + 1 < args.Count ? float.Parse(args[at + 1], System.Globalization.CultureInfo.InvariantCulture) : 120);
                }
            }
            _autopilot = args.Contains("-autopilot") || Soak.On;
            _demoCrowd = args.Contains("-democrowd");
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
            var real = Soak.On ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            _clock += real;
            _slowT -= real;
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

            // Staff (or a flyer who has to go): Esc or the pad's Select drops the flight, nothing is saved.
            if (_state != State.Attract && Pressed(Key.Escape, gp => gp.selectButton)) Abort("stopped");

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
            // Lightning flash, capped low and short (photosensitivity: no full-white strobes).
            _flashT = Mathf.Max(0, _flashT - dt);
            _ui.Flash.color = new Color(1, 1, 0.92f, _flashT * 0.9f);
            _tickerT -= dt;
            _sayCooldown -= dt;
            _ui.Ticker.alpha = Mathf.Clamp01(_tickerT * 1.5f);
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

        static int DateSeed => int.Parse(DateTime.Now.ToString("yyyyMMdd"));
        GhostRun ToRace => _duel != null ? _duel.Ghost : _board.GhostToRace;

        // Leaves a flight nobody is finishing: no score, no board, phones go back to waiting.
        void Abort(string why)
        {
            Debug.Log($"UPDRAFT run dropped: {_playerName} {why}");
            _slowT = 0;
            _finalOn = false;
            _world.ShowLanes(0, false);
            if (_crowd.PredictionsOpen) { _crowd.ClosePredictions(); _relay.Send(new PredictCloseMsg()); }
            EnterAttract();
        }

        void EnterAttract()
        {
            // A booth PC left on overnight starts the new day by itself: new sky, empty boards.
            if (_duel == null && _seed != DateSeed) { _seed = DateSeed; _windsToday.Clear(); ApplySky(Sky.ForDay(_seed)); }
            _state = State.Attract;
            _stateT = _attractT = _boardT = 0;
            _showWinds = false;
            _racing = ToRace;
            _world.ResetSky(_seed);
            _player.gameObject.SetActive(false);
            _ui.Show(_ui.Attract);
            _sfx.SetIntensity(0);
            RenderBoard();
            _ui.Prompt.text = _duel != null ? $"CLICK TO BEAT {_duel.Ghost.name}" : "SPACE OR CLICK TO FLY";
            _ui.Ghost.text = _duel != null ? $"<color=#ffd15a>{_duel.Ghost.name}</color> flew this sky to {_duel.Ghost.score:N0}. Your turn."
                : _racing != null ? $"Today's ghost to beat: <color=#ffd15a>{_racing.name}</color> · {_racing.score:N0}{(_racing.pro ? "  <color=#5ee1ff>PRO</color>" : "")}" : "";
        }

        void RenderBoard()
        {
            static string Medal(int i) => i switch { 0 => "#ffd15a", 1 => "#d9e2ff", 2 => "#f0a56b", _ => "#9aa6d6" };
            if (!_showWinds)
            {
                _ui.BoardTitle.text = "TODAY'S TOP FLYERS";
                var rows = _board.Top(8).Select((e, i) => $"<color={Medal(i)}><b>{i + 1}</b></color>   {e.name}<pos=74%><color=#ffd15a>{e.score:N0}</color>").ToList();
                _ui.Board.text = rows.Count > 0 ? string.Join("\n", rows) : "<color=#9aa6d6>No flights yet.\nBe the first legend\nof the day.</color>";
            }
            else
            {
                _ui.BoardTitle.text = "TODAY'S TOP WINDS";
                var rows = _windsToday.OrderByDescending(w => w.Value.total).Take(8)
                    .Select((w, i) => $"<color={Medal(i)}><b>{i + 1}</b></color>   <color={(w.Value.team == Crowd.Storm ? "#c77dff" : "#5ee1ff")}>●</color> {w.Key}<pos=74%><color=#ffd15a>{w.Value.total}</color>").ToList();
                _ui.Board.text = rows.Count > 0 ? string.Join("\n", rows) : "<color=#9aa6d6>The crowd scores too.\nScan the code and\nclaim the top spot.</color>";
            }
        }

        void TickAttract(float dt)
        {
            _attractT += dt;
            if (_duel == null && _seed != DateSeed) { EnterAttract(); return; }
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
            _ui.CrowdCount.text = _crowd.People.Count() switch { 0 => "Be the first wind", 1 => "1 wind connected", var n => $"{n} winds connected" };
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
            // Click or tap: upper half of a letter = next, lower half = back, hold to run through the alphabet.
            if (Pointer.current is { } ptr && ptr.press.isPressed)
            {
                _holdT = ptr.press.wasPressedThisFrame ? 0 : _holdT + Time.unscaledDeltaTime;
                var step = ptr.press.wasPressedThisFrame || _holdT > 0.4f;
                if (step && _holdT > 0.4f) _holdT = 0.32f;
                for (var i = 0; step && i < 3; i++)
                    if (Over(_ui.SlotFrames[i].rectTransform, 45, out var at)) { _initialPos = i; Cycle(at.y >= 0 ? 1 : -1); }
                if (ptr.press.wasPressedThisFrame && _stateT > 0.2f && Over(_ui.NextPill, 10, out _)) { ShowSkinStep(true); _stateT = 0; _sfx.Play("ui_confirm"); return; }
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
            _racing = ToRace;
            _chase = NextToBeat(0);
            _feed.Clear();
            _ui.VotePanel.alpha = 1;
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
            _stateT = _runT = _recT = _directorT = _idleT = 0;
            _summit = false;
            _recording = new GhostRun { name = _playerName, day = Leaderboard.Today, pro = _recordPro };
            _ui.Show(_ui.Hud);
            // A side nobody in the line plays gets sky spirits (bot phones), so a flyer who walks up alone still meets
            // a crowd and a lone phone still has someone to beat. No relay means no phones: spirits play both sides.
            foreach (var id in _crowd.Members.Keys.Where(Crowd.IsSpirit).ToList()) _crowd.Leave(id);
            _demo.Sides = _demoCrowd ? new[] { Crowd.Tail, Crowd.Storm } : _crowd.EmptySides();
            _demoRun = _demo.Sides.Length > 0;
            if (!_demoCrowd && _demoRun)
                Feed(!_relay.Connected ? "<color=#ffd15a>Relay offline</color> · sky spirits play the crowd"
                    : _demo.Sides.Length == 2 ? "<color=#ffd15a>No phones yet</color> · sky spirits play the wind"
                    : $"Nobody on {SideName(_demo.Sides[0])} yet · sky spirits play it");
            _relay.Send(new RunStartMsg { player = _playerName });
            foreach (var cm in _crowd.People) SendYou(cm);
            Say("start", force: true);
        }

        void TickRun(float dt)
        {
            _runT += dt;
            // Walked away mid-flight: ask once, then hand the booth to the next fan. Nothing is saved.
            _idleT = _autopilot || AnyPressed || FlapHeld || Keyboard.current?.anyKey.isPressed == true || Gamepad.current?.leftStick.ReadValue().magnitude > 0.2f ? 0 : _idleT + dt;
            if (_idleT > 8 && _idleT - dt <= 8) Banner("STILL THERE? TAP TO FLAP");
            if (_idleT > 15) { Abort("walked away"); return; }
            if ((_skyT -= dt) <= 0) { _skyT = 0.2f; SendSky(); }
            if (_demoRun) foreach (var (id, lane, perfect) in _demo.Tick(dt, _player.transform.position, _player.Velocity, _crowd)) TakeDrop(id, lane, perfect);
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
            _world.ShowLanes(_player.transform.position.y, true);
            if (_world.StormAhead(_player.transform.position)) _player.Wary();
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
                var pace = _runT / Tuning.RunSeconds * _sky.ParY;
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

            TickChase();
            TickCallIt();
            UpdateHud();
            _sfx.SetIntensity(0.25f + Tuning.LayerOf(_player.transform.position.y) / (float)Tuning.Layers * 0.75f);
            Shot("4-run-early", 8);
            Shot("5-run-mid", 30);
            Shot("6-run-late", 55);
            Shot("7-final-10", 69);

            if (_player.transform.position.y >= Tuning.SummitY) { _summit = true; Finish(); }
            else if (_runT >= Tuning.RunSeconds) Finish();
        }

        int LiveScore => Mathf.RoundToInt(Tuning.Meters(_player.MaxY) * _sky.AltitudeMult) + _stats.Style;
        ScoreEntry NextToBeat(int score) => _duel == null ? _board.NextAbove(score)
            : score < _duel.Ghost.score ? new ScoreEntry { name = _duel.Ghost.name, score = _duel.Ghost.score } : null;

        // Climbing today's board live: the name just above you, called out as you pass it.
        void TickChase()
        {
            var live = LiveScore;
            ScoreEntry passed = null;
            while (_chase != null && live >= _chase.score) { passed = _chase; _chase = NextToBeat(live); }
            if (passed == null) return;
            if (_chase == null) { Banner(_duel != null ? $"YOU PASSED {passed.name}!" : "YOU LEAD THE DAY!"); _sfx.Play("record", 0.7f); }
            Say("passed", passed.name, force: _chase == null);
        }

        // CALL IT shows through the countdown and the first seconds of flight, then the panel steps aside.
        void TickCallIt()
        {
            if (_crowd.PredictionsOpen) { ShowPredictions(); return; }
            _ui.VotePanel.alpha = Mathf.MoveTowards(_ui.VotePanel.alpha, 0, Time.deltaTime * 3);
        }

        // ------------------------------------------------------------------ results

        void Finish()
        {
            _state = State.Results;
            _stateT = 0;
            _sfx.Play(_summit ? "summit" : "end");
            if (_summit) SlowMo(0.3f, 1.2f);
            _sfx.SetIntensity(0.1f);
            _world.ShowLanes(0, false);

            var maxY = _player.MaxY;
            var meters = Tuning.Meters(maxY);
            var timeLeft = Mathf.Max(0, Tuning.RunSeconds - _runT);
            var score = LiveScore + (_summit ? Mathf.RoundToInt(timeLeft * 100) : 0);
            _finalOn = false;
            if (_summit) Say("summit", force: true);
            var layer = Tuning.LayerOf(maxY);
            // A duel is flown on another day's sky, so it never goes on today's board.
            var rank = _duel != null ? -1 : _board.Submit(new ScoreEntry { name = _playerName, score = score, meters = meters, layer = layer });
            if (rank == 0 && !_summit) _sfx.Play("record", 0.9f);

            var verdict = Crowd.Verdict(maxY, _sky.ParY);
            _crowd.ClosePredictions();
            var prophets = _crowd.AwardPredictions(layer);
            _crowd.Award(verdict);
            foreach (var m in _crowd.People)
                if (m.Points > 0 || _windsToday.ContainsKey(m.Name))
                    _windsToday[m.Name] = (m.Team, (_windsToday.TryGetValue(m.Name, out var w) ? w.total : 0) + m.Points);
            var mvp = _crowd.Mvp(verdict);
            var windRank = _windsToday.OrderByDescending(w => w.Value.total).Select(w => w.Key).ToList();

            _recording.score = score;
            if (_duel == null && _recordPro) { _board.proGhost = _recording; _recordPro = false; }
            else if (_duel == null && (_board.bestGhost == null || _board.bestGhost.day != Leaderboard.Today || score > _board.bestGhost.score)) _board.bestGhost = _recording;
            if (_duel == null && !Soak.On) try { _board.Save(); } catch (Exception ex) { Debug.LogError($"Could not save leaderboard: {ex.Message}"); }
            if (Soak.On) Soak.Flight(score, meters, layer, verdict, _stats, _runT);
            Debug.Log($"UPDRAFT run: {_playerName} score={score} meters={meters} layer={layer} summit={_summit} feather={_stats.Feather} secret={_secret} verdict={verdict} crowd={_crowd.People.Count()}{(_demoRun ? $" spirits={string.Join("+", _demo.Sides)}" : "")}");

            _relay.Send(new RunEndMsg
            {
                verdict = verdict, player = _playerName, alt = meters,
                crowd = _crowd.People.Select(m => new CrowdResult
                {
                    id = m.Id, drops = m.Drops, pts = m.Points,
                    total = _windsToday.TryGetValue(m.Name, out var t) ? t.total : m.Points,
                    rank = windRank.IndexOf(m.Name) + 1,
                    prophet = m.Prophet
                }).ToArray()
            });

            // results card
            _ui.ResultsKicker.text = _duel != null ? (score > _duel.Ghost.score ? $"YOU BEAT {_duel.Ghost.name}" : $"{_duel.Ghost.name} WINS THIS ONE") : _summit ? "YOU REACHED CLOUD NINE" : rank == 0 ? "NEW #1 OF THE DAY" : "FLIGHT COMPLETE";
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
            _ui.ResultsStats.text = $"Score <color=#ffd15a>{score:N0}</color>{(rank < 0 ? "" : $"   ·   <b>#{rank + 1}</b> of {_board.CountToday} today")}\n" +
                                    $"<size=80%><color=#9aa6d6>{meters:N0} m climbed{(_sky.AltitudeMult != 1 ? $" x{_sky.AltitudeMult:0.##} {_sky.Name.ToLowerInvariant()}" : "")}  +  {_stats.Style:N0} style  ·  best combo x{_stats.MaxCombo}</color></size>{ghostLine}";
            var tail = verdict == Crowd.Tail;
            _ui.VerdictStrip.color = (tail ? Tuning.TailColor : Tuning.StormColor) * new Color(1, 1, 1, 0.2f);
            var people = _crowd.People.Count();
            _ui.ResultsVerdict.text = _crowd.Members.Count == 0
                ? "<color=#9aa6d6>No crowd this time.\nScan the code next run and become the weather.</color>"
                : $"<color={(tail ? "#5ee1ff>TAILWIND" : "#c77dff>STORM")} WINS THE CROWD BET</color>\n" +
                  (people == 0 ? "<color=#9aa6d6>The sky spirits played the crowd.\nScan the code and take their place next flight.</color>"
                   : mvp != null ? $"MVP {(tail ? "wind" : "storm")}: <b>{mvp.Name}</b> · {mvp.Points} pts from {mvp.Drops} drops" : $"{people} winds played along") +
                  (prophets.Count > 0 ? $"\n<size=85%><color=#ffd15a>Called it:</color> {string.Join(", ", prophets.Take(4).Select(p => p.Name))}</size>" : "");
            _ui.CardQr.color = Color.clear;
            _ui.CardLabel.text = "";
            _ui.Show(_ui.Results);
            StartCoroutine(PostRun(score, meters, layer, rank, verdict, mvp != null && !Crowd.IsSpirit(mvp.Id) ? mvp.Name : null));
        }

        // Flight card: the relay stores the run, the results screen shows a QR to it.
        IEnumerator PostRun(int score, int meters, int layer, int rank, string verdict, string mvp)
        {
            var path = new List<int>();
            for (var i = 0; i < _recording.ys.Count; i += 10) path.Add(Tuning.Meters(_recording.ys[i]));
            var body = JsonUtility.ToJson(new RunPost
            {
                room = _room, name = _playerName, score = score, meters = meters, layer = layer, summit = _summit, verdict = verdict, mvp = mvp ?? "",
                crowd = _crowd.People.Count(), rank = rank + 1, day = Leaderboard.Today, top = Tuning.Meters(Tuning.SummitY), par = Tuning.Meters(_sky.ParY),
                path = path.ToArray(),
                style = _stats.Style, badges = _badges.ToArray(), sky = _sky.Name, assist = _assist, token = _flightToken ?? "", secs = Mathf.RoundToInt(_runT),
                winds = _crowd.People.Select(m => new WindPost { name = m.Name, team = m.Team, pts = m.Points, total = _windsToday.TryGetValue(m.Name, out var t) ? t.total : m.Points }).ToArray()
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
            _ui.CardLabel.text = "YOUR <color=#5ee1ff>FLIGHT CARD</color>\n<size=80%>scan it, dare a friend</size>";
        }

        void TickResults(float dt)
        {
            _world.Tick(dt, _camY, null);
            _ui.ResultsPrompt.text = _stateT < 2 ? "" : _duel != null ? "SPACE or click for a rematch" : "SPACE or click: next flyer   ·   R: fly again";
            Shot("8-results", 2.5f);
            if (_stateT > 2 && ((_duel != null && FlapPressed) || Pressed(Key.R, gp => gp.buttonNorth))) EnterCountdown();   // same fan, same sky, again
            else if ((_stateT > 2 && FlapPressed) || _stateT > (_autopilot ? 9 : 15)) EnterAttract();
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
                    if (isNew) Feed($"{TeamColor(m.team, m.name)} joined {SideName(member.Team)}");
                    TakeOverFromSpirits(member);
                    SendYou(member);
                    break;
                case "team":
                    var switched = _crowd.Join(m.id, m.name, m.team);
                    Feed($"{TeamColor(m.team, m.name)} switched sides");
                    TakeOverFromSpirits(switched);
                    SendYou(switched);
                    break;
                case "leave":
                    _crowd.Leave(m.id);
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
                case "drop" when _state == State.Run:
                    TakeDrop(m.id, m.lane, m.perfect);
                    break;
            }
        }

        // ------------------------------------------------------------------ world events

        void OnRing(Vector2 p, bool gold, string by)
        {
            if (_state == State.Run)
            {
                var pts = _stats.Ring(_runT, gold);
                _sfx.PlayCombo(gold ? "ring_gold" : "ring", 0.8f, _stats.Combo);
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

        // FINAL 10: the last seconds widen every phone's perfect band. Same game, louder.
        void TickFinal(float dt)
        {
            if (_finalOn || _runT < Tuning.RunSeconds - Tuning.FinalSeconds) return;
            _finalOn = true;
            Banner("FINAL 10 · PERFECT ZONE x2");
            Say("final", force: true);
            _sfx.Play("final");
            Feed("<color=#ffd15a>FINAL 10!</color> the perfect zone doubles");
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
            else if (cmd == "wave")
            {
                // Cloud9 just took a round on stage: a column of golden lift straight up the flyer's path.
                // The relay lights up every phone and stream overlay at the same moment.
                Banner("CLOUD9 WAVE!");
                _sfx.Play("ring_gold");
                if (_state != State.Run) return;
                var f = (Vector2)_player.transform.position;
                var y = f.y + Drops.Ahead(_player.Velocity.y);
                for (var i = 0; i < 4; i++)
                    _world.AddRing(new Vector2(Mathf.Clamp(f.x + Mathf.Sin(i * 1.3f) * 1.2f, -Tuning.HalfWidth + 1.5f, Tuning.HalfWidth - 1.5f), y + i * 3.2f), true, null, null, 1.6f);
                _fx.Burst(f + Vector2.up * 3, Tuning.Gold, 40, 12);
                Feed("<color=#ffd15a>CLOUD9 WAVE</color> · golden lift for the flyer");
                Debug.Log($"UPDRAFT wave: 4 golden rings above {Tuning.Meters(f.y)} m");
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
            var go = false;
            if (PointerDown)
            {
                for (var i = 0; i < Skins.Names.Length; i++)
                    if (Over(_ui.SkinFrames[i].rectTransform, 5, out _)) { _skin = i; _sfx.Play("ui_move"); }
                if (Over(_ui.AssistPill, 5, out _)) { _assist = !_assist; _sfx.Play("ui_move"); }
                go = _stateT > 0.25f && Over(_ui.NextPill, 10, out _);
                if (!go) _stateT = Mathf.Min(_stateT, 1);   // still choosing
            }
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
            if (go || (FlapPressed && !PointerDown && _stateT > 0.25f) || _stateT > 8 || (_autopilot && _stateT > 1.6f)) EnterCountdown();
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
            _ui.AltPar.anchoredPosition = new Vector2(352, AltY(_sky.ParY));
            _ui.AltGhost.gameObject.SetActive(_racing != null);
            if (_racing != null)
            {
                var gy = _racing.At(_runT).y;
                _ui.AltGhost.anchoredPosition = new Vector2(352, AltY(gy));
                var d = Tuning.Meters(y) - Tuning.Meters(gy);
                _ui.GhostDelta.text = $"<color=#9aa6d6>vs {_racing.name}'s ghost</color>\n" + (d >= 0 ? $"<color=#5ee1ff>+{d:N0} m ahead</color>" : $"<color=#ff9aa2>{-d:N0} m behind</color>");
            }
            else _ui.GhostDelta.text = "<color=#9aa6d6>First flight of the day:\nyou set the ghost.</color>";

            _ui.Chase.text = _chase != null ? $"<size=70%><color=#9aa6d6>NEXT TO BEAT</color></size>\n<color=#ffd15a>{_chase.name}  {_chase.score:N0}</color>"
                : _state == State.Run ? "<size=70%><color=#9aa6d6>NOBODY AHEAD</color></size>\n<color=#ffd15a>YOU LEAD</color>" : "";
            _ui.ComboGroup.alpha = Mathf.MoveTowards(_ui.ComboGroup.alpha, _stats.Combo >= 2 ? 1 : 0, Time.deltaTime * 5);
            if (_stats.Combo >= 2)
            {
                _ui.Combo.text = $"COMBO x{_stats.Combo}";
                _ui.Combo.color = _stats.Combo >= 4 ? new Color(1f, 0.55f, 0.8f) : Tuning.Gold;
                _ui.Combo.transform.localScale = Vector3.one * (1 + _stats.ComboLeft(_runT) * 0.08f);
            }
            Ui.SetBar(_ui.ComboBar, _stats.ComboLeft(_runT));
            _ui.CrowdHeader.text = $"THE CROWD <color=#9aa6d6><size=70%>· {_crowd.People.Count()}</size></color>";
            _ui.TailCount.text = $"{_crowd.Count(Crowd.Tail)}";
            _ui.StormCount.text = $"{_crowd.Count(Crowd.Storm)}";
            // Team bars: the share of this flight's drops each side threw.
            var tailDrops = _crowd.Members.Values.Where(c => c.Team == Crowd.Tail).Sum(c => c.Drops);
            var stormDrops = _crowd.Members.Values.Where(c => c.Team == Crowd.Storm).Sum(c => c.Drops);
            var all = Mathf.Max(1, tailDrops + stormDrops);
            Ui.SetBar(_ui.TailBar, (float)tailDrops / all);
            Ui.SetBar(_ui.StormBar, (float)stormDrops / all);
            _ui.Secrets.text = _demoRun ? (_demo.Sides.Length == 2 ? "SKY SPIRITS PLAY THE WIND" : $"SKY SPIRITS PLAY {SideName(_demo.Sides[0]).ToUpperInvariant()}") : tailDrops + stormDrops == 0 ? "" : $"{tailDrops + stormDrops} DROPS THIS FLIGHT";
            _ui.Secrets.alpha = 0.8f;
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
                final = _finalOn,
                crowd = _crowd.People.Count(),
                par = Tuning.Meters(_sky.ParY),
                top = Tuning.Meters(Tuning.SummitY),
                score = _state == State.Run ? LiveScore : 0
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
                o = _skyBuf.ToArray()
            });
        }

        // One phone's points, plus an optional line of feedback ("your thermal lifted BOT!").
        void SendYou(CrowdMember m, string say = null)
        {
            if (m == null) return;
            _relay.Send(new YouMsg { id = m.Id, pts = m.Points, drops = m.Drops, say = say ?? "" });
        }

        // CHARGE & DROP: a phone flicked a charged ring into a lane. It lands in that lane, about DropLead seconds
        // ahead of the flyer. The phone judged its own timing; the game only keeps out impossible rates.
        void TakeDrop(int id, int lane, bool perfect)
        {
            var d = _crowd.TryDrop(id, lane, perfect, _clock);   // real time: slow-mo must not refuse real drops
            if (d == null) return;
            var f = (Vector2)_player.transform.position;
            var at = new Vector2(Drops.LaneX(d.Lane) + Random.Range(-1.1f, 1.1f), f.y + Drops.Ahead(_player.Velocity.y));
            at = _world.DropIn(d, at);
            if (!Crowd.IsSpirit(d.Owner)) _stats.CrowdDrops++;   // CROWD FAVOURITE is earned from people
            var tail = d.Team == Crowd.Tail;
            var c = tail ? Tuning.TailColor : Tuning.StormColor;
            _fx.Burst(at, perfect ? Tuning.Gold : c, perfect ? 26 : 12, perfect ? 10 : 6);
            if (perfect) _fx.Text(at + Vector2.up * 2.4f, "PERFECT!", Tuning.Gold, 3.6f);
            _sfx.Play(tail ? "spawn_tail" : "spawn_storm", perfect ? 0.8f : 0.5f, 0.1f);
            if (perfect) Say(tail ? "perfectTail" : "perfectStorm", d.By);
            Feed($"{TeamColor(d.Team, d.By)} {(tail ? "lift" : "storm")} {(d.Lane == 0 ? "left" : d.Lane == 1 ? "centre" : "right")}{(perfect ? " <color=#ffd15a>PERFECT</color>" : "")}");
        }

        static string SideName(string team) => team == Crowd.Storm ? "Storm" : "Tailwind";

        // A person who joins a side the sky spirits are playing takes it over at once: the spirits on it leave.
        void TakeOverFromSpirits(CrowdMember m)
        {
            if (m == null || Crowd.IsSpirit(m.Id) || _demoCrowd || !_demo.Sides.Contains(m.Team)) return;
            _demo.Sides = _demo.Sides.Where(s => s != m.Team).ToArray();
            foreach (var id in _crowd.Members.Values.Where(c => Crowd.IsSpirit(c.Id) && c.Team == m.Team).Select(c => c.Id).ToList()) _crowd.Leave(id);
            _demoRun = _demo.Sides.Length > 0;
            if (_state == State.Run) Feed($"{TeamColor(m.Team, m.Name)} takes {SideName(m.Team)} from the sky");
        }

        void OnDropHit(Drop d, Vector2 p)
        {
            if (_state != State.Run) return;
            var pts = Drops.Points(d);
            var m = _crowd.Credit(d, pts);
            if (m == null) return;
            var tail = d.Team == Crowd.Tail;   // the ring/cloud already names the thrower on screen
            Say(tail ? "dropTail" : "dropStorm", m.Name);
            SendYou(m, tail ? $"+{pts} · your lift caught {_playerName}!" : $"+{pts} · your storm hit {_playerName}!");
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
            if (flap) _botCooldown = _casual ? Random.Range(0.3f, 1f) : 0.3f;
            if (!_casual) return (SteerToRing(), flap, true);
            // A first-timer: looks up twice a second, misjudges by up to two and a half units, flaps late.
            if ((_aimT -= dt) <= 0) { _aimT = 0.5f; _aim = (_world.NearestRingAbove(_player.transform.position) ?? 0) + Random.Range(-2.5f, 2.5f); }
            return (Mathf.Clamp((_aim - _player.transform.position.x) * 0.6f, -1, 1), flap, true);
        }

        float SteerToRing()
        {
            var p = (Vector2)_player.transform.position;
            var tx = _world.NearestRingAbove(p) ?? 0;
            return Mathf.Clamp((tx - p.x) * 0.6f, -1, 1);
        }

        static bool FlapPressed =>
            Keyboard.current is { } kb && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
            || Gamepad.current is { } gp && (gp.buttonSouth.wasPressedThisFrame || gp.rightTrigger.wasPressedThisFrame) || PointerDown;

        // Mouse button or finger (Pointer.current is whichever was used last).
        static bool PointerDown => Pointer.current?.press.wasPressedThisFrame == true;

        // Is the pointer on this piece of UI (plus a margin)? at = position from its centre, in canvas pixels.
        static bool Over(RectTransform rt, float margin, out Vector2 at)
        {
            at = default;
            if (Pointer.current == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, Pointer.current.position.ReadValue(), null, out at)) return false;
            return Mathf.Abs(at.x) <= rt.rect.width / 2 + margin && Mathf.Abs(at.y) <= rt.rect.height / 2 + margin;
        }

        static bool FlapHeld =>
            Keyboard.current is { } kb && (kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed)
            || Gamepad.current is { } gp && (gp.buttonSouth.isPressed || gp.rightTrigger.isPressed)
            || Pointer.current?.press.isPressed == true;

        float Steer
        {
            get
            {
                float s = 0;
                if (Keyboard.current is { } kb) s += (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0);
                if (Gamepad.current is { } gp) s += gp.leftStick.x.ReadValue() + gp.dpad.x.ReadValue();
                // One-hand play: the wisp follows the mouse (or the finger while it touches). A key takes over again.
                if (PointerDown) _pointer = true;
                if (Mathf.Abs(s) > 0.1f) _pointer = false;
                if (_pointer && Pointer.current is { } ptr && (ptr is Mouse || ptr.press.isPressed))
                    s = (_cam.ScreenToWorldPoint(ptr.position.ReadValue()).x - _player.transform.position.x) * 0.6f;
                return Mathf.Clamp(s, -1, 1);
            }
        }

        static bool AnyPressed =>
            Keyboard.current?.anyKey.wasPressedThisFrame == true || PointerDown
            || Gamepad.current is { } gp && gp.allControls.Any(c => c is UnityEngine.InputSystem.Controls.ButtonControl b && b.wasPressedThisFrame);

        static bool Pressed(Key key, Func<Gamepad, UnityEngine.InputSystem.Controls.ButtonControl> pad) =>
            Keyboard.current?[key].wasPressedThisFrame == true || Gamepad.current is { } gp && pad(gp).wasPressedThisFrame;
    }
}
