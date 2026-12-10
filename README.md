# UPDRAFT — the queue is the weather

[![CI](https://github.com/UlanSupe/Jet-brains/actions/workflows/ci.yml/badge.svg)](https://github.com/UlanSupe/Jet-brains/actions/workflows/ci.yml)

A 75-second arcade climb for the Cloud9 booth (Cloud9 × JetBrains *Sky's the Limit* 2026, Category 3).
One fan flies a little sky spirit up through nine cloud layers. **Everyone waiting in line scans a QR code and
becomes the wind**, and **the line knows what the flyer doesn't**. Every phone shows a live map of the sky ahead and
a hand of cards. Tailwind plants thermals and *secret* updrafts; Storm hides squalls and *mirages*, fake thermals
that even carry a Tailwind name. Secrets never show on the big screen, so half the line shouts the truth, half
shouts lies, and the flyer has to decide whom to trust. A Tailwind **Flare** exposes Storm's tricks for everyone.
Every 15 seconds the whole crowd also votes on a sky event.

## 60-second judge test

1. Open [the booth game](https://updraft-relay.onrender.com/play/) on a computer. The first visit can take up to a
   minute if the free host was asleep.
2. Scan the QR code on the game screen with a phone. No phone at hand? Open
   [updraft-relay.onrender.com/join](https://updraft-relay.onrender.com/join) in a second browser window: it joins the
   game screen opened last (the link printed under the QR always joins that exact screen). Enter a nickname, pick
   Tailwind or Storm.
3. In the game press Space to start, Enter to keep the callsign, Space to take off. Tap Space to flap, hold it to
   glide, A / D to steer. On the phone tap a card, then tap the sky map: a thermal or storm cloud appears with your
   nickname on it, and a secret card shows only on the phones.
4. Open [the dashboard](https://updraft-relay.onrender.com/dashboard): your flight, the phone you joined with and
   the crowd's card plays and taps are counted, and **Download report** in Booth report saves the day as CSV and JSON.

Just want to watch? [/play/?autopilot](https://updraft-relay.onrender.com/play/?autopilot) flies the wisp by itself.

## Try it now

| Open | What to do |
|---|---|
| [Booth game](https://updraft-relay.onrender.com/play/) | Open on a laptop or TV in Chrome, Edge or Firefox. |
| [Phone page](https://updraft-relay.onrender.com/join) | Scan the QR the booth game shows, or open this link: it joins the game screen opened last. Each screen has its own four-letter room. No app, no login. |
| [Booth dashboard](https://updraft-relay.onrender.com/dashboard) | Live booth metrics; staff controls need the `ADMIN_PIN`. |

Opening the bare link on a computer starts the game; phones land on the join page. The free host sleeps after 15 idle minutes: the first visit can take about a minute, and boards reset on restart.

![Attract screen](docs/media/attract.png)

## The booth problem it solves

At a booth one person plays and fifteen people wait, bored, and drift away. UPDRAFT turns the queue into
players with their own side bet, their own leaderboard, and their name written into the sky. The events
team gets a live dashboard of how many people actually engaged.

| | |
|---|---|
| ![Run](docs/media/run.png) | ![Results](docs/media/results.png) |
| **During the run:** time ring, altimeter with the crowd's *win line*, each team's live cards against its limit, *THE LINE KNOWS 2 SECRETS*, card banners with the player's name (*Rook's HIDDEN SQUALL*, *MIRAGE! Rook FOOLED YOU*), Crowd Call votes, a mini QR so late arrivals join mid-flight. | **Results:** score and daily rank, ghost comparison, crowd verdict + MVP, and a QR to the player's **flight card**. |

| The booth screen: *Gale's HIDDEN SQUALL* | The same second on a Storm phone |
|---|---|
| ![Secret on the booth screen](docs/media/secret-screen.png) | ![Secrets on the phone](docs/media/secret-phone.jpg) |
| The flyer only learns about a secret card when it hits. The banner names the player who set it. | The phone shows the sky ahead with every secret marked (squalls, mirages, secret updrafts, and which ones a Flare exposed), the hand of cards, energy and each team's live cards. |

## What's in it

- **Flyer** — tap to flap (costs energy), hold to glide, steer. Nine layers from *Mistfield* to *Cloud Nine*,
  each with its own sky, weather and hazards (rain, gales, telegraphed lightning, hail, aurora, stars).
- **The line knows** — no app, no login: scan, pick a side, and your phone becomes a live map of the sky ahead
  with a hand of three cards paid for with energy that refills over time. Tailwind: **Thermal** (lift everyone
  sees), **Secret Updraft** (hidden, big lift), **Flare** (exposes Storm's secrets on the big screen). Storm:
  **Thundercloud** (visible, hunts the flyer), **Hidden Squall** (invisible knock-down), **Mirage** (a fake thermal
  wearing a Tailwind player's name). You choose the card, the spot and the moment; points come from what your
  card did to the flyer, not from tapping. Each team holds a limited number of live cards and cards keep their
  distance, so a big team can't carpet the sky. The game checks every play; the phones only ask.
- **Phones keep their seat** — a phone that drops off the venue Wi-Fi comes back as the same player, with its
  cards, energy and points (a random key kept in the browser; the newest connection with that key wins).
- **Crowd Calls** — every 15 s: Thermal Column / Lightning Barrage, Golden Rings / Headwind, Calm Skies / Fog Bank.
- **Flight card** — every run gets a shareable 1080×1350 card (altitude curve vs. the win line, rank, crowd verdict),
  downloadable or shared from the phone. Served by the relay itself: no cloud bucket needed.
- **Daily boards** — Top Flyers *and* Top Winds (the crowd scores too), rotating on the attract screen.
- **Ghosts** — race today's best run; staff press **F1** to record a Cloud9 pro's run as the PRO ghost.
- **FINAL GUST** — the last 10 seconds hand the flyer to the crowd: every phone becomes one big button and
  Tailwind vs Storm play tug-of-war with the flyer's altitude (per-capita, so the smaller team can still win).
- **Specials** — a phone whose cards earn 25 points unlocks one hero moment per flight: Tailwind calls a golden
  **Jet Stream**, Storm unleashes a **Twister** that sweeps the sky. The caller's name goes up in lights.
- **Reactions** — 🔥 😱 ❤️ ⭐ from phones float up the booth screen with names; 8 in 3 seconds and
  *THE CROWD GOES WILD* (confetti, banner, sound).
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
- **Sky announcer** — a commentary ticker calls the big moments ("Inches from the thunder!", "Kite unleashed a TWISTER!").
- **Sky Director** — a flyer far behind pace gets an extra thermal, so a rough start still has a story.
- **Booth dashboard** (`/dashboard`) — live flights, phones joined, peak crowd, crowd per flight, flights per hour,
  top flyers/winds, recent flights with card links. Its one-day Booth report includes crowd interactions, summit rate,
  busiest hour and top-five lists; download one CSV row per flight plus a summary JSON, or print a one-page summary.
  `/api/report?day=YYYY-MM-DD&room=ABCD&tz=America/Los_Angeles` serves the same report; the dashboard sends the
  booth browser's own timezone, so a booth whose date differs from the host's (UTC) still counts its phones. Phone and interaction counters are in memory and reset
  when the relay restarts; reports disclose when those daily counters are unavailable. The dashboard auto-refreshes live metrics every 5 s.
- **Feel** — a looping soundtrack that swells as the flyer climbs, 26 sound cues with variants for the frequent ones
  (each a drop-in file, see [docs/SOUND_PROMPTS.md](docs/SOUND_PROMPTS.md)), screen shake, sparks,
  speed lines, a capped lightning flash (no full-white strobes), haptics and reduced-motion support on phones.
- **A wisp with moods** — its face is its own layer: a grin on every boost, `><` when it's hit, a blink now and then,
  and a nervous sideways glance when a secret card is close. The glance shows for a squall and an updraft alike, so
  it's a hint, not a giveaway.
- **Original everything** — all art is drawn by code in [`tools/make_art.py`](tools/make_art.py) (Pillow, 4×
  supersampled); no Riot or Cloud9 assets.

| Pick your wisp (+ Assist) | CALL IT during the countdown |
|---|---|
| ![Wisp picker](docs/media/wisp-picker.png) | ![Call it](docs/media/call-it.png) |

| Final Gust on the booth screen | …and on every phone |
|---|---|
| ![Final Gust](docs/media/final-gust.png) | ![Phone final](docs/media/phone-final.jpg) |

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
| (planned) spectator & team modes | shipped: crowd teams, Crowd Calls, live booth dashboard |

## Play it in a browser (local)

Build the WebGL player with **Updraft → Build WebGL** (writes into `relay/wwwroot/play`), then run the relay with
`cd relay && dotnet run`. The local relay serves the phone page and the booth build from one origin:

| Open | What it is |
|---|---|
| `http://localhost:5080/play/` | the booth screen, playable in Chrome/Edge/Firefox (keyboard or gamepad) |
| scan the QR it shows | the phone page: join Tailwind or Storm and play along |
| `http://localhost:5080/dashboard` | the events team's live booth metrics |

URL options: `/play/?room=ABCD`, `/play/?autopilot` (bot flies the demo loop). The browser build uses the browser's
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

```
cd relay && dotnet run                     # relay + phone page on http://0.0.0.0:5080
Updraft/Builds/Windows/UPDRAFT.exe         # or press Play in Unity on Scenes/Main
```

Phones on the same Wi-Fi scan the QR on the attract screen (allow port 5080 through the Windows firewall once).
No venue Wi-Fi? Any Wi-Fi router or phone hotspot will do: the PC and the phones only need to share one network,
nothing goes to the internet. If the relay can't be reached the game still plays solo, and a callsign screen left
alone for 30 seconds returns to attract for the next fan.
Launch args: `-relay http://host:5080` · `-room ABCD` · `-autopilot` (bot plays: soak test / demo loop) ·
`-shots <dir>` (saves stills) · `-record <dir> -recordSeconds N` (one JPG per frame at 30 fps, plus each frame's
flight time in `clock.txt`). No crowd at hand? `node tools/crowd-sim.mjs BOOTH 6` fakes six phones.

| Who | Controls |
|---|---|
| Flyer | **Tap** Space / W / ↑ / pad A = flap · **Hold** = glide · A/D / ←→ / stick = steer |
| Crowd | Pick a side · tap a card, then the sky map · shout at the flyer · vote in **Crowd Calls** · tap **FINAL GUST** |
| Staff | **F1** = next run records the PRO ghost · `/dashboard` on any laptop |

## How it fits together

```mermaid
flowchart LR
  P["Phones<br/>relay/wwwroot/index.html"] -- "join · cards · vote" --> R["Relay<br/>ASP.NET Core · relay/Program.cs"]
  R -- "stamped crowd events" --> G["Booth game<br/>Unity 6 · URP 2D"]
  G -- "state · crowd calls · results" --> R
  R -- "live state · sky map" --> P
  R -- "one-time flight token" --> G
  G -- "POST /api/run + token" --> R
  R --> C["/card/:id<br/>flight card"]
  R --> D["/dashboard<br/>booth metrics"]
```

The game is the authority (physics, cards, energy, votes, scoring); the relay stamps phone messages with id/name/team,
rate-limits taps and card plays, watches every flight live (see *Scores are witnessed* below), stores runs (`relay/data/runs.jsonl`) and serves the web pages and QR codes.

- `Updraft/Assets/Updraft/Scripts` — `Game` (state machine + booth flow), `World` (seeded sky, hazards, sky rig),
  `Player` (incl. the face moods), `Crowd` (pure C#: cards, energy, team limits, votes, crowd scoring), `Leaderboard` (daily board + ghosts, atomic save),
  `Relay`, `Ui` (all screens), `Fx`, `Sfx` (SFX + procedural music), `Art` (sprite + font loading).
- All gameplay numbers live in `Tuning.cs`.
- Tests: Unity Test Runner → EditMode (`Assets/Updraft/Tests`), or
  `Unity.exe -batchmode -projectPath Updraft -runTests -testPlatform EditMode`.
- Menu **Updraft → Rebuild Main Scene / Build Windows Player** (also runnable with `-executeMethod`).
- Art: `python tools/make_art.py` regenerates every sprite into `Assets/Updraft/Resources/Art`; a hand-painted PNG with
  the same name replaces it. Shot list and prompts: [docs/ART_PROMPTS.md](docs/ART_PROMPTS.md).
- Sound effects were generated from those prompts with ElevenLabs Sound Effects (a few cues still from Mirelo via
  Higgsfield) and mastered by a small script (trim to the transient, fade, per-cue level, numbered variants for the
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
- **CI and Qodana** — GitHub Actions builds and tests the relay, runs `relay/booth.http`, and scans the relay with Qodana Community for .NET. Unity EditMode tests are not run in CI because they require a Unity licence. Scanning does not require a Qodana token; to publish results to Qodana Cloud, add a repository Actions secret named `QODANA_TOKEN`. The workflow reads it from that secret, and the report is also uploaded as a workflow artifact.
- The `.idea` and `.junie` folders are committed as they were used.
- Outside JetBrains: most of the code was written with Claude Code (as the commit messages say); Rider is where it
  was reviewed, fixed and run.

## Load test: can a whole queue play at once?

[`tools/load-test.mjs`](tools/load-test.mjs) connects simulated phones and a stand-in game to a relay, in a room of
their own. Every phone taps GUST 5 times a second for 30 s, one extra phone hammers 22 taps a second, and the game
pings every phone 4 times a second. Run on 2026-12-06 against the hosted relay (Render free tier, Oregon) from one
PC; the latencies include the trip there and back.

| Phones | Connected | Gusts sent → reached the game | Tap → game p50 / p95 | Game → phones p50 / p95 | Spammer let through |
|---|---|---|---|---|---|
| 1 | 1/1 | 73 → 73 | 253 / 257 ms | 269 / 276 ms | 8.0/s |
| 50 | 50/50 | 7,350 → 7,350 | 265 / 336 ms | 259 / 319 ms | 7.8/s |
| 100 | 100/100 | 14,702 → 14,702 | 263 / 329 ms | 249 / 283 ms | 7.9/s |

A hundred phones cost about 10 ms over one: nothing is lost, and the delay is the distance to the host, not the
load. On a relay running on the booth PC over local Wi-Fi the same test with 50 phones gives 1 ms (p50) and 4 ms
(p95). The 8-taps-a-second cap holds, so one auto-clicker can't swing a team.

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
  [elevenlabs.io](https://elevenlabs.io); a few game cues with Mirelo via Higgsfield.
- Fonts: Liberation Sans in the game (SIL OFL, file in `Updraft/Assets/TextMesh Pro/Fonts`); Inter and Sora in the
  video (SIL OFL, Google Fonts).
- Video: made in code with [Remotion](https://www.remotion.dev) ([video/](video/)).

## Not done yet

A playtest with a real crowd. Balance (card costs, energy, team card limits, the 75-second run) is tuned with bots
and simulated phones, not yet with a queue of strangers. In the last three recorded runs with 6 to 9 simulated phones Storm
won two, and in the busiest ones about half the plays were refused because the team's sky was full: both worth
checking with real people. The load test above shows the relay keeps up with a crowd; it can't
show whether strangers find the game fun.
