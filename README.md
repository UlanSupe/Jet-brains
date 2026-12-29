# UPDRAFT — the queue is the weather

[![CI](https://github.com/UlanSupe/Jet-brains/actions/workflows/ci.yml/badge.svg)](https://github.com/UlanSupe/Jet-brains/actions/workflows/ci.yml)

| At a glance | |
|---|---|
| **Problem** | At a booth one fan plays and fifteen wait, get bored and leave; the events team can't count who engaged. |
| **Idea** | The queue is the weather: one fan flies, everyone in line plays the wind from their phone. No app, no login. |
| **For** | Fans in line and watching online, and the Cloud9 events team (live dashboard + one-day report). |
| **Try it** | [**/judge**](https://updraft-relay.onrender.com/judge): booth screen, a phone and the dashboard on one page. |
| **Built with** | Unity 6 game, ASP.NET Core (.NET 10) relay, plain HTML phone pages. Rider, Junie, JetBrains Air, Qodana, HTTP Client. |
| **Proof** | 42 relay tests, 14 game logic tests, two Playwright browser tests, a 500-flight endurance run, 100-phone load test with no lost taps, green CI. |

A 75-second arcade climb for the Cloud9 booth (Cloud9 × JetBrains *Sky's the Limit* 2026, Category 3).
One fan flies a little sky spirit up through nine cloud layers. **Everyone waiting in line scans a QR code and
becomes the wind** with a one-thumb game of their own: **Charge & Drop**. Hold the ring on your phone while it
closes in and let go in the green zone; then watch where the flyer is heading and, within 5 seconds, tap one of
three lanes above it. Tailwind
throws lift where the flyer is *going*; Storm drops thunderclouds where it will try to *escape*. Dead-centre timing
is a PERFECT: a bigger thermal, a wider cloud that hunts. Your timing is a skill on the phone, your aim is a read of
the player at the booth, and the two sides each have their own look, colours and haptics.

## 60-second judge test

**Fastest: [/judge](https://updraft-relay.onrender.com/judge).** One page, one room: the booth screen flying itself
with sky spirits on both sides, a phone in the line that you play with the mouse (pick a side and the spirits hand
it to you), and that room's dashboard, which fills in when the flight lands. Press **✦ Cloud9 wave** to see what booth
staff press when Cloud9 takes a round on stage, and open **Online view** to see what fans at home see (scan its QR with
your own phone to play the same flight from anywhere). To play every part yourself:

1. Open [the booth game](https://updraft-relay.onrender.com/play/) on a computer. The first visit can take up to a
   minute if the free host was asleep.
2. Scan the QR code on the game screen with a phone. No phone at hand? Open
   [updraft-relay.onrender.com/join](https://updraft-relay.onrender.com/join) in a second browser window: it joins the
   game screen opened last (the link printed under the QR always joins that exact screen). Enter a nickname, pick
   Tailwind or Storm.
3. In the game **one mouse is enough**: click to start, NEXT, NEXT, then click to flap, hold to glide; the wisp
   follows the cursor. On the keyboard: Space to start, flap and glide (hold), Enter to keep the callsign, A / D to steer. On the phone hold the ring, let go when it turns green, then tap a lane on the
   sky map within 5 s: a thermal or storm cloud lands in that lane on the big screen with your nickname on it. On a laptop:
   hold and release Space, then press ← ↑ →.
4. Open [the dashboard](https://updraft-relay.onrender.com/dashboard): your flight, the phone you joined with and
   the crowd's drops are counted, and **Download report** in Booth report saves the day as CSV and JSON.

Alone at the booth? The game never flies empty: any side nobody in the line is playing gets **sky spirits**, bot
phones named "Sky …" that charge and drop like people, and a person who joins takes their side over mid-flight.
[/play/?democrowd](https://updraft-relay.onrender.com/play/?democrowd) keeps them on both sides every flight.

Just want to watch? [/play/?autopilot](https://updraft-relay.onrender.com/play/?autopilot) flies the wisp by itself.

## Try it now

| Open | What to do |
|---|---|
| [Judge mode](https://updraft-relay.onrender.com/judge) | Booth screen, one phone and the room's dashboard on one page. Nothing to set up. |
| [Booth game](https://updraft-relay.onrender.com/play/) | Open on a laptop or TV in Chrome, Edge or Firefox. |
| [Phone page](https://updraft-relay.onrender.com/join) | Scan the QR the booth game shows, or open this link: it joins the game screen opened last. Each screen has its own four-letter room. No app, no login. |
| [Booth dashboard](https://updraft-relay.onrender.com/dashboard) | Live booth metrics; staff controls need the `ADMIN_PIN`. |
| [Online view](https://updraft-relay.onrender.com/overlay?bg=1) | The stream overlay as a live view of a booth: sky, feed and join QR. Room `BOOTH` unless `&room=`. |
| [Stage screen](https://updraft-relay.onrender.com/stage) | A second monitor for the line: join QR, the flight in the air climbing today's board live, top winds. |

The phone page follows the browser language (English, Spanish, Brazilian Portuguese, French or Russian); append
`&lang=es`, `&lang=pt`, `&lang=fr` or `&lang=ru` to its `/?room=...` URL to choose one.

Opening the bare link on a computer starts the game; phones land on the join page. The free host sleeps after 15 idle minutes: the first visit can take about a minute, and boards reset on restart.

![Attract screen](docs/media/attract.png)

## The booth problem it solves

At a booth one person plays and fifteen people wait, bored, and drift away. UPDRAFT turns the queue into
players with their own side bet, their own leaderboard, and their name written into the sky. The events
team gets a live dashboard of how many people actually engaged.

| | |
|---|---|
| ![Run](docs/media/run.png) | ![Results](docs/media/results.png) |
| **During the run:** time ring, altimeter with the crowd's *win line*, faint lane lines above the flyer, every drop signed with its thrower's name, each team's share of the drops, a feed of who threw what, a mini QR so late arrivals join mid-flight. | **Results:** score and daily rank, ghost comparison, crowd verdict + MVP, and a QR to the player's **flight card**. |

| The booth screen | The same second on a phone |
|---|---|
| ![Drops on the booth screen](docs/media/drop-screen.png) | ![Charge & Drop on the phone](docs/media/drop-phone.jpg) |
| Each drop lands about 1.75 s ahead of the flyer in the lane it was dropped into, with the thrower's name on it. | The phone: the three lanes with the flyer, its heading and where drops land, and the charge ring under the thumb. |

![A solo flight: sky spirits play both sides](docs/media/solo-spirits.png)
*The first fan of the day, nobody in line yet: sky spirits play both sides ("SKY SPIRITS PLAY THE WIND"), their drops
signed "Sky Nova", "Sky Kite". The crowd count stays 0: spirits never count as people.*

## What's in it

The core loop: one fan flies for 75 s; the line plays **Charge & Drop** in two teams; every drop carries its
thrower's name; the run ends with a flight card, daily boards for flyers *and* winds, and numbers on the dashboard.
Everything else exists to keep people in line, bring them back, or carry the booth to fans online.

<details>
<summary><b>Every feature, one line each</b> (click to open)</summary>

- **Flyer** — tap to flap (costs energy), hold to glide, steer. Nine layers from *Mistfield* to *Cloud Nine*,
  each with its own sky, weather and hazards (rain, gales, telegraphed lightning, hail, aurora, stars).
- **Charge & Drop** — no app, no login: scan, pick a side, and your phone becomes a one-thumb game. Hold the ring:
  it closes in over 1.1 s. Let go while it's in the green zone to charge; dead centre (±70 ms) is a PERFECT. Then
  the charge waits: the three lanes light up and you have 5 s to read the flyer and tap one (on the sky map, a third
  of the pad, or a flick). Letting go too early or too late, or waiting past 5 s, burns the charge and locks the pad
  for 1 s. Timing and aiming are two separate beats, so nobody has to do both in one swipe. The phone judges its own timing, so Wi-Fi lag never
  costs a PERFECT. Points come from what your drop did to the flyer (thermal 8, PERFECT 14; cloud 10, PERFECT 16),
  plus 10 for each phone on the winning side that played. Nothing a real thumb does is ever refused: a team with
  six drops in the sky retires its oldest instead, and a busy lane stacks upward instead of piling up. After the
  flight the phone shows the skill behind it: **timing** (average ms off dead centre), **read** (average seconds to
  pick a lane) and **hits** (drops that caught the flyer), plus the fan's best timing today. A bounce within 150 ms
  of arming is not a lane pick, a long press opens no browser menu, and a touch the system cancels is taken back.
- **Two sides, two worlds** — Tailwind's phone is dawn and turquoise, round, with a swirling vortex ring and soft
  haptics; Storm's is night and violet with electric-yellow sparks, sharp clipped corners, a jagged crackling ring,
  lightning flicker and a sharp double buzz.
- **Practice in line** — before take-off the same pad works as practice (nothing is sent), so people learn the
  timing while they wait.
- **Nobody in line? The sky plays** — the first fan of the day flies alone, so at take-off any side with no phones
  gets two sky spirits (bot phones named "Sky …"): a solo flyer meets both sides, and a lone Tailwind phone still has
  a Storm to beat. The moment a person joins that side, even mid-flight, the spirits hand it over. Spirits never count
  as people: not on the boards, in the crowd counts, in CROWD FAVOURITE, or as MVP over a person.
- **Phones keep their seat** — a phone that drops off the venue Wi-Fi comes back as the same player, with its
  team and points (a random key kept in the browser; the newest connection with that key wins).
- **Flight card** — every run gets a shareable 1080×1350 card (altitude curve vs. the win line, rank, crowd verdict),
  downloadable or shared from the phone. Tap **Clip** for a vertical flight video; it shares the MP4/WebM when file
  sharing is available, otherwise it downloads it (2 seconds with reduced motion). Served by the relay itself: no cloud
  bucket needed. The card link carries the flight inside it, so the card still opens after the fan leaves the booth
  Wi-Fi, and *Share* hands out a public link.
- **Clean names on the big screen** — nicknames and callsigns pass a word filter in the relay (leetspeak folded,
  English and Russian); a blocked nickname becomes `Wind 7`, a blocked callsign `???`. Real names like *Cassie* pass.
- **Stage screen** (`/stage?room=BOOTH`) — for a second monitor facing the line: a big join QR, today's top flyers and
  top winds, phones in the sky right now and the last flight. The flight in the air is a row of its own that climbs the
  board live, and a new number one gets a banner across the screen. Nothing to click.
- **Next to beat** — the flyer always sees one name and score to overtake on today's board, and hears it when they do.
- **Dare a friend** — the flight card has a *Beat KAI's flight* button and a link to send. It opens the game in a browser,
  on a phone or a computer, with the same sky and that climb as the ghost, then says who won and offers a rematch. The
  link carries everything (callsign, score, sky, altitudes); duels never touch the booth's daily board.
- **One hand is enough** — mouse, touchscreen, keyboard or gamepad; the callsign and colour screens work by click too.
- **Walk-away reset** — nobody at the controls for 8 s mid-flight: the game asks; after 15 s it drops the flight, saves
  nothing and is ready for the next fan. **Esc** does it at once, **R** on the results screen flies again. A booth PC left
  on overnight starts the new day's sky and boards by itself.
- **The sky beyond the booth** — with `ONLINE` (see *Run it*) the booth plays on the public relay, so anyone watching
  a Cloud9 stream, or at home, scans the same QR and plays the same flight as the line, from their phone's live map
  of the sky. The relay tells the two apart (a phone on the booth screen's network is *at the booth*, any other is
  *online*), and the dashboard and the day's report count both: reach beyond the 15 people in line, in numbers.
- **Stream overlay** (`/overlay?room=…`) — an OBS browser source (1920×1080, transparent): the join QR, the live sky
  around the flyer, each side's pull over the last 20 s, a feed of who threw what (at the booth or online) and how
  many play online. Add `&bg=1` and it's a live view of the booth for anyone, in any browser.
- **✦ Cloud9 wave** — a staff button on the dashboard for when Cloud9 takes a round on stage: a column of golden lift
  for the flyer, a gold flash and buzz on every phone, and the banner on every overlay, at the same moment. Judge mode
  has it without the PIN (only in its own demo rooms, once per 30 s).
- **Daily boards** — Top Flyers *and* Top Winds (the crowd scores too), rotating on the attract screen.
- **Ghosts** — race today's best run; staff press **F1** to record a Cloud9 pro's run as the PRO ghost.
- **FINAL 10** — in the last 10 seconds every phone's PERFECT zone doubles: the same game, louder.
- **Combo & close calls** — chaining rings within 4 s builds a x5 combo (the trail heats from cyan to gold to pink);
  skimming past a storm cloud or a lightning bolt scores a CLOSE CALL. Style points add to altitude.
- **Badges** — Cloud Nine, Ghostbuster, Untouchable, Combo King, Thermal Surfer, Daredevil, Storm Survivor,
  Crowd Favourite: shown on the results screen and printed on the flight card.
- **CALL IT** — during the countdown every phone predicts how high the flyer will get (Layer 1–3 / 4–5 / 6–7 / 8–9);
  the right call is worth +20 and a *PROPHET* shout-out on the results screen and the phone.
- **Today's Sky** — each event day rolls its own modifier: *Golden Hour* (golden thermals, double style),
  *Storm Season* (angrier skies, altitude x1.25) or *Feather Day* (lighter air). A three-day booth plays three different games.
- **Pick your wisp** — four colours (Sky, Sunburst, Blossom, Mint) after the callsign, plus **Assist**: one-button play
  where the game steers toward thermals and the player just flaps. Kids and first-timers get a real flight.
- **Booth controls** — the dashboard has a PIN-protected staff panel (PIN printed by the relay on start, or `ADMIN_PIN`):
  switch today's sky live, make the next run the PRO ghost, put an announcement on the big screen, reset the day.
- **Today's Golden Feather** — one feather hidden against a wall somewhere in layers 3–7, in the same spot all day.
  +100 style and a *Feather Finder* badge; by the afternoon the whole queue is shouting where it is.
- **Secret callsigns** — enter `BIG`, `TNY` or `RGB` as your callsign for big-head, tiny or rainbow mode
  (cosmetic only, same hitbox and score). Pure booth rumour material; the demo bot uses them too.
- **Slow-mo beats** — hit-stop on impacts, a slow-motion beat on close calls, the x5 combo, the feather and the summit.
- **Sky announcer** — a commentary ticker calls the big moments ("Inches from the thunder!", "Kite drops a PERFECT storm!").
- **Sky Director** — a flyer far behind pace gets an extra thermal, so a rough start still has a story.
- **Booth dashboard** (`/dashboard`) — live flights, phones joined, peak crowd, crowd per flight, flights per hour,
  top flyers/winds, recent flights with card links. Its one-day Booth report includes crowd interactions, summit rate,
  busiest hour and top-five lists; download one CSV row per flight plus a summary JSON, or print a one-page summary.
  `/api/report?day=YYYY-MM-DD&room=ABCD&tz=America/Los_Angeles` serves the same report; the dashboard sends the
  booth browser's own timezone, so a booth whose date differs from the host's (UTC) still counts its phones. Phone and interaction counters are in memory and reset
  when the relay restarts; reports disclose when those daily counters are unavailable. The dashboard auto-refreshes live metrics every 5 s.
  `GET /health` returns a plain `ok` for uptime monitors (`render.yaml` keeps `/dashboard` as the deploy check).
- **Feel** — a looping soundtrack that swells as the flyer climbs, 26 sound cues with variants for the frequent ones
  (each a drop-in file, see [docs/SOUND_PROMPTS.md](docs/SOUND_PROMPTS.md)), screen shake, sparks,
  speed lines, a capped lightning flash (no full-white strobes), haptics and reduced-motion support on phones.
- **A wisp with moods** — its face is its own layer: a grin on every boost, `><` when it's hit, a blink now and then,
  and a nervous sideways glance when a Storm drop waits just ahead in its path.
- **Original everything** — all art is drawn by code in [`tools/make_art.py`](tools/make_art.py) (Pillow, 4×
  supersampled); no Riot or Cloud9 assets.

</details>

| Pick your wisp (+ Assist) | CALL IT during the countdown |
|---|---|
| ![Wisp picker](docs/media/wisp-picker.png) | ![Call it](docs/media/call-it.png) |

| FINAL 10 on the booth screen | Storm's phone |
|---|---|
| ![Final 10](docs/media/final-10.png) | ![Storm phone](docs/media/phone-storm.jpg) |

| Phone during a flight | Flight card |
|---|---|
| ![Phone](docs/media/phone-play.jpg) | ![Card](docs/media/flight-card.jpg) |

![Booth dashboard](docs/media/dashboard.jpg)

## Compared with last year's event-game winner

*Junie's Arcade* (2025/26 winner) proved what judges liked: a tournament feel, a fair leaderboard, an achievement
card with a QR, and a booth-first UX. Its own "what's next" list asked for **spectator mode, team tournaments and
daily resets**. UPDRAFT starts there:

| Junie's Arcade | UPDRAFT |
|---|---|
| 3 separate mini-games, one player at a time | one tight game where **the whole queue plays at once** |
| spectators watch | spectators *are* the weather, in two teams, with their own board |
| achievement card via S3 | flight card with the run's altitude curve, served by the relay |
| global leaderboard | daily Flyers + Winds boards, best/PRO ghosts |
| (planned) spectator & team modes | shipped: crowd teams with their own mini-game, live booth dashboard |

## Play it in a browser (local)

Build the WebGL player with **Updraft → Build WebGL** (writes into `relay/wwwroot/play`), then run the relay with
`cd relay && dotnet run`. The local relay serves the phone page and the booth build from one origin:

| Open | What it is |
|---|---|
| `http://localhost:5080/play/` | the booth screen, playable in Chrome/Edge/Firefox (keyboard or gamepad) |
| scan the QR it shows | the phone page: join Tailwind or Storm and play along |
| `http://localhost:5080/dashboard` | the events team's live booth metrics |

URL options: `/play/?room=ABCD`, `/play/?autopilot` (bot flies the demo loop), `/play/?democrowd` (sky spirits on
both sides every flight). The browser build uses the browser's
own WebSocket (`Plugins/WebGL/UpdraftSocket.jslib`) and the relay serves the pre-gzipped files with the right headers.

## Publish or update the hosted WebGL build

The Docker image downloads the WebGL files from a public, versioned GitHub Release ZIP; generated build output stays
out of `main`.

1. Build WebGL from **Updraft → Build WebGL**. Zip the *contents* of `relay/wwwroot/play` so `index.html` is at the
   archive root (alongside Unity's `Build/` and `TemplateData/` files).
2. Attach the ZIP as `updraft-webgl.zip` to a public GitHub Release with a version tag.
3. Set `relay/webgl-release-url.txt` to that asset's exact URL, for example
   `https://github.com/OWNER/REPOSITORY/releases/download/v1.0.0/updraft-webgl.zip`, then push the pointer update.
   Render will rebuild the Docker image and download that asset into `/play/`.

Create the service from the root `render.yaml`. On the initial Blueprint setup, provide `PUBLIC_URL` using the
service's assigned `https://…onrender.com` origin and set the secret `ADMIN_PIN` to a private, non-default staff
value in the Render dashboard; configured PINs are not printed to relay logs and must never be committed. The
blueprint sets `PORT=10000` and `TZ=Etc/UTC`. Change `TZ` there to an
IANA timezone such as `America/Los_Angeles` if the event's daily board should follow local time (the dashboard
already asks for the booth browser's own date, so `TZ` is only the fallback). Do not attach a persistent disk on the
free demo tier: Render's free service sleeps after 15 idle minutes (the first request then takes about a minute) and
`data/runs.jsonl` is lost on sleep, restart or redeploy.

## Run it (booth PC)

The Render link is the **online demo**, for trying UPDRAFT from anywhere. A real booth runs everything on the booth
PC: relay, game and dashboard on one machine, phones on the booth's own Wi-Fi router or a phone hotspot. No cloud, no
internet, no sleeping server, 1–4 ms from phone to screen.

**Running the booth?** The one-page staff guide is [docs/BOOTH.md](docs/BOOTH.md).

**One click:** `start-booth.bat` (Windows) or `./start-booth.sh` (macOS/Linux; it opens the browser build). It starts
the relay in its own window (that window shows the staff PIN; close it to stop the booth), waits until the relay
answers, opens the booth screen in room `BOOTH`, the dashboard for that room and, with a second monitor, the stage
screen full screen on it. Needs the .NET 10 SDK. With no game
build in the folder it downloads the release once; after that it needs no internet. Arguments go to the game
(`start-booth.bat -democrowd`); `set ROOM=HALL2` before it starts a second screen on the same relay. Because the room
is fixed, a printed QR or join link stays valid all day, across restarts.

**Online sky:** `set ONLINE=1` before `start-booth.bat` plays the booth on the public relay instead (wakes it first),
in a room of its own (`C9` + digits, so no other screen can take it over), and opens the stream overlay. Fans on the
stream or at home join with that room's link; the line at the booth scans the QR as usual. It needs internet and runs
at the public host's latency instead of 1–4 ms; without `ONLINE` the booth stays fully local.

By hand:
```
cd relay && dotnet run                     # relay + phone page on http://0.0.0.0:5080
Updraft/Builds/Windows/UPDRAFT.exe         # or press Play in Unity on Scenes/Main
```

Phones on the same Wi-Fi scan the QR on the attract screen (allow port 5080 through the Windows firewall once, on
private networks). If the relay can't be reached the game still plays, with sky spirits as the crowd, and a callsign
screen left alone for 30 seconds returns to attract for the next fan.

**Nobody can take the booth screen over.** Room codes are public (they are in the QR), so each PC or browser keeps a
random key of its own and the relay holds the room for that key while its screen is live: another screen gets HTTP 409.
The same PC gets its room straight back after a restart, and a screen that closes or goes silent for 10 s frees it for a
spare PC. Nothing to set up; builds before v1.0.9 send no key and are not protected.

**A restart mid-shift.** The game and every phone reconnect on their own (within a few seconds) and a
phone rejoins with its name and side; nobody has to rescan. Tested by killing the relay 15 s into a flight with a
phone playing: both came back, the phone's next drops landed and scored, and the next flight was stored as usual. The
one thing lost is the score of the flight that was in the air: the relay only accepts a score with the one-time token
it issued at that flight's take-off, and a restarted relay has never seen it.

| What | Where it lives | Relay restart | *Reset the day* (dashboard) |
|---|---|---|---|
| Every scored flight (score, path, crowd, winds, card) | `relay/data/runs.jsonl` on the booth PC | kept | kept |
| Report flights, top flyers, flight cards, `/api/runs` | read from `runs.jsonl` | kept | kept |
| Phones joined, peak crowd, drops, CALL IT counters | relay memory | reset (the report says so) | kept |
| Today's board, best ghost, PRO ghost | game's `updraft-board.json` (`%USERPROFILE%\AppData\LocalLow\Updraft\UPDRAFT`) | kept | cleared |
| Today's top winds on the attract screen | game memory | kept | cleared |
| A phone's name and side | phone's `localStorage` | kept (the phone rejoins by itself) | kept |

Launch args: `-relay http://host:5080` · `-room ABCD` · `-autopilot` (bot plays: soak test / demo loop) ·
`-democrowd` (sky spirits play both sides every flight) · `-shots <dir>` (saves stills) · `-record <dir> -recordSeconds N` (one JPG per frame at 30 fps, plus each frame's
flight time in `clock.txt`) · `-soak N` (N bot flights as fast as the PC can, one CSV line each; see *A whole booth day*). No crowd at hand? `node tools/crowd-sim.mjs BOOTH 6` fakes six phones.

| Who | Controls |
|---|---|
| Flyer | **Tap** mouse / Space / W / ↑ / pad A = flap · **Hold** = glide · cursor / A/D / ←→ / stick = steer |
| Crowd | Pick a side · **hold** the ring · let go when it's green · **tap** a lane within 5 s (laptop: hold and release Space, press ← ↑ →) · call the altitude in **CALL IT** |
| Staff | **Esc** = stop this flight · **R** on results = fly again · **F1** = next run records the PRO ghost · `/dashboard` on any laptop |

## How it fits together

```mermaid
flowchart LR
  P["Phones<br/>relay/wwwroot/index.html"] -- "join · drops · calls" --> R["Relay<br/>ASP.NET Core · relay/Program.cs"]
  R -- "stamped crowd events" --> G["Booth game<br/>Unity 6 · URP 2D"]
  G -- "state · sky ahead · results" --> R
  R -- "live state · sky map" --> P
  R -- "one-time flight token" --> G
  G -- "POST /api/run + token" --> R
  R --> C["/card/:id<br/>flight card"]
  R --> D["/dashboard<br/>booth metrics"]
```

The game is the authority (physics, drops, scoring); the relay stamps phone messages with id/name/team,
checks each drop names a real lane and comes no faster than a real charge can, watches every flight live (see *Scores are witnessed* below), stores runs (`relay/data/runs.jsonl`) and serves the web pages and QR codes.

- `Updraft/Assets/Updraft/Scripts` — `Game` (state machine + booth flow), `World` (seeded sky, hazards, sky rig),
  `Player` (incl. the face moods), `Crowd` (pure C#: drops, lanes, crowd scoring), `Leaderboard` (daily board + ghosts, atomic save),
  `Relay`, `Ui` (all screens), `Fx`, `Sfx` (SFX + procedural music), `Art` (sprite + font loading).
- All gameplay numbers live in `Tuning.cs`.
- Tests: Unity Test Runner → EditMode (`Assets/Updraft/Tests`), or
  `Unity.exe -batchmode -projectPath Updraft -runTests -testPlatform EditMode`.
- Menu **Updraft → Rebuild Main Scene / Build Windows Player** (also runnable with `-executeMethod`).
- Art: `python tools/make_art.py` regenerates every sprite into `Assets/Updraft/Resources/Art`; a hand-painted PNG with
  the same name replaces it. Shot list and prompts: [docs/ART_PROMPTS.md](docs/ART_PROMPTS.md).
- Sound effects were generated from those prompts with ElevenLabs Sound Effects v3 and mastered by a small script (trim to the transient, fade, per-cue level, numbered variants for the
  frequent ones). The music is an ElevenLabs Music track cut into a beat-aligned 120 s loop (`music.wav`).
- Audio: drop `<key>.wav/.ogg` into `Assets/Updraft/Resources/Audio` (variants `flap_1`, `flap_2`…). Keys, specs and
  generation prompts for every sound and the music stems: [docs/SOUND_PROMPTS.md](docs/SOUND_PROMPTS.md).

## JetBrains tools

- **Rider** — the main IDE: reading and reviewing every change, fixing errors, writing code by hand, and running
  the builds and tests from its terminal.
- **Junie** — the agent inside Rider, a second pair of hands on scoped tasks: the relay integration tests
  (`relay.Tests/`), the CI workflow and Qodana setup, the Docker/Render deploy (commit `23ab2f8`), and the one-day
  booth report with its board timezone (in `relay/Program.cs` and the dashboard). Its rules live in [.junie/guidelines.md](.junie/guidelines.md), its deploy plan in
  [.junie/plans/](.junie/plans/), and the task cards it worked from in [docs/JUNIE_TASKS.md](docs/JUNIE_TASKS.md).
- **CI and Qodana** — GitHub Actions builds and tests the relay, runs `relay/booth.http`, plays the phone page on a Chromium touchscreen (`e2e/phone-touch.mjs`: release, the 5 s pick window, long press, bounce, scroll and the end-screen stats, against a fake booth screen), checks the live stage board and the duel link (`e2e/stage-duel.mjs`), and scans the relay with Qodana Community for .NET. Unity EditMode tests are not run in CI because they require a Unity licence. Scanning does not require a Qodana token; to publish results to Qodana Cloud, add a repository Actions secret named `QODANA_TOKEN`. The workflow reads it from that secret, and the report is also uploaded as a workflow artifact.
- **JetBrains Air** — built the two cards in [docs/AIR_TASKS.md](docs/AIR_TASKS.md): the *Clip* button on the flight
  card (a 6-second 1080×1920 video recorded in the browser) and the phone page in five languages, with a test.
  Review found one bug (`&lang=en` was ignored on a non-English phone) and fixed it.
- The `.idea` and `.junie` folders are committed. Rider's Run menu has *Relay*, *Relay tests* and *Phone page test*.
- Outside JetBrains: most of the code was written with Claude Code (as the commit messages say); Rider is where it
  was reviewed, fixed and run.

## A whole booth day, and a fair bet

These are bots, not people. They answer two questions a crowd should not have to answer for us.

**Does it last?** `UPDRAFT.exe -batchmode -nographics -soak 500 -soakOut soak.csv` flew 500 flights in a row in one process
(callsign, flight, results, 10.4 hours of flying) in 23 minutes: **no errors**, and the game's managed memory went
from 10 to 15 MB. One CSV line per flight, so anyone can repeat it.

**Is the crowd bet fair?** With one win line for every sky it was not: beginner bots (`-skill casual`: they look twice a
second, misjudge and flap late) handed most flights to Tailwind on two skies of three. Each sky now has its own line, near the
median climb of a beginner bot there:

| Daily sky | Beginner flights | Win line before → now | Tailwind wins before → now |
|---|---|---|---|
| Golden Hour | 117 | 2,700 → 3,000 m | 78% → 56% |
| Storm Season | 53 | 2,700 → 2,600 m | 36% → 43% |
| Feather Day | 52 | 2,700 → 3,100 m | 83% → 52% |

*Before* and *now* judge the same flights by the two lines. A better flyer still tips it: the steady bot of the 500-flight run
won 83% for Tailwind on Golden Hour, which is what Storm's clouds are for.

## Load test: can a whole queue play at once?

[`tools/load-test.mjs`](tools/load-test.mjs) connects simulated phones and a stand-in game to a relay, in a room of
their own. The table below is the run of 2026-12-06 against the hosted relay (Render free tier, Oregon) from one PC,
from the version where phones tapped GUST 5 times a second for 30 s, one extra phone hammered 22 taps a second,
and the game pinged every phone 4 times a second; the latencies include the trip there and back.

| Phones | Connected | Gusts sent → reached the game | Tap → game p50 / p95 | Game → phones p50 / p95 | Spammer let through |
|---|---|---|---|---|---|
| 1 | 1/1 | 73 → 73 | 253 / 257 ms | 269 / 276 ms | 8.0/s |
| 50 | 50/50 | 7,350 → 7,350 | 265 / 336 ms | 259 / 319 ms | 7.8/s |
| 100 | 100/100 | 14,702 → 14,702 | 263 / 329 ms | 249 / 283 ms | 7.9/s |

A hundred phones cost about 10 ms over one: nothing is lost, and the delay is the distance to the host, not the
load. Charge & Drop sends far less than tapping did: the same test with drops (every phone drops every 0.4 s, faster
than any real charge, and a script tries 21 a second) on a local relay on 2026-12-11 gave 100/100 phones, 3,600
drops sent and 3,600 received, 1 ms (p50) / 4 ms (p95) drop to game, and the script held to 2.6 drops a second.

The relay also guards against what a crowd or a script can do beyond tapping: each phone may send 20 messages a
second of any kind (extra ones are dropped, nobody is kicked), a phone on bad Wi-Fi can't stall the others (at most
32 messages wait for it, and a send stuck for 5 s drops that phone), and a room takes 300 phones, a relay 100 rooms.
Past a cap the phone says the booth is full and retries every 10 s; a booth screen can always open its room. There
is deliberately no per-IP limit: at a booth every phone shares the venue Wi-Fi's one address. With these limits the
100-phone test on a local relay still loses nothing (p50 1 ms tap to game).

Scores are witnessed, not just checked. The relay watches every flight live: the booth screen streams its altitude
4 times a second, and a flight that climbs faster than the wisp can fly is marked bad. At take-off the relay hands
that booth screen (and only it) a one-time flight token. A score is stored only if it carries the token of a flight
the relay just saw land, claims no more height than the relay saw, and passes the plausibility rules (≤ 5,400 m, a
layer that matches the altitude, a score within altitude × 1.25 + style + summit bonus). Each flight posts once.
So a forged score needs a real-time 75-second fake flight inside the physics, one per room per flight, and nobody
can post onto someone else's flight. What it can't stop: a modified build flying a believable fake in real time.
A browser build can't keep a secret, so that last step would need the physics re-run on the server.

```
node tools/load-test.mjs wss://updraft-relay.onrender.com 100 30
```

## Credits and licences

- Code: MIT ([LICENSE](LICENSE)). The relay uses [QRCoder](https://github.com/codebude/QRCoder) (MIT).
- Art: every sprite is drawn by [tools/make_art.py](tools/make_art.py) for this project.
- Audio: sound effects, the music (Eleven Music) and the video's voice-over were generated with
  [elevenlabs.io](https://elevenlabs.io).
- Fonts: Sora and Inter in the game (SIL OFL, files and licences in `Updraft/Assets/Updraft/Resources/Fonts`) and in
  the video; Liberation Sans as the fallback (SIL OFL, `Updraft/Assets/TextMesh Pro/Fonts`).
- Video: made in code with [Remotion](https://www.remotion.dev) ([video/](video/)).

## Not done yet

A playtest with a real crowd. Charge & Drop's timing (1.1 s ring, ±200 ms green zone, ±70 ms PERFECT) and its
points are tuned against bots and simulated phones, not yet with a queue of strangers. The win lines are set from bot
flights (see *A whole booth day*); real thumbs may tip them either way. Two-monitor start was checked on a one-monitor PC
only, and the game on a phone only in a browser's phone mode, not on a real one. The load test above shows the relay keeps up with a crowd; it can't
show whether strangers find the game fun.
