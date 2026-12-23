using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Updraft
{
    // Every sound is a file in Resources/Audio named after its key (wav / ogg / mp3): drop one in and it
    // replaces the synth placeholder. Numbered variants (flap_1, flap_2, ...) are picked at random so repeats
    // don't machine-gun. Music: music_base + music_drums (drums swell with altitude), or a single "music".
    // Prompts for every file: docs/SOUND_PROMPTS.md.
    public class Sfx : MonoBehaviour
    {
        // Keys with no file and no synth of their own borrow a related placeholder.
        static readonly Dictionary<string, string> Borrow = new()
        {
            ["ring_gold"] = "ring", ["combo_max"] = "layer", ["closecall"] = "vote", ["thunder"] = "zap",
            ["countdown"] = "tick", ["final"] = "go", ["summit"] = "layer", ["record"] = "go",
            ["ui_move"] = "tick", ["ui_confirm"] = "vote", ["vote_open"] = "vote",
            ["spawn_tail"] = "spawn", ["spawn_storm"] = "spawn", ["jet"] = "layer", ["twister"] = "zap",
            ["react"] = "tick", ["wild"] = "go", ["feather"] = "ring", ["secret"] = "layer",
        };

        readonly Dictionary<string, AudioClip> _synth = new();
        readonly Dictionary<string, List<AudioClip>> _files = new();
        // Pitch belongs to the AudioSource, not the shot: on one shared source every flap bent the rings still ringing.
        readonly AudioSource[] _voices = new AudioSource[8];
        int _voice;
        AudioSource _music, _drums;
        float _intensity;

        void Awake()
        {
            for (var i = 0; i < _voices.Length; i++) _voices[i] = gameObject.AddComponent<AudioSource>();
            foreach (var c in Resources.LoadAll<AudioClip>("Audio"))
            {
                var key = Regex.Replace(c.name.ToLowerInvariant(), @"_\d+$", "");
                if (!_files.TryGetValue(key, out var list)) _files[key] = list = new List<AudioClip>();
                list.Add(c);
                c.LoadAudioData();   // else a browser decodes on first use and that first sound is late
            }
            Debug.Log($"UPDRAFT audio: {_files.Count} sound files ({string.Join(", ", _files.Keys)})");
            _synth["flap"] = Sweep(0.09f, 420, 700, 0.25f, noise: 0.3f);
            _synth["ring"] = Sweep(0.35f, 520, 1250, 0.35f, chime: true);
            _synth["hit"] = Sweep(0.35f, 220, 70, 0.5f, noise: 0.7f);
            _synth["zap"] = Sweep(0.5f, 1800, 90, 0.55f, noise: 0.9f);
            _synth["vote"] = Sweep(0.25f, 660, 990, 0.3f, chime: true);
            _synth["spawn"] = Sweep(0.15f, 300, 600, 0.25f);
            _synth["tick"] = Sweep(0.05f, 1000, 1000, 0.2f);
            _synth["go"] = Sweep(0.6f, 440, 880, 0.4f, chime: true);
            _synth["layer"] = Sweep(0.7f, 330, 990, 0.35f, chime: true);
            _synth["end"] = Sweep(1.2f, 880, 220, 0.4f, chime: true);
            StartMusic();
        }

        AudioClip Clip(string key)
        {
            if (_files.TryGetValue(key, out var list)) return list[Random.Range(0, list.Count)];
            if (_synth.TryGetValue(key, out var c)) return c;
            return Borrow.TryGetValue(key, out var b) ? Clip(b) : null;
        }

        // 0 = attract (pad + arp only), 1 = top of the sky (full drums). Eased so layer changes swell in.
        public void SetIntensity(float v) => _intensity = Mathf.Clamp01(v);

        void Update()
        {
            _drums.volume = Mathf.MoveTowards(_drums.volume, _intensity * 0.42f, Time.unscaledDeltaTime * 0.3f);
            _music.volume = Mathf.MoveTowards(_music.volume, 0.22f + _intensity * 0.1f, Time.unscaledDeltaTime * 0.3f);
        }

        // ---- procedural soundtrack: C - G - Am - F, 112 bpm, 8 bars, two stems started on the same DSP tick ----
        const int Rate = 44100;
        const float Bpm = 112;

        void StartMusic()
        {
            AudioClip music, drums;
            if (_files.TryGetValue("music_base", out var b) && _files.TryGetValue("music_drums", out var d)) { music = b[0]; drums = d[0]; }
            else if (_files.TryGetValue("music", out var m)) { music = m[0]; drums = AudioClip.Create("silence", Rate, 1, Rate, false); }
            else (music, drums) = SynthMusic();
            _music = Loop(music);
            _drums = Loop(drums);
#if UNITY_WEBGL && !UNITY_EDITOR
            _music.Play();   // browser audio: no PlayScheduled; both stems start on the same frame
            _drums.Play();
#else
            var start = AudioSettings.dspTime + 0.2;
            _music.PlayScheduled(start);
            _drums.PlayScheduled(start);
#endif
        }

        static (AudioClip, AudioClip) SynthMusic()
        {
            var beats = 32;
            var n = (int)(beats * 60f / Bpm * Rate);
            var music = new float[n];
            var drums = new float[n];
            int[][] chords = { new[] { 48, 52, 55 }, new[] { 43, 47, 50 }, new[] { 45, 48, 52 }, new[] { 41, 45, 48 } };
            var beatLen = 60f / Bpm;
            var rng = new System.Random(3);
            for (var i = 0; i < n; i++)
            {
                var t = (float)i / Rate;
                var beat = t / beatLen;
                var chord = chords[(int)(beat / 8) % 4];
                var inChord = beat % 8 / 8;
                // pad: soft sines a octave up, slow swell per chord
                float pad = 0;
                foreach (var note in chord) pad += Mathf.Sin(2 * Mathf.PI * Hz(note + 12) * t) + 0.3f * Mathf.Sin(2 * Mathf.PI * Hz(note + 24) * t * 1.003f);
                pad *= 0.06f * Mathf.Min(1, inChord * 6) * (0.75f + 0.25f * Mathf.Cos(inChord * Mathf.PI * 2));
                // arp: 8th-note plucks walking up the chord
                var step = (int)(beat * 2);
                var stepT = (beat * 2 - step) * beatLen / 2;
                var arpNote = chord[step % 3] + 24 + (step / 3 % 2) * 12;
                var arp = Tri(Hz(arpNote) * t) * Mathf.Exp(-stepT * 9) * 0.09f;
                // bass on beats 1 and 3
                var bassT = (beat % 2) * beatLen;
                var bass = Mathf.Sin(2 * Mathf.PI * Hz(chord[0] - 12) * t) * Mathf.Exp(-bassT * 2.2f) * 0.22f;
                music[i] = pad + arp + bass;

                // drums: kick every beat, snare on 2 & 4, hats on the off-beats
                var bt = (beat % 1) * beatLen;
                var kick = Mathf.Sin(2 * Mathf.PI * (45 + 90 * Mathf.Exp(-bt * 30)) * bt) * Mathf.Exp(-bt * 9) * 0.5f;
                var noise = (float)(rng.NextDouble() * 2 - 1);
                var snare = ((int)beat % 2 == 1) ? noise * Mathf.Exp(-bt * 18) * 0.22f : 0;
                var ht = ((beat + 0.5f) % 1) * beatLen;
                var hat = noise * Mathf.Exp(-ht * 60) * 0.07f;
                drums[i] = kick + snare + hat;
            }
            return (Make("music", music), Make("drums", drums));
        }

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioSource Loop(AudioClip clip)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = 0;
            return src;
        }

        static float Hz(int midi) => 440f * Mathf.Pow(2, (midi - 69) / 12f);
        static float Tri(float phase) => 1 - 4 * Mathf.Abs(Mathf.Repeat(phase + 0.25f, 1) - 0.5f);

        // Combo rings climb C D E F G: real notes, topping out a fifth up so x5 stays warm instead of shrill.
        static readonly int[] ComboSteps = { 0, 2, 4, 5, 7 };

        public void PlayCombo(string key, float volume, int combo) =>
            Shoot(key, volume, Mathf.Pow(2, ComboSteps[Mathf.Clamp(combo - 1, 0, ComboSteps.Length - 1)] / 12f));

        public void Play(string key, float volume = 1f, float pitchJitter = 0.05f) =>
            Shoot(key, volume, 1 + Random.Range(-pitchJitter, pitchJitter));

        void Shoot(string key, float volume, float pitch)
        {
            var c = Clip(key);
            if (!c) return;
            var src = _voices[_voice = (_voice + 1) % _voices.Length];   // the oldest voice; it is cut if still sounding
            src.pitch = pitch;
            src.clip = c;
            src.volume = volume;
            src.Play();
        }

        static AudioClip Sweep(float seconds, float f0, float f1, float amp, float noise = 0, bool chime = false)
        {
            var n = (int)(seconds * Rate);
            var data = new float[n];
            var phase = 0f;
            var rng = new System.Random(n);
            for (var i = 0; i < n; i++)
            {
                var t = (float)i / n;
                phase += 2 * Mathf.PI * Mathf.Lerp(f0, f1, t) / Rate;
                var env = Mathf.Min(1, t * 40) * Mathf.Pow(1 - t, chime ? 1.5f : 3f);
                var tone = Mathf.Sin(phase) + (chime ? 0.4f * Mathf.Sin(phase * 2.01f) : 0);
                var hiss = (float)(rng.NextDouble() * 2 - 1);
                data[i] = amp * env * Mathf.Lerp(tone, hiss, noise);
            }
            return Make("sfx", data);
        }
    }
}
