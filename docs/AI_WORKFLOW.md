# How AI built UPDRAFT — workflow story

*Bonus prize entry (Best AI-Powered Workflow Story).*

## The setup

- Solo developer, Unity 6 + ASP.NET Core + vanilla web.
- IDE: **JetBrains Rider**: reviewing changes, fixing errors, writing code by hand, terminal for builds and tests.
- Agent: **Junie** inside Rider for scoped tasks (relay tests, CI + Qodana, Docker/Render deploy, booth report).
- Outside JetBrains: most of the code was written with **Claude Code**; Rider is where it was reviewed, fixed and run.

Two agents, one rule: neither one's work ships unchecked. Claude Code built the game, relay and pages; Junie took
the jobs that make it a product (tests, CI, deploy, the events-team report); Claude Code and I reviewed Junie's
diffs, and Junie's tests now guard Claude Code's relay.

## How I work with an agent

- **One card, one outcome.** Each task is a card in [JUNIE_TASKS.md](JUNIE_TASKS.md): the files in play, what
  "done" means, and the checks I'll run myself. The prompt is the card, pasted as is.
- **Constraints in the prompt, not after the fact.** "Don't change game rules or the phone page behaviour",
  "use a temp directory for runs.jsonl so tests never touch relay/data", "Unity tests are out of scope for CI,
  say so in a comment". Fences are cheaper than reverts.
- **The agent decides the how, I decide the trade-offs.** Junie picked the host after comparing three; it stopped
  and asked me only where the choice was mine (how the WebGL build gets into the image).
- **Every diff is read in Rider before it lands**, and the tests are run by me, not just reported as green.
- **[.junie/guidelines.md](../.junie/guidelines.md)** keeps Junie on the project's rules without repeating them
  in every prompt: the game is the authority, the relay is the trust boundary (rate limits, PIN check), no new
  dependencies, never commit build output or secrets, and "done" means it builds, tests pass, new logic has a test
  and the README says how to use it.

## Sessions

### Card 1 + 2 · Public relay and its integration tests — Junie

| | |
|---|---|
| **Asked** | Make the relay deployable as a public demo: multi-stage Dockerfile, WebGL build in the image without committing it, a free Docker + WebSocket host, daily boards on a `TZ` env var, `ADMIN_PIN` from a host secret, a "Try it now" README section. Then an xUnit + `WebApplicationFactory` test project with real WebSocket clients. |
| **Agent's plan** | Read the relay, `.gitignore` and the Unity build script first; found the WebGL output is gitignored, so a Docker build can't just copy it. Compared Render, Koyeb and Fly.io on free-tier limits, cold starts and WebSockets, with sources, and recommended Render (free, WebSockets, sleeps after 15 idle minutes). Asked one question: GitHub Release asset or deploy branch? I picked the Release. Wrote a four-step plan to [.junie/plans/](../.junie/plans/deploy-updraft-public-demo.md). The session was interrupted mid-way and resumed from that plan. |
| **What it built** | `relay/Dockerfile` (SDK build, runtime image, downloads the pinned Release ZIP into `/play/`), `.dockerignore`, `render.yaml`, the release-pointer file, board day from `TZ` with UTC fallback, PIN no longer printed to logs, `relay.Tests/` and `UPDRAFT.sln`. 10 tests green: stamping, the 8 gusts/s limit, run auth and storage, admin PIN and sanitising, QR, stats, timezone boundaries. |
| **What I fixed** | Junie said plainly that Docker and `/play/` were unverified (no Docker locally, no Release yet); the first real Render build then failed. The ZIP I'd made with Windows PowerShell stores `Build\x` paths, `unzip` exits 1 on that warning and `set -e` stopped the build. Fixed by treating exit 1 as a warning and checking `Build/play.loader.js` exists (`f1c93e3`). The README "Try it now" links pointed at a placeholder host, so I hid them until the relay was live. |

### Card 3 · CI on every push — Junie

| | |
|---|---|
| **Asked** | GitHub Actions on push and PR: relay build + tests, Qodana for .NET (community linter), and the JetBrains HTTP Client suite `relay/booth.http` against a running relay, with `client.test` assertions. |
| **What it built** | `.github/workflows/ci.yml` (three jobs), `qodana.yaml` (`qodana-cdnet` on the relay), `relay/booth.http` covering `/stats`, `/join-url`, `/qr`, `/api/top`, `/api/runs`, `/dashboard` and a wrong-PIN 401. |
| **What I fixed** | It couldn't run the HTTP Client suite locally (no Docker, Java below 17) and said so, choosing JetBrains' Docker image on the GitHub runner instead. It added badges for a repository that didn't exist yet (`OWNER/REPO`), so I held them back. After the first push I enabled Actions; all three jobs went green on the first run, and the real CI badge went into the README. |

### Card 4 · Booth report for the events team — Junie

| | |
|---|---|
| **Asked** | `GET /api/report?day=&room=` plus a dashboard section: flights, unique flyers, phones joined, peak crowd, interactions, summit rate, busiest hour, top 5; CSV + JSON download and a one-page print view, in the existing style and accessibility rules. |
| **What it built** | The endpoint with date and room validation, per-day counter snapshots alongside the existing `/stats`, the dashboard section with downloads and print styles, and an integration test (11 green). It flagged that live counters reset when the relay restarts and documented it. |
| **What I fixed** | Review caught a day mismatch: the leaderboard used the server's `TZ` day while the dashboard and report used the booth browser's date, so near midnight they showed different days. `/api/top` now takes `day=` from the dashboard, with validation and a test (12 green). A mutation check confirmed the suite has teeth: deleting the rate-limit line turns the gust test red. |

### Card A + B · Flight clip and five languages — JetBrains Air

| | |
|---|---|
| **Asked** | A *Clip* button on the flight card: a 6-second 9:16 video of the climb drawn on a canvas, shared as a file or downloaded, short and still under reduced motion. And the phone page in English, Spanish, Brazilian Portuguese, French and Russian, chosen by the browser or `&lang=`. |
| **What it built** | `recordClip` in `card.html` (canvas `captureStream` + `MediaRecorder`, MP4 first, WebM fallback, the button hidden where recording is not supported) and a `STRINGS` table in the phone page with every label, toast and canvas word, plus a relay test that all five languages are served. Messages the relay sends in English ("your lift caught …") are translated on the phone. |
| **What I fixed** | `&lang=en` (and `&lang=pt-BR`) fell through to the browser language, so a Russian phone could not switch to English; now both work. Checked by hand: a Russian phone through a whole flight (drops land, toasts translated), French and Portuguese join screens on a 375 px phone, and the clip records a 1.2 MB MP4. |

## What worked, what didn't

**Worked**
- Junie read before it wrote, and asked one question instead of guessing on the one decision that was mine.
- Its reports were honest about limits: "Docker image and /play/ verification remain blocked", "a live demo is
  not claimed". That told me exactly where to look first.
- Tests use real WebSocket clients and a temp run store, so they test the relay as phones use it.
- Agents reviewing agents: Claude Code found the timezone mismatch in Junie's code; Junie's tests now catch
  regressions in Claude Code's relay.

**Didn't**
- What no one could run locally broke first: the Docker step failed on Render over a ZIP path quirk. A CI job that
  builds the image would have caught it before the deploy.
- Placeholders (`HOST`, `OWNER/REPO`) went into the README as if live; the prompt asked for links before a host
  existed.
- One long session (deploy + tests) was interrupted; the written plan in `.junie/plans/` is what made it
  resumable.

**Next time:** ask for a Docker build job in CI along with the Dockerfile, and give each card a "what you can't
verify, list it" line so the gaps arrive as a checklist. (The Docker job is now in CI: the first lesson, closed.)

## After the cards: the same loop, written down first

Later relay work followed the cards' rule (outcome first, checks I run myself), with Claude Code and one more step:
the design and the plan are committed before the code.

- **Crowd limits** ([spec](superpowers/specs/2026-12-06-relay-limits-design.md),
  [plan](superpowers/plans/2026-12-06-relay-limits.md)): a hundred phones and 300 taps a second. Three approaches
  were written up; the hard one (kick offenders, per-IP caps) was rejected because every phone at a booth shares the
  venue Wi-Fi's one address. Each limit got a failing test first (20 messages/s, 300 phones a room, 100 rooms, a phone
  that never reads can't stall the others), then the code. The load test re-run: 100 phones, 14,577 taps, 0 lost.
- **Score check:** a public relay should not accept a typed-in score. The test listing impossible runs (999,999
  points, 99,999 m, layer 9 at 100 m, a summit below the top) went red first; the check mirrors the game's own score
  formula, and a real recorded flight (7,806 points, 3,737 m, layer 7) still passes.
- **Witnessed flights:** a plausibility check still lets anyone post a believable score to a public room. Now the
  relay watches each flight and hands the booth screen a one-time token at take-off. The test went red first for
  each hole: a score with no watched flight, more height than flown, a second post, a stolen token, a climb faster
  than the wisp. Two more holes turned up while writing it: the score could arrive before the landing message (the
  relay now waits up to 3 s for it), and a public room code let anyone post onto a live flight (hence the token).
- **Phones keep their seat:** a phone that drops off Wi-Fi used to come back as a new player and lose its cards. It
  now sends a random key it keeps in the browser, and the newest connection with that key takes the old id. A
  mobile socket can linger half-open, so the test closes only one side and checks no "left" is sent.
- **Review caught a real bug in the instructions:** the hosted game picks a random room, but the judge text said to
  open `?room=BOOTH` without a phone, which joins nobody's game. Fixed with a `/join` link to the newest game screen,
  test first.
- **Charge & Drop** ([spec](superpowers/specs/2026-12-11-charge-and-drop-design.md)): the phone game was rebuilt
  twice. A card game with hidden information was too much for a noisy queue, and in busy runs about half the plays
  were refused. The design (a one-thumb charge ring and a flick into one of three lanes) came from me; the agent
  wrote the spec, the code and the checks. The relay test for drops went red first, and for a reason I didn't expect:
  a drop with a bad lane used up the phone's rate-limit slot, so the next real drop was thrown away. Driving the phone
  page in a real browser found two more: a canvas on a hidden screen drew with a negative radius, and a browser that
  refuses pointer capture stopped the charge before it started. A run with nine simulated phones showed drops
  piling into one unreadable spot on the big screen and a Storm crowd pinning the flyer at layer 2, so drops now
  stack upward in a busy lane and a phone's cloud stings without flooring the flyer. The first fix overshot
  (Tailwind 3 of 3); the second came out 2–2 over four flights. Tuned against bots, so it still needs real thumbs.

## Numbers

| | |
|---|---|
| Agent sessions (Junie) | 4 cards, 4 prompts |
| Junie's commit | `23ab2f8`: 11 files, +784 lines (the report and `TZ` code landed inside `a6654d2`) |
| Tests added by Junie | 11 of the relay's 12 |
| CI | 3 jobs (tests, Qodana, HTTP Client), green on the first run |
| Bugs found in review / on deploy | 3: board-day mismatch, README placeholders, Docker `unzip` exit code |
| Load test (after) | 100 simulated phones on the hosted relay, 0 taps lost — see the README |
| Relay tests today | 23 (Junie's tests still guard the core), CI now 4 jobs with the Docker image build |
