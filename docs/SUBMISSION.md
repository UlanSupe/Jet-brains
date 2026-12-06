# Devpost submission — ready to paste

Category 3 (Event Mini Game). Deadline: January 12, 2027, 11:00 am Pacific.

## Links

| Field | Value |
|---|---|
| Repository | https://github.com/UlanSupe/Jet-brains |
| Working demo | https://updraft-relay.onrender.com (a computer opens the game; phones join from its QR) |
| Judge build (Windows) | https://github.com/UlanSupe/Jet-brains/releases/tag/v1.0.0 |
| Video | *YouTube link, public* |
| Bonus prize write-up | https://github.com/UlanSupe/Jet-brains/blob/main/docs/AI_WORKFLOW.md |

## Tagline

The queue is the weather: one fan flies, everyone in line plays along from their phone.

## Text description

At a Cloud9 booth one person plays and fifteen people wait. UPDRAFT turns the whole queue into players.
Most booth games are a solo aim test with a leaderboard to keep people around; in UPDRAFT the line itself plays.

One fan flies a little sky spirit up through nine cloud layers in a 75-second arcade climb. Everyone waiting scans
a QR code (no app, no login) and becomes the wind: **Tailwind** taps GUST to open thermals that lift the flyer,
**Storm** brews thunderclouds to knock them down, and each spawn is tagged with the tapper's name. Every 15
seconds the crowd votes on a sky event, and in the last 10 seconds, FINAL GUST, every phone becomes one big
button in a tug-of-war over the flyer's altitude.

Every run ends with a shareable flight card on the player's phone, daily boards for flyers *and* winds, and a
booth dashboard that tells the events team how many people actually engaged: flights, phones joined, peak crowd,
interactions per hour, with a one-day report to download.

**How it's built:** a Unity 6 (URP 2D) game is the authority for physics, scores and votes; an ASP.NET Core
(.NET 10) relay connects phones over WebSockets, rate-limits taps (8 per second, so an auto-clicker can't swing a
team), stores runs and serves the flight cards, the dashboard and a WebGL build. Phone pages are plain HTML and JS.

**JetBrains tools:** built in **Rider**, the main IDE for reviewing, fixing and running everything. **Junie**
inside Rider wrote the relay's integration tests (12 with real WebSocket clients), the GitHub Actions CI with
**Qodana** and a **JetBrains HTTP Client** smoke suite, the Docker/Render deploy and the booth report. Most of
the other code was written with Claude Code and reviewed in Rider. The `.idea` and `.junie` folders are committed.

**Tested under load:** 100 simulated phones on the hosted relay, 14,702 taps, none lost, about 10 ms added over a
single phone.

## Methodology write-up

**Problem:** booth games serve one player at a time. Everyone else in line is a spectator, gets bored and leaves,
and the events team can't tell how many people actually engaged.

**Approach:** give the queue a real role without slowing the line. Joining has to take seconds, so phones use a
web page from a QR code: no app, no account. The crowd needs agency that matters, so the two teams spawn things
in the flyer's world and vote on sky events, with costs that scale by team size so a big team can't simply drown a
small one. The flyer stays in control: the game owns all rules and physics, and the crowd shapes the sky around them.
Each run is short (75 s) so the line keeps moving, and ends with something to take away (a flight card) and a
reason to stay (daily boards, a hidden Golden Feather, secret callsigns).

**For the events team:** a dashboard and a one-day report turn the booth into numbers: flights, phones joined,
peak crowd, interactions per flight, busiest hour.

**Engineering:** the relay is the trust boundary (input clamped, taps rate-limited, staff controls behind a PIN),
covered by integration tests and CI. It runs on the booth PC over local Wi-Fi (1–4 ms latency) or hosted for
remote play.

## Testing instructions

1. Open https://updraft-relay.onrender.com on a computer (Chrome, Edge or Firefox). The free host may take about a
   minute to wake up on the first visit.
2. Scan the QR code on the screen with a phone, enter a nickname and pick Tailwind or Storm.
3. On the computer press Space, type a three-letter callsign and press Space again, pick a wisp colour and press
   Space to take off (Space / W / ↑ to flap, hold to glide, A / D to steer). Tap GUST on the phone and watch
   thermals or storm clouds appear with your name.
4. After the run, scan the results QR for the flight card. The dashboard is at `/dashboard`.

No phone at hand? Open https://updraft-relay.onrender.com/?room=BOOTH in a second browser window. The Windows
build is on the Release page above; run `UPDRAFT.exe -relay https://updraft-relay.onrender.com`.

## YouTube

**Title:** UPDRAFT: the queue is the weather | Cloud9 × JetBrains Sky's the Limit 2026

**Description:**

> A booth mini game where everyone in line plays from their phone. Category 3 entry for Cloud9 × JetBrains:
> Sky's the Limit 2026.
>
> Play: https://updraft-relay.onrender.com
> Code: https://github.com/UlanSupe/Jet-brains
>
> Voice, sound effects and music (Eleven Music) made with elevenlabs.io.
