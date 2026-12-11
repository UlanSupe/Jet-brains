# UPDRAFT — demo video script (≤ 3:00)

The judges score the video on: does it show the project working end to end, does it say what problem it solves, for
whom and why it matters, and is it easy to follow. Every scene below earns one of those.

Voice: one narrator (ElevenLabs), warm and confident, a bit of booth energy, never a trailer voice.
Music: one airy electronic track that builds; ducks under the voice. SFX on every cut (whoosh / impact / pop).
Look: the game's own palette (navy → violet → cyan sky, gold accents), frosted-glass cards, the game's sprites as
motion-graphics props. Type: Sora (display) + Inter (body).

Scene durations follow the voice-over: each scene lasts as long as its line plus its `pad` (see `src/scenes.ts`).

| # | Scene | Voice-over | On screen | Criterion |
|---|---|---|---|---|
| 1 | **Hook** | "At every esports booth, one fan plays… and fifteen people stand in line, staring at their phones." | Camera rises through clouds; kinetic type **1 PLAYS** / **15 WAIT**; a row of 15 grey phones | problem |
| 2 | **Turn** | "So we asked: what if the line *was* the game?" | Phones light up cyan and violet one by one, whip-zoom into the **UPDRAFT** logo slam + *the queue is the weather* | idea |
| 3 | **How it works** | "One player flies a little sky spirit up nine layers of sky, in seventy-five seconds. Everyone in line scans a QR code — no app, no login — and gets a game of their own. Hold the ring… and when it turns green, flick it into a lane above the flyer. Team Tailwind throws lift where the flyer is going. Team Storm drops thunderclouds where it will try to escape. And every drop carries the name of the fan who threw it." | The big screen beside the recorded phone, frame for frame: join page, the Tailwind phone charging and flicking, then the Storm phone; drops signed with names | end to end |
| 4 | **Montage** | "Hit the dead centre, and it's a PERFECT: a golden thermal… or a storm cloud that hunts. Each side gets its own phone: dawn and turquoise, or night and lightning. Nobody in line yet? Sky spirits play the empty side, until a real fan takes it over. And in the last ten seconds, every PERFECT zone doubles." | PERFECT (screen + Tailwind phone) · TWO PHONES (both themes side by side) · SKY SPIRITS (a solo flight) · FINAL 10 (screen + Storm phone) | design |
| 5 | **The fun layer** | "Before takeoff, the crowd calls how high the flyer will get. Every day rolls its own weather. A golden feather hides in the same spot all day, so by lunchtime the whole line is shouting where it is. And Assist mode gives kids and first-timers a real flight with one button." | Four glass cards flip in: CALL IT · TODAY'S SKY · GOLDEN FEATHER · ASSIST | idea, design |
| 6 | **After the flight** | "Every flight ends with a shareable card — altitude curve, badges, the crowd's verdict — straight to the player's phone. And the crowd gets its own leaderboard." | Results screen → phone slides up with the flight card; boards | design |
| 7 | **For the events team** | "For the events team there's a live dashboard: flights, phones joined, peak crowd, engagement by the hour. Staff can switch today's sky, record a pro's ghost or put a message on the big screen, from any laptop, behind a PIN." | Dashboard in a browser frame, counters ticking up, booth controls highlighted | impact |
| 8 | **How it's built** | "Under the hood: Unity 6 for the game, an ASP.NET Core relay, and plain web pages — no app store, no cloud bill. And Junie, the AI agent in JetBrains Rider, wrote the relay's integration tests, the CI with Qodana, and the events team's one-day report." | Animated architecture (Phones → Relay → Unity), then Junie's three pieces of work with the files that prove them | tech |
| 9 | **Outro** | "UPDRAFT. Nobody waits. Everybody plays." | Logo, tagline, *Play it now* link + QR, "Cloud9 × JetBrains · Sky's the Limit 2026 · Category 3" | presentation |

## Footage list

| Clip | How it's captured |
|---|---|
| `gameplay.mp4` | `UPDRAFT.exe -autopilot -record <dir> -recordSeconds 130` with `node tools/crowd-sim.mjs <room> 6` and two `tools/phone-recorder.mjs` phones (Juno · tail, Rook · storm), encoded with `npx remotion ffmpeg` |
| `phone-tail.mp4`, `phone-storm.mp4` | `tools/phone-recorder.mjs` logs two phones during the same flight; `phone-capture.mjs` replays each log in the phone page's `?replay=1` mode, one screenshot per booth frame (the game's `clock.txt`), so phone and screen line up frame for frame |
| stills | `docs/media/*` (results, flight card, dashboard, wisp picker, call it, final gust) |

## Build it

The edit is code ([Remotion](https://www.remotion.dev), React): `src/theme.ts` (scene list, script text, timing),
`src/scenes.tsx` (one component per scene), `src/kit.tsx` (sky, type, phone/screen frames, labels), `src/transitions.tsx`.

```
cd video && npm install
npm run studio                         # live preview + timeline in the browser
npm run render                         # -> out/updraft-demo.mp4
```

- **Scene timing follows the voice-over**: replace `public/audio/vo/sN.mp3` and update the line in `theme.ts`; the scene
  re-times itself and word-synced animations and captions move with it.
- **Gameplay footage** (`public/footage/gameplay.mp4`, not committed): relay + `node tools/crowd-sim.mjs BOOTH 6`, then
  `UPDRAFT.exe -autopilot -record <dir> -recordSeconds 125 -relay http://localhost:5080 -room BOOTH -popupwindow -screen-width 1920 -screen-height 1080`,
  then `npx remotion ffmpeg -framerate 30 -i <dir>/%05d.jpg -c:v libx264 -crf 17 -pix_fmt yuv420p public/footage/gameplay.mp4`.
  Moments used by the edit are seconds into that clip (`Clip at={…}` in `scenes.tsx`); re-check them after a re-record.
- **Crisp page captures**: `node capture.mjs <url> <out.png> <w> <h> <scale>` (dashboard, flight card).
- Audio: voice, music and transition SFX from ElevenLabs; in-game cues from `Resources/Audio`.

## To do before the final cut

- Outro: set `PLAY_URL` in `src/scenes.tsx` once the relay is public, and re-render.
- If Air or WebStorm end up doing real work, add them to scene 8 (and only then).
- Real booth footage (people + phones), if there's a playtest: even 5 seconds of real hands beats any animation.
- Upload `out/updraft-demo.mp4` to YouTube (public or unlisted-public, as the rules ask) and link it in the submission.
