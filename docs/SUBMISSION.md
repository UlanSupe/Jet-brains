# Devpost submission — ready to paste

Category 3 (Event Mini Game). Deadline: January 12, 2027, 11:00 am Pacific.

## Links

| Field | Value |
|---|---|
| Repository | https://github.com/UlanSupe/Jet-brains |
| Working demo | https://updraft-relay.onrender.com (a computer opens the game; phones join from its QR) |
| Judge build (Windows) | https://github.com/UlanSupe/Jet-brains/releases/latest |
| Video | https://youtu.be/bPJiPvgVlTU |
| Bonus prize write-up | https://github.com/UlanSupe/Jet-brains/blob/main/docs/AI_WORKFLOW.md |

## Tagline

The queue is the weather: one fan flies, everyone in line plays along from their phone.

## Text description

At a Cloud9 booth one person plays and fifteen people wait. UPDRAFT turns the whole queue into players.
Most booth games are a solo aim test with a leaderboard to keep people around; in UPDRAFT the line itself plays.

One fan flies a little sky spirit up through nine cloud layers in a 75-second arcade climb. Everyone waiting scans
a QR code (no app, no login) and becomes the wind with a one-thumb game of their own, **Charge & Drop**: hold
the ring while it closes in and let go in the green zone, then tap one of three lanes above the flyer within 5 s.
**Tailwind** throws lift where the flyer is going; **Storm** drops thunderclouds where it will try to escape.
Dead-centre timing is a PERFECT, a bigger thermal or a wider cloud that hunts. Timing is a skill on the phone, aim
is a read of the player at the booth, and each side has its own look, colours and haptics. In the last 10 seconds
every phone's PERFECT zone doubles.

Every run ends with a shareable flight card on the player's phone, daily boards for flyers *and* winds, and a
booth dashboard that tells the events team how many people actually engaged: flights, phones joined, peak crowd,
interactions per hour, with a one-day report to download.

**The sky beyond the booth:** in online mode the booth plays on the public relay, so fans watching a Cloud9 stream
or at home scan the same QR and play the same flight as the line, from their phone's live map of the sky. A stream
overlay (an OBS browser source) shows the join QR, the live sky, who threw what and how many play online, and the
report counts phones *at the booth* and *online* apart: reach beyond the 15 people in line, in numbers. When Cloud9
takes a round on stage, staff press **Cloud9 wave**: golden lift for the flyer and a gold flash on every phone and
overlay at once.

**How it's built:** a Unity 6 (URP 2D) game is the authority for physics, drops and scores; an ASP.NET Core
(.NET 10) relay connects phones over WebSockets, checks every drop (a real lane, no faster than a real charge, so a
script can't swing a team), stores runs and serves the flight cards, the dashboard and a WebGL build. Phone pages are plain HTML and JS.

**JetBrains tools:** built in **Rider**, the main IDE for reviewing, fixing and running everything. **Junie**
inside Rider wrote the relay's integration tests (12 with real WebSocket clients), the GitHub Actions CI with
**Qodana** and a **JetBrains HTTP Client** smoke suite, the Docker/Render deploy and the booth report. **JetBrains Air**
built the flight-card video clip and the phone page in five languages. Most of the other code was written with Claude
Code and reviewed in Rider. The `.idea` and `.junie` folders are committed.

**Tested under load:** 100 simulated phones on the hosted relay, 14,702 taps, none lost, about 10 ms added over a
single phone; with Charge & Drop on a local relay, 100 phones and 3,600 drops, none lost. **Tested under a thumb:**
on every push a Chromium phone (Playwright, real touch input) plays the phone page against a fake booth screen and
checks nine ways a thumb goes wrong: the release that arms must not drop, the 5 s pick window (measured 5.01 s), a
long press, a bounce right after arming, a drag on the sky, letting go too early.

## About the project (Devpost story)

## Inspiration
At an esports booth one person plays and fifteen people stand in line staring at their phones. Most booth games
are a solo aim test with a leaderboard to keep people around. We wanted the line itself to play.

## What it does
One fan flies a little sky spirit up through nine cloud layers in a 75-second arcade climb. Everyone in the queue
scans a QR code (no app, no login) and becomes the wind with its own one-thumb game, **Charge & Drop**: hold the
ring while it closes in and let go in the green zone, then read the flyer and tap one of three lanes above it
within 5 seconds. **Tailwind** throws lift where the flyer is going, **Storm** drops clouds where it will escape; dead-centre
timing makes a PERFECT. Every drop carries its player's name and scores by what it did to the flyer, and in the
last 10 seconds the PERFECT zone doubles. The run ends with a flight card on the player's phone, daily boards for
flyers *and* winds, and a dashboard that tells the events team how many people actually engaged.

**The sky beyond the booth:** in online mode the booth plays on the public relay, so fans watching a Cloud9 stream
or at home scan the same QR and play the same flight as the line, from their phone's live map of the sky. A stream
overlay (an OBS browser source) shows the join QR, the live sky, who threw what and how many play online, and the
report counts phones *at the booth* and *online* apart: reach beyond the 15 people in line, in numbers. When Cloud9
takes a round on stage, staff press **Cloud9 wave**: golden lift for the flyer and a gold flash on every phone and
overlay at once.

## How we built it
- **Unity 6 (URP 2D)** booth game, the authority for physics, drops and scores; Windows and WebGL builds.
- **ASP.NET Core (.NET 10)** relay: WebSockets to the phones and the game, run storage, flight cards, the
  dashboard and a one-day booth report.
- Plain HTML/JS phone pages, so joining takes seconds.
- **Rider** for everything, **Junie** for the relay's integration tests, CI with **Qodana** and a **JetBrains HTTP
  Client** suite, the Docker/Render deploy and the booth report; **JetBrains Air** for the flight clip and the five
  phone languages. Most other code was written with Claude Code and reviewed in Rider.

## Challenges
- **A bet nobody can call in advance:** 222 beginner-bot flights showed Tailwind winning most of them on two of the three daily skies,
  so each sky now has its own win line near the median climb of a beginner bot.
- **Fairness:** a big team could drown a small one, so each team keeps at most six drops in the sky (a seventh
  retires its oldest), and a phone's cloud stings the flyer but never floors it.
- **A game on the phone, not a button:** the first version was "tap GUST as fast as you can"; a card game with
  hidden information came next and was too much for a noisy queue (half the plays were refused when a team's sky was
  full). Charge & Drop keeps real skill (timing) and a real decision (which lane) in one thumb movement, and never
  refuses a real thumb. Play at a real phone showed that doing both in one swipe was too hard, so it became two
  beats: let go in the green to charge, then 5 seconds to read the flyer and tap a lane. The phone judges its own
  timing, so venue Wi-Fi lag never costs a PERFECT, and after the flight it shows timing, read time and hits.
- **Load:** a hundred phones and hundreds of taps a second. The relay drops excess messages instead of kicking,
  never waits on a slow phone, and caps phones per room. Load test on the hosted relay: 100 phones, 14,702 taps,
  none lost.
- **Honest scores on a public relay:** the browser build can't keep a secret, so the relay watches every flight
  live instead. It hands the booth screen a one-time token at take-off and stores a score only for a flight it saw
  land, no higher than it saw, once. A forger would have to fly a believable 75-second fake in real time.
- **Phones drop off Wi-Fi:** a phone keeps a key in the browser and gets its old seat, team and points back.
- **Real booths:** venue Wi-Fi shares one IP (so no per-IP limits), people walk away mid-screen (the game resets
  to attract after 30 s), and the free host sleeps (a scheduled ping keeps it awake during judging, and if the
  game can't reach the relay, sky spirits play the crowd so the booth still shows both halves).
- **The first fan of the day has no queue:** any side nobody is playing gets sky spirits, bot phones that charge and
  drop like people, so a solo flyer still meets a crowd. A person who joins takes their side over at once, and spirits
  never count on boards, crowd stats or badges.

## What we learned
Give the crowd agency that matters, but keep the flyer in control. And agents are fastest when each task has a
written outcome and someone reads every diff before it lands.

## Built with

Unity, C#, URP 2D, ASP.NET Core, .NET 10, WebSockets, JavaScript, HTML, CSS, Docker, Render, GitHub Actions,
Qodana, JetBrains HTTP Client, Rider, Junie, JetBrains Air, xUnit, Playwright, Remotion, ElevenLabs

## AI tools

Junie (in Rider), JetBrains Air, Claude Code, ElevenLabs (voice-over, sound effects and Eleven Music).

## Methodology write-up

**Problem:** booth games serve one player at a time. Everyone else in line is a spectator, gets bored and leaves,
and the events team can't tell how many people actually engaged.

**Approach:** give the queue a real role without slowing the line. Joining has to take seconds, so phones use a
web page from a QR code: no app, no account. The crowd needs agency that matters, so the two teams spawn things
in the flyer's world, through a one-thumb mini-game a stranger learns in three seconds: hold a closing ring, let go
when it's green, tap a lane. Timing is the skill, choosing the lane is the read of the flyer, and team limits keep a
big team from drowning a small one. The flyer stays in control: the game owns all rules and physics, and the crowd shapes the sky around them.
Each run is short (75 s) so the line keeps moving, and ends with something to take away (a flight card) and a
reason to stay (daily boards, a hidden Golden Feather, secret callsigns).

**For the events team:** a dashboard and a one-day report turn the booth into numbers: flights, phones joined,
peak crowd, interactions per flight, busiest hour, and how many played at the booth and how many online. In online
mode a stream overlay and the Cloud9 wave carry the booth to everyone watching the event, not only the line.

**Engineering:** the relay is the trust boundary (input checked, drops rate-limited, staff controls behind a PIN),
covered by integration tests and CI. It runs on the booth PC over local Wi-Fi (1–4 ms latency) or hosted for
remote play.

## Testing instructions

Fastest: open https://updraft-relay.onrender.com/judge on a computer. One page holds the booth screen (it flies
itself, sky spirits play both sides of the crowd), a phone in the line that you play with the mouse, and that
room's dashboard, which fills in when the flight lands. Press **Cloud9 wave** (what staff press when Cloud9 takes a
round on stage) and open **Online view** (what fans watching online see; scan its QR with your own phone to play
from anywhere). To play every part yourself:

1. Open https://updraft-relay.onrender.com/play/ on a computer (Chrome, Edge or Firefox). The free host may take about a
   minute to wake up on the first visit.
2. Scan the QR code on the screen with a phone, enter a nickname and pick Tailwind or Storm.
3. On the computer one mouse is enough: click to start, NEXT on the callsign and colour screens, then click to flap and hold
   to glide; the wisp follows the cursor (keyboard: Space, A / D; a gamepad works too). On the phone hold the ring, let go
   when it turns green, then tap a lane within 5 s (on a laptop: hold and release Space, press ← ↑ →): a thermal or storm cloud lands in
   that lane on the big screen with your name.
4. After the run, scan the results QR for the flight card; **Dare a friend** on it sends a link that opens the same sky with
   your climb as the ghost. The dashboard is at `/dashboard`, the second monitor's live board at `/stage`.

No phone at hand? Open https://updraft-relay.onrender.com/join in a second browser window: it joins the game screen opened last. The Windows
build is on the Release page above; run `UPDRAFT.exe -relay https://updraft-relay.onrender.com`. No phone and no
crowd: the game fills any empty side with sky spirits (bot phones named "Sky …");
https://updraft-relay.onrender.com/play/?democrowd keeps them on both sides.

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
