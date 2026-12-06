# Task cards for Junie and JetBrains Air

Real remaining work for UPDRAFT, each sized for one agent session in Rider. Each card says which tool to use, why it
matters for the judging, the prompt to paste, how to check the result, and what to keep as evidence.

> **How it went:** all four cards ended up done by Junie inside Rider (tests, CI and deploy in commit `23ab2f8`, the
> booth report inside the first commit); Air and WebStorm, planned
> below for cards 1 and 4, were not used.

## How to run a card

1. Open the repo root in **Rider**, then open Junie (or Air). Junie reads [`.junie/guidelines.md`](../.junie/guidelines.md)
   automatically, so the prompts below stay short.
2. Paste the prompt. Let the agent plan first and read its plan before it edits; push back where it's wrong.
3. Review every diff in Rider before accepting. Run the checks under **Done when** yourself.
4. Commit with the tool in the message, e.g. `relay: integration tests (Junie)`, so `git log` tells the story.
5. Evidence for the bonus prize: start a screen recording before you paste the prompt (Win+Alt+R), keep the `.junie` /
   `.air` folders, and write 4–5 lines per card in [`AI_WORKFLOW.md`](AI_WORKFLOW.md) right after, while you remember
   what you changed and why.

Suggested order: 2 → 3 → 1 → 4 (tests first, so CI and the deploy have something to run).

---

## Card 1 · Public relay for the judges — **JetBrains Air**

**Why:** judges must be able to play from their own phones, from anywhere ("Working project" in the submission rules).
Today the relay only lives on the booth's Wi-Fi.

**Prompt:**
```
Make the UPDRAFT relay (relay/, .NET 10 minimal API) deployable as a public demo the hackathon judges can open.

1. Add a multi-stage Dockerfile for relay/ (sdk to build, aspnet runtime to run) and a .dockerignore.
   The relay already reads PORT and PUBLIC_URL (used for the QR codes) from the environment; keep that.
2. The WebGL build (relay/wwwroot/play/, ~18 MB, gitignored) must be in the deployed image so /play/ works.
   Pick a way that doesn't commit build output to main (for example: a GitHub Release asset the Dockerfile
   downloads, or a separate deploy branch) and document it.
3. Deploy target: a free host that supports Docker and WebSockets (compare Render, Koyeb and Fly.io on
   free-tier limits, cold starts and WebSocket support; recommend one). Add its config file to the repo.
4. Runs are stored in relay/data/runs.jsonl; on the host this is ephemeral. That's acceptable for a demo,
   but say so in the README, and make the daily boards use a TZ env var instead of the server's local day.
5. Set ADMIN_PIN from a host secret so the dashboard's booth controls aren't guessable.
6. Add a "Try it now" section at the top of README.md: public /play/ link, how to join from a phone,
   /dashboard link.
Don't change game rules or the phone page behaviour.
```

**Done when:** `docker build` and `docker run -p 5080:5080` work locally; on the public URL `/play/` loads, the QR on the
attract screen opens the phone page on mobile data (not Wi-Fi), and a finished flight's card opens at `/card/<id>`.

**Evidence:** Dockerfile, host config, the README "Try it now" link, an Air session recording.

---

## Card 2 · Relay integration tests — **Junie**

**Why:** criterion 1 asks for a working, non-trivial implementation; the relay is the trust boundary and has no tests yet.

**Prompt:**
```
Add an integration test project for the UPDRAFT relay (relay/Program.cs, .NET 10 minimal API with top-level
statements). Use xUnit and Microsoft.AspNetCore.Mvc.Testing (WebApplicationFactory); add
`public partial class Program;` to Program.cs if needed. Put it in relay.Tests/ and add both projects to a
root solution so Rider's test runner finds them.

Cover, with real WebSocket clients where needed:
- a phone joining a room gets stamped with id/name/team before the game receives its messages;
- gust rate limit: more than 8 gusts per second from one phone are dropped;
- POST /api/run is rejected (403) for a room with no live game socket, accepted (id returned) when one is connected,
  and the stored run is served by GET /api/run/{id};
- POST /api/admin: wrong PIN → 401, unknown cmd → 400, announce text is stripped of < > and capped at 60 chars,
  offline room → 404 (set ADMIN_PIN through the environment in the test);
- GET /qr returns a PNG; GET /stats lists the room with its phone count.
Use a temp directory for runs.jsonl so tests never touch relay/data.
```

**Done when:** `dotnet test` is green in Rider's test runner and from the command line; deleting a rate-limit check in
`Program.cs` makes a test fail (try it, then revert).

**Evidence:** `relay.Tests/`, the root solution, a screenshot of Rider's test runner.

---

## Card 3 · CI on every push — **Junie**

**Why:** shows the project is maintained like a product, and runs JetBrains' own tooling (Qodana) on it.

**Prompt:**
```
Add GitHub Actions CI for UPDRAFT in .github/workflows/ci.yml, triggered on push and pull request:
1. relay: dotnet build + dotnet test (the relay.Tests project).
2. Qodana for .NET on the relay (qodana.yaml at the repo root, community .NET linter; if the linter needs
   QODANA_TOKEN, read it from a repository secret and document that in the README).
3. Start the relay in the background and run the JetBrains HTTP Client suite relay/booth.http
   (create it if it doesn't exist: /stats, /join-url, /qr, /api/top, /api/runs, /dashboard, and /api/admin with a
   wrong PIN expecting 401, each with client.test assertions) using the HTTP Client CLI (ijhttp) or its Docker image.
Unity tests are out of scope for CI (they need a Unity licence); say so in a comment.
Add CI and Qodana badges to the top of README.md.
```

**Done when:** the workflow is green on GitHub; Qodana results open from Rider (Problems → Server-Side Analysis or the
Qodana tab); `booth.http` also runs from Rider's gutter icons against a local relay.

**Evidence:** `ci.yml`, `qodana.yaml`, `relay/booth.http`, the green badges.

---

## Card 4 · Booth report for the events team — **Junie in WebStorm**

**Why:** criterion 3 (impact) wants a credible case for a real audience. The Cloud9 events team needs numbers they can
paste into a post-event report: how many people played and engaged, and when.

**Prompt:**
```
Add a "Booth report" to the UPDRAFT dashboard (relay/wwwroot/dashboard.html, vanilla JS, no frameworks) and a
matching relay endpoint GET /api/report?day=YYYY-MM-DD&room=ABCD.
The report covers one day: flights, unique flyers, phones joined, peak crowd, average crowd per flight,
crowd interactions (gusts, votes, reactions, specials), summit rate, busiest hour, and the top 5 flyers and winds.
Compute it from relay/data/runs.jsonl plus the counters the relay already keeps for /stats.
On the dashboard: a "Download report" button that saves CSV (one row per flight) and a summary JSON, and a
print-friendly view (Ctrl+P gives a one-page summary). Keep the existing visual style (style.css tokens) and
accessibility rules (labels with every colour). Add an integration test for /api/report to relay.Tests.
```

**Done when:** after `node tools/crowd-sim.mjs BOOTH 8` plus an autopilot game run, the report shows non-zero numbers,
the CSV opens in Excel with one row per flight, and the print view fits on one page.

**Evidence:** the endpoint, the dashboard button, a sample CSV from a rehearsal (with fake names only) in `docs/media/`.
