# UPDRAFT — sound & music prompts

Every sound in the game is a file in `Updraft/Assets/Updraft/Resources/Audio/` named after its **key**
(`flap.wav`, `ring.ogg`, `music_base.ogg` …). Drop a file in and it replaces the synth placeholder; no code change.
Numbered variants (`flap_1.wav`, `flap_2.wav`, `flap_3.wav`) are picked at random, which matters for anything
that repeats. Keys without a file fall back to a related placeholder, so you can replace them one at a time.

## Sound identity (read this first)

The picture is a glowing wisp climbing a cyan → violet → gold sky; the UI is frosted glass. So the sound is
**airy, warm and round**: wind, marimba, kalimba, vibraphone, soft brass. No beeps and nothing shrill: the first,
glassy set was heard as squeaking and was replaced in December 2026. Storm sounds are the only dark, low, grumpy ones.
Play is "mischievous", never scary or painful.

Write every prompt with these in mind (they are already in the prompts below):

- **It plays at a loud booth.** People talk at 75–85 dB, and booth speakers are small. Put the energy in the
  250 Hz–2 kHz range (above that it turns into a squeak), use short attacks, and don't lean on sub-bass or long reverb tails, which turn to mud.
- **Everything is in C major.** The music is in C, so a pitched SFX on C / E / G never clashes. The ring note
  climbs C D E F G with the combo in code, so it must be **one clear note**.
- **How often it plays decides how loud and how interesting it can be.** `flap` plays 2–3 times a second, so
  it must be the quietest and plainest sound in the game. `summit` plays maybe twice a day, so it can be huge.

## Recommended tools

- **SFX:** ElevenLabs *Sound Effects* (text → SFX, set the duration explicitly) or Stable Audio. Generate 4 takes
  per prompt and keep the best. Freesound.org (filter by CC0) is a good source for crowd cheers and wind beds.
- **Music:** Suno, Udio, ElevenLabs *Music* or Stable Audio. Ask for an instrumental with no vocals.
- **Stem split** (for the altitude-reactive drums): the generator's own stem export, or the free Ultimate Vocal
  Remover / Demucs (`demucs --two-stems=drums track.wav`).
- **Current set:** ElevenLabs Sound Effects v3 (`eleven_text_to_sound_v3`, prompt influence 0.6–0.7), the prompts
  below, 2–4 takes each. `tools/master_sfx.py` holds the chosen takes, loudness and tone shaping.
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
| `flap` | every wing tap, 2–3× a second | 0.12–0.2 s | 30% | 3–4 | *One single soft feathery wing flap, quick gentle whoof of air from a small fluffy bird, close, dry, very short, quiet* |
| `ring` | flying through a thermal ring; pitched up each combo step | 0.4–0.7 s | 70% | 1 | *Single warm marimba and kalimba pickup note, middle C, mellow and round, soft airy tail, cozy game collectible, one note only, not shrill, no beep* |
| `ring_gold` | golden ring (double points) | 0.6–1 s | 80% | 1 | *Warm golden bonus pickup: two quick rising kalimba and soft vibraphone notes, C then G, with a gentle harp shimmer, cozy and rewarding game sound, mellow, not shrill* |
| `combo_max` | hitting the x5 combo (with slow-mo) | 1–1.5 s | 85% | 1 | *Short triumphant power-up: quick rising marimba and warm synth arpeggio in C major landing on a full soft chord, joyful, game combo, warm, not shrill* |
| `closecall` | skimming past a storm cloud or bolt (with slow-mo) | 0.4–0.6 s | 70% | 2 | *Fast airy whoosh passing very close, soft wind swish with a small low sparkle at the end, near miss, game sound, smooth, not shrill* |
| `layer` | entering a new sky layer (up to 8 per run) | 1–1.5 s | 60% | 1 | *Gentle rising whoosh through clouds with a warm choir pad swell and one soft vibraphone note, reaching a new altitude, dreamy, C major* |
| `feather` | finding today's hidden Golden Feather (with slow-mo) | 1.5–2 s | 90% | 1 | *Magical treasure found: flowing harp glissando, warm soft choir ooh and mellow celesta notes, C major, wonder and joy, game secret, not shrill* |

### Storm

| Key | When it plays | Length | Volume | Takes | Prompt |
|---|---|---|---|---|---|
| `hit` | flying into a storm cloud or a twister | 0.4–0.6 s | 75% | 2 | *Soft cartoon thump into a big fluffy pillow cloud, muffled poof with a short low wobble, playful, not painful, game hit sound* |
| `zap` | lightning hits the flyer | 0.5–0.8 s | 90% | 2 | *Cartoon electric zap, punchy warm low-mid buzz with a soft crackle and short thunder thud, playful arcade shock, not harsh, no piercing highs* |
| `thunder` | a telegraphed bolt strikes nearby and misses | 1–2 s | 45% | 2 | *Realistic thunderclap: a clear cracking boom close by, then a long rolling rumble fading away across the sky, natural outdoor recording, full mid range* |

### Run flow

| Key | When it plays | Length | Volume | Takes | Prompt |
|---|---|---|---|---|---|
| `countdown` | 3, 2, 1 | 0.15–0.25 s | 60% | 1 | *Single warm wooden marimba hit, low G, round and soft, countdown tick for a friendly game show, one note, very short, no beep* |
| `go` | "GO!" (also the end of the countdown) | 0.6–1 s | 85% | 1 | *Launch! Warm marimba chord in C major together with a powerful upward wind whoosh, take-off, energetic and friendly, game start* |
| `final` | FINAL GUST, the last 10 seconds | 1.5–2 s | 90% | 1 | *Last ten seconds sting: deep drum hits and a warm rising brass swell, exciting final push in a friendly arcade game, no siren, no beeps, no voice* |
| `end` | flight over, results screen | 1.5–2.5 s | 70% | 1 | *Gentle flight complete jingle: soft vibraphone and kalimba melody of four notes that settles on a warm C major chord, satisfying, cozy game* |
| `record` | new #1 of the day | 2–3 s | 90% | 1 | *New high score fanfare: short warm brass and marimba flourish in C major with a soft cymbal and a small happy crowd cheer, celebratory game sound* |
| `summit` | reaching Cloud Nine (with slow-mo) — the biggest moment | 2.5–4 s | 100% | 1 | *Epic fanfare for reaching the top of the sky: soaring warm brass chord in C major, choir ahh, harp cascade and a big soft cymbal swell, heavenly and triumphant* |

### Crowd (phones)

| Key | When it plays | Length | Volume | Takes | Prompt |
|---|---|---|---|---|---|
| `vote_open` | a Crowd Call vote appears | 0.6–1 s | 75% | 1 | *Vote now cue: playful rising three-note marimba phrase C E G, warm wooden game show sound, friendly, mellow, no beep* |
| `spawn_tail` | a Tailwind phone opens a thermal | 0.3–0.5 s | 45% | 2 | *Soft warm breeze puff rising upward, short friendly gust of wind, airy low-mid whoosh, gentle, subtle, no chime* |
| `spawn_storm` | a Storm phone brews a cloud | 0.4–0.6 s | 45% | 2 | *Small grumpy storm cloud popping into existence: dark soft poof with a short low grumble, playful villain, cartoon game sound* |
| `jet` | a Tailwind hero calls a Jet Stream | 1.5–2 s | 85% | 1 | *Powerful warm jet stream: big rushing wind whoosh rising upward with a soft harp sweep, heroic power-up, full and smooth, not shrill* |
| `twister` | a Storm hero unleashes a Twister | 1.5–2.5 s | 85% | 1 | *Cartoon tornado spinning up: swirling low wind vortex with a mischievous rumble, playful villain, deep and round, no whistle* |
| `react` | an emoji reaction floats up (frequent) | 0.1–0.2 s | 30% | 3 | *One tiny cute round bubble pop, soft and low, very short, dry* |
| `wild` | THE CROWD GOES WILD (8 reactions in 3 s) | 2–3 s | 90% | 1 | *Happy arena crowd cheer and applause burst, warm and full, esports event, no whistles, no clear words* |

### Menus and secrets

| Key | When it plays | Length | Volume | Takes | Prompt |
|---|---|---|---|---|---|
| `ui_move` | changing a letter or a wisp colour | 0.04–0.08 s | 35% | 2 | *Tiny soft bubble pop, menu navigation tick, muted wooden tap, very short, warm and quiet, no beep* |
| `ui_confirm` | callsign entered, wisp step opens | 0.2–0.4 s | 60% | 1 | *Pleasant menu confirm: two quick rising soft marimba notes, E then G, warm and friendly, mellow, no beep* |
| `secret` | a secret callsign (BIG / TNY / RGB) unlocks | 0.8–1.2 s | 80% | 1 | *Playful secret unlocked jingle: quirky rising xylophone and pizzicato run ending in a soft cartoon boing, funny and warm, game sound* |

## Checklist

1. Make the 5 that are heard most first: `flap`, `ring`, `hit`, `go`, `music_base` + `music_drums`.
2. Drop the files into `Resources/Audio/` and press Play: the game picks them up by name.
3. Listen next to a laptop speaker with crowd noise playing (any "crowd ambience" video). If `flap` is noticeable,
   it's too loud; if `ring` gets lost, raise its loudness in `tools/master_sfx.py`.
4. Rebuild (`Updraft → Build Windows Player` / `Build WebGL`).
