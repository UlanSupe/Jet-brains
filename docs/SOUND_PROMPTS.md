# UPDRAFT — sound & music prompts

Every sound in the game is a file in `Updraft/Assets/Updraft/Resources/Audio/` named after its **key**
(`flap.wav`, `ring.ogg`, `music_base.ogg` …). Drop a file in and it replaces the synth placeholder; no code change.
Numbered variants (`flap_1.wav`, `flap_2.wav`, `flap_3.wav`) are picked at random, which matters for anything
that repeats. Keys without a file fall back to a related placeholder, so you can replace them one at a time.

## Sound identity (read this first)

The picture is a glowing wisp climbing a cyan → violet → gold sky; the UI is frosted glass. So the sound is
**airy, glassy and bright**: wind, chimes, bells, soft synths. Storm sounds are the only dark, low, grumpy ones.
Play is "mischievous", never scary or painful.

Write every prompt with these in mind (they are already in the prompts below):

- **It plays at a loud booth.** People talk at 75–85 dB, and booth speakers are small. Put the energy in the
  1–5 kHz range, use short attacks, and don't lean on sub-bass or long reverb tails, which turn to mud.
- **Everything is in C major.** The music is in C, so a pitched SFX on C / E / G never clashes. The ring chime
  is pitched up ~2 semitones per combo step in code, so it must be **one clear note**.
- **How often it plays decides how loud and how interesting it can be.** `flap` plays 2–3 times a second, so
  it must be the quietest and plainest sound in the game. `summit` plays maybe twice a day, so it can be huge.

## Recommended tools

- **SFX:** ElevenLabs *Sound Effects* (text → SFX, set the duration explicitly) or Stable Audio. Generate 4 takes
  per prompt and keep the best. Freesound.org (filter by CC0) is a good source for crowd cheers and wind beds.
- **Music:** Suno, Udio, ElevenLabs *Music* or Stable Audio. Ask for an instrumental with no vocals.
- **Stem split** (for the altitude-reactive drums): the generator's own stem export, or the free Ultimate Vocal
  Remover / Demucs (`demucs --two-stems=drums track.wav`).
- **Cleanup:** Audacity (free). Trim the silence at the start (the sound must hit on frame 1), fade the last 20 ms,
  normalise, export.
- **Licence:** the repo is public, so use a plan or source whose terms allow commercial and public use of the
  output, and note the source in the README credits. Never write "in the style of <artist>" in a prompt.

## File spec

| | SFX | Music |
|---|---|---|
| Format | WAV 16-bit or OGG, 44.1/48 kHz | OGG (or WAV), 44.1/48 kHz |
| Channels | mono (the importer forces mono anyway) | stereo |
| Level | peaks at −1 dBFS; frequent sounds quieter (see "volume" column) | about −16 LUFS integrated |
| Edges | no silence before the hit; 20 ms fade-out | cut on a bar line so it loops seamlessly |

## Music

The game layers two stems that start on the same tick: `music_base` plays all the time, and `music_drums`
fades in as the flyer climbs (silent on the attract screen, full at Cloud Nine). Both files **must be the same
length and tempo**, which is what you get by splitting one track into stems. If you'd rather not split, a single
`music.ogg` also works (no altitude swell).

| File | What it is |
|---|---|
| `music_base.ogg` | the track **without** drums: pads, bass, arps, melody |
| `music_drums.ogg` | **only** drums and percussion from the same track |
| `music.ogg` | (alternative) the full track as one file |

**Main prompt (recommended, "sky pop"):**
> Uplifting airy electronic instrumental for an arcade game about flying up through the sky. 112 BPM, C major.
> Bright plucked synth arpeggios, warm wide pads, glassy bell melody, soft round bass, crisp light drums with
> claps, shakers and open hi-hats. Feeling of rising, wonder and friendly competition, festival energy but not
> aggressive. No vocals. 16 bars, loopable, ends exactly where it began.

**Alternative ("cinematic synthwave", more epic):**
> Soaring cinematic synthwave instrumental, 112 BPM, C major. Gated reverb drums, pulsing octave bass,
> shimmering arpeggios, big warm pads and a heroic lead melody that climbs higher each phrase. Bright, hopeful,
> night sky turning to sunrise. No vocals. 16 bars, seamless loop.

Add to either one if the tool takes negatives: *no vocals, no spoken words, no heavy distortion, no dubstep drop,
no lo-fi vinyl crackle, no long fade-in*.

How to make a seamless loop: generate 1–2 minutes, find 8 or 16 bars where the start and end chords match,
cut both ends exactly on the downbeat (at 112 BPM one bar = 2.143 s), and listen to the joint in Audacity with
*Loop play*. Cut the drum stem at **the same sample positions** as the base.

## Sound effects

"Volume" is how loud it should sit relative to the others (100% = the loudest moments). "Takes" = how many
numbered variants are worth making.

### Flying

| Key | When it plays | Length | Volume | Takes | Prompt |
|---|---|---|---|---|---|
| `flap` | every wing tap, 2–3× a second | 0.12–0.2 s | 30% | 3–4 | *Single soft feathery wing flap, quick airy swish of a small magical bird, close and dry, no reverb, very short, gentle.* |
| `ring` | flying through a thermal ring; pitched up each combo step | 0.4–0.7 s | 70% | 1 | *Bright magical pickup chime: one clear glassy bell note on C with a soft upward shimmer and a light airy whoosh, clean short sparkly tail, arcade collectible.* |
| `ring_gold` | golden ring (double points) | 0.6–1 s | 80% | 1 | *Rich golden magical pickup: two quick rising bell notes C then G with a sparkling harp glissando on top, warm and rewarding, arcade bonus.* |
| `combo_max` | hitting the x5 combo (with slow-mo) | 1–1.5 s | 85% | 1 | *Triumphant short arcade power-up sting: fast rising synth arpeggio into a bright shimmering major chord hit with sparkles, energetic, C major, clean ending.* |
| `closecall` | skimming past a storm cloud or bolt (with slow-mo) | 0.4–0.6 s | 70% | 2 | *Fast close whoosh pass-by with a tense electric crackle, ending on a quick bright "ding", near miss, adrenaline, arcade.* |
| `layer` | entering a new sky layer (up to 8 per run) | 1–1.5 s | 60% | 1 | *Ethereal ascending whoosh transition with a soft choir-like pad swell and a single chime on top, rising to a new altitude, wonder, airy.* |
| `feather` | finding today's hidden Golden Feather (with slow-mo) | 1.5–2 s | 90% | 1 | *Magical secret discovery: shimmering harp glissando, soft choir "ooh" and twinkling bells, mysterious for a moment then joyful, treasure found.* |

### Storm

| Key | When it plays | Length | Volume | Takes | Prompt |
|---|---|---|---|---|---|
| `hit` | flying into a storm cloud or a twister | 0.4–0.6 s | 75% | 2 | *Soft cartoon thump into a fluffy grumpy storm cloud: muffled puff with a short low rumble and a little dizzy wobble, playful, not painful.* |
| `zap` | lightning hits the flyer | 0.5–0.8 s | 90% | 2 | *Sharp cartoony electric zap: bright lightning snap with sizzling sparks and a short low thunder tail, arcade, punchy but not harsh.* |
| `thunder` | a telegraphed bolt strikes nearby and misses | 1–2 s | 45% | 2 | *Mid-distance rolling thunder rumble after a lightning strike, airy, natural decay, with some mid-range crackle so it reads on small speakers.* |

### Run flow

| Key | When it plays | Length | Volume | Takes | Prompt |
|---|---|---|---|---|---|
| `countdown` | 3, 2, 1 | 0.15–0.25 s | 60% | 1 | *Clean digital countdown beep, single mid-high tone, game-show start timer, crisp, very short.* |
| `go` | "GO!" (also the end of the countdown) | 0.6–1 s | 85% | 1 | *Launch signal: a higher start beep followed by a powerful upward whoosh, arcade race start, energetic.* |
| `final` | FINAL GUST, the last 10 seconds | 1.5–2 s | 90% | 1 | *Urgent arcade final-countdown sting: rising synth riser with a short horn blast, "last chance" energy, tense and exciting, no voice.* |
| `end` | flight over, results screen | 1.5–2.5 s | 70% | 1 | *Gentle "flight complete" jingle: soft bell melody that dips and then resolves on a warm C major chord, satisfying, short.* |
| `record` | new #1 of the day | 2–3 s | 90% | 1 | *New high score celebration: bright short fanfare with a cymbal crash, sparkling chimes and a small cheer, victorious arcade.* |
| `summit` | reaching Cloud Nine (with slow-mo) — the biggest moment | 2.5–4 s | 100% | 1 | *Epic triumphant fanfare for reaching the top of the sky: soaring synth-brass chord, choir "ahh", cascading glitter bells and a big cymbal swell, heavenly and celebratory, sparkling tail.* |

### Crowd (phones)

| Key | When it plays | Length | Volume | Takes | Prompt |
|---|---|---|---|---|---|
| `vote_open` | a Crowd Call vote appears | 0.6–1 s | 75% | 1 | *Attention-grabbing "vote now" cue: playful ascending three-note marimba and bell ping, game show, friendly.* |
| `spawn_tail` | a Tailwind phone opens a thermal | 0.3–0.5 s | 45% | 2 | *Soft upward breeze whoosh with a light sparkle, a friendly gust of warm wind, airy, short.* |
| `spawn_storm` | a Storm phone brews a cloud | 0.4–0.6 s | 45% | 2 | *Low mischievous puff of a storm cloud forming: dark whoosh with a little grumbling rumble, playful villain, short.* |
| `jet` | a Tailwind hero calls a Jet Stream | 1.5–2 s | 85% | 1 | *Powerful golden jet stream: rushing wind with magical shimmer, rising whoosh and a sparkling harp sweep, heroic power-up.* |
| `twister` | a Storm hero unleashes a Twister | 1.5–2.5 s | 85% | 1 | *Cartoon tornado spinning up: swirling howling wind vortex with debris rattle and a mischievous low rumble, playful villain.* |
| `react` | an emoji reaction floats up (frequent) | 0.1–0.2 s | 30% | 3 | *Tiny cute bubble pop, soft and light, like an emoji popping up, very short.* |
| `wild` | THE CROWD GOES WILD (8 reactions in 3 s) | 2–3 s | 90% | 1 | *Excited arena crowd cheer and applause burst with whistles, short and energetic, esports event, no clear words.* |

### Menus and secrets

| Key | When it plays | Length | Volume | Takes | Prompt |
|---|---|---|---|---|---|
| `ui_move` | changing a letter or a wisp colour | 0.04–0.08 s | 35% | 2 | *Tiny soft glassy UI tick, minimal menu navigation click, very short.* |
| `ui_confirm` | callsign entered, wisp step opens | 0.2–0.4 s | 60% | 1 | *Pleasant UI confirm: two quick rising soft bell tones, friendly, glassy, menu select.* |
| `secret` | a secret callsign (BIG / TNY / RGB) unlocks | 0.8–1.2 s | 80% | 1 | *Playful "cheat code unlocked" jingle: quirky retro chiptune arpeggio going up, ending in a cartoon boing, funny and surprising.* |

## Checklist

1. Make the 5 that are heard most first: `flap`, `ring`, `hit`, `go`, `music_base` + `music_drums`.
2. Drop the files into `Resources/Audio/` and press Play: the game picks them up by name.
3. Listen next to a laptop speaker with crowd noise playing (any "crowd ambience" video). If `flap` is noticeable,
   it's too loud; if `ring` gets lost, it needs more 2–4 kHz.
4. Rebuild (`Updraft → Build Windows Player` / `Build WebGL`).
