# UPDRAFT — guidelines for Junie / Air

UPDRAFT is a 75-second booth game: one player flies in Unity, the queue plays along on phones through an ASP.NET Core
relay. Read `README.md` first for the big picture.

## Layout

| Path | What |
|---|---|
| `Updraft/` | Unity 6 project (6000.3 LTS, URP 2D, Input System only). Game code in `Assets/Updraft/Scripts`. |
| `Updraft/Assets/Updraft/Scripts/Tuning.cs` | **every** gameplay number. Never hard-code a tuning value elsewhere. |
| `Updraft/Assets/Updraft/Tests` | EditMode tests (pure logic: `Crowd`, `RunStats`, `Sky`, ghosts). |
| `relay/` | .NET 10 minimal API, single `Program.cs`. WebSockets rooms, QR codes, run storage (`data/runs.jsonl`). |
| `relay/wwwroot` | phone page (`index.html`), flight card (`card.html`), dashboard (`dashboard.html`), shared `style.css`. Vanilla JS, no build step, no frameworks. |
| `tools/` | `make_art.py` (all sprites), `crowd-sim.mjs` (fake phones). |
| `docs/` | art + sound prompts, task cards, AI workflow story. |

## Rules

- **The game is the authority.** Physics, scoring and votes live in Unity; the relay only stamps, rate-limits, stores
  and serves. Don't move game rules into the relay or the phone page.
- **Trust boundary is the relay.** Anything from a phone or HTTP body is untrusted: validate, clamp lengths, keep the
  rate limits (`gust` 8/s, `special` 1/s, `react` every 600 ms) and the admin PIN check (`FixedTimeEquals` + delay).
- **Keep it small.** No new dependencies when the standard library or the platform does it. No frameworks in
  `wwwroot`. Bump `style.css?v=N` when CSS changes so phones don't use a cached copy.
- **Art and audio are files, not code.** Sprites come from `tools/make_art.py` into `Resources/Art`; sounds are
  dropped into `Resources/Audio` by key (`docs/SOUND_PROMPTS.md`). Don't embed assets in code.
- **Accessibility:** team colours always come with an icon and a label (cyan/violet are not separable for everyone);
  no full-screen white flashes; respect `prefers-reduced-motion` on phones.
- **Never commit:** `relay/data/`, `relay/wwwroot/play/` (WebGL build output), `Updraft/Library`, `Builds`, secrets,
  real player callsigns from an event.

## Build and test

```
cd relay && dotnet run                                  # relay on http://0.0.0.0:5080 (prints the staff PIN)
node tools/crowd-sim.mjs BOOTH 8                        # 8 fake phones in room BOOTH
"<Unity 6000.3>/Editor/Unity.exe" -batchmode -nographics -projectPath Updraft -runTests -testPlatform EditMode -testResults results.xml
"<Unity 6000.3>/Editor/Unity.exe" -batchmode -nographics -projectPath Updraft -executeMethod Updraft.Editor.UpdraftSetup.BuildWindows -quit
Updraft/Builds/Windows/UPDRAFT.exe -autopilot -relay http://localhost:5080 -room BOOTH   # bot plays: end-to-end check
```

- A finished run logs `UPDRAFT run: <name> score=... meters=...` in the player log: that's the end-to-end signal.
- Stop the relay before `dotnet build` (the running exe locks the output).
- Unity batch mode: never `ImportPackage` (it hangs); the WebGL module is only installed for editor 6000.5.

## Done means

Code builds, existing tests pass, new logic has a test, and the README says how to use what you added.
