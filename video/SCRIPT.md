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
| 1 | **Hook** | "At every esports booth, one fan plays… and fifteen people stand in line, staring at their phones." *(s1, kept)* | Kinetic type **1 PLAYS** / **15 WAIT**; a row of 15 grey phones | problem |
| 2 | **Turn** | "So we asked: what if the line *was* the game?" *(s2, kept)* | Phones light up; **UPDRAFT** logo slam + *the queue is the weather* | idea |
| 3 | **How it works** | "One player flies a little sky spirit up nine layers of sky, in seventy-five seconds. Everyone in line scans a QR code — no app, no login — and gets a game of their own. Hold the ring… let go when it turns green… then you have five seconds to read the flyer and tap a lane. Team Tailwind throws lift where the flyer is going. Team Storm drops thunderclouds where it will try to escape. And every drop carries the name of the fan who threw it." *(v3_s3, new)* | Big screen beside the recorded phone, frame for frame: join, charge, release, the lanes light up, a tap; Storm phone; signed drops | end to end |
| 4 | **Montage** | PERFECT · two phones · sky spirits · FINAL 10 *(s4, kept: still true)* | Four punch-in cuts | design |
| 5 | **The fun layer** | CALL IT · today's sky · golden feather · Assist *(s5, kept: still true)* | Four carousel cards | idea |
| 6 | **After the flight** | "Every flight ends with a shareable card and a video clip, straight to the player's phone. And every fan in line sees the skill behind their drops: timing, read, and hits." *(v3_s6, new)* | Results → flight card on the phone; the phone's end screen with timing / read / hits | design |
| 7 | **For the events team** | "For the events team, there's a live dashboard and a one-day report: flights, phones joined, peak crowd, engagement by the hour. Staff run the booth from any laptop, behind a PIN." *(v3_s7, new)* | Dashboard in a browser frame, KPIs → report → booth controls → PIN | impact |
| 7b | **Beyond the booth** | "And the game doesn't stop at the rope. A stream overlay puts the same QR on the broadcast, so fans at home play the same flight as the line. When Cloud9 takes a round on stage, staff hit the Cloud9 wave: golden lift for the flyer… and a flash on every phone." *(v3_beyond, new)* | `/overlay?bg=1` in a browser frame → cut to the booth screen during a real wave, phone flashing gold | impact, idea |
| 8 | **How it's built** | "Under the hood: Unity 6 for the game, an ASP.NET Core relay, and plain web pages — no app store, no cloud bill. Built in JetBrains Rider. Junie wrote the relay's integration tests, the CI with Qodana, and the one-day report. JetBrains Air built the flight clip and the phone page in five languages. And on every push, a real touchscreen test plays the phone." *(v3_s8, new)* | Architecture, then five work cards: 3 × Junie, Air, Playwright | tech |
| 9 | **Outro** | "UPDRAFT. Nobody waits. Everybody plays." *(s9, kept)* | Logo, tagline, **Try it now · updraft-relay.onrender.com/judge** | presentation |

v3 (2026-12-20): the phone became two beats, and the online play, stream overlay, Cloud9 wave, phone skill stats
and JetBrains Air arrived after the last cut. Only five lines are new (`v3_*.mp3`), recorded through the ElevenLabs
connector with the same voice as s1–s9 (Christian, `VcxG3gS9LOeusVhjV6fs`, model `eleven_v4`), 702 credits.
With the real voice the cut runs 2:49, so scene 5 is back in.

v4 (2026-12-24): same voice and script, everything seen and heard re-made on v1.0.8 (new art, new sounds): both phones,
the flight, the stills, the sprites and the game cues. The sky-spirits still became a live clip (`solo.mp4`). Fixed: phone
clips and the Cloud9 wave ran seconds ahead of the booth screen, because a clip plays from the start of its enclosing
`Sequence`.

**ElevenLabs video** (LTX-2 Fast, 6 s, 1080p, 727 credits each; `public/footage/el-*.mp4`, laid in with `Stinger`
from `src/kit.tsx`, no logos or real people):
- `el-clouds`: rising through violet and cyan clouds at dusk, under the first second of the hook;
- `el-stage`: a dark esports arena from the crowd, the "broadcast" under the stream overlay (no real event footage);
- `el-gold`: a column of golden light bursting up through clouds, screened over the cut into the Cloud9 wave;
- `el-portal`: flying through a ring of cyan light into a starry sky, screened over the start of the outro.

## Footage list

| Clip | How it's captured |
|---|---|
| `gameplay.mp4` | `UPDRAFT.exe -autopilot -record <dir> -recordSeconds 130` with `node tools/crowd-sim.mjs <room> 6` and two `tools/phone-recorder.mjs` phones (Juno · tail, Rook · storm), encoded with `npx remotion ffmpeg` |
| `phone-tail.mp4`, `phone-storm.mp4` | `tools/phone-recorder.mjs` logs two phones during the same flight; `phone-capture.mjs` replays each log in the phone page's `?replay=1` mode, one screenshot per booth frame (the game's `clock.txt`), so phone and screen line up frame for frame |
| `solo.mp4` | the same recording with no phones in the room, seconds 18-32 (sky spirits play) |
| stills | results and wisp picker are frames of the recording; join, flight card and dashboard come from `capture.mjs` against the same relay; call it is the first frame of the tail phone |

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
- The autopilot picks a random callsign, and TNY / BIG / RGB are secret modes that change the wisp: `phone-recorder.mjs`
  prints `flyer <name>` before take-off, so re-take until it says BOT. Set the sky from the dashboard (Golden Hour).
- **Phones**: `node phone-capture.mjs <phone.json> <clock.txt> <outDir> <pageUrl> 21-33,55-67` captures only the seconds the
  edit uses (the `AT` table in `scenes.tsx`); re-capture if those move.
- **Crisp page captures**: `node capture.mjs <url> <out.png> <w> <h> <scale>` (dashboard, flight card).
- Audio: voice, music and transition SFX from ElevenLabs; in-game cues from `Resources/Audio`.

## To do before the final cut

- If Air or WebStorm end up doing real work, add them to scene 8 (and only then).
- Real booth footage (people + phones), if there's a playtest: even 5 seconds of real hands beats any animation.
- Upload `out/updraft-demo-v4.mp4` to YouTube (public or unlisted-public, as the rules ask) and link it in the submission.
