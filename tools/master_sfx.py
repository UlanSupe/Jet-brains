"""Master raw ElevenLabs takes into the game's sound files.

  python tools/master_sfx.py <raw wav dir> [out dir]

Raw takes are <key>-<n>.wav (44.1 kHz mono). PICKS says which take becomes which file and how it is shaped:
soft on the ears (highs rolled off), but still audible on small booth speakers (sub-bass cut, optional warmth).
"""
import sys, wave
from pathlib import Path
import numpy as np

SR = 44100
OUT = Path(__file__).resolve().parent.parent / "Updraft/Assets/Updraft/Resources/Audio"
# file: (take, loudness 0..1, low cut Hz, high roll-off Hz, drive)
PICKS = {
    "ring_1": ("ring-2", .60, 80, 6000, 0),
    "ring_gold": ("ring_gold-2", .70, 80, 6000, 0), "combo_max": ("combo_max-1", .80, 110, 6000, 0),
    "flap_1": ("flap-2", .13, 90, 3000, 0),
    "hit_1": ("hit-2", .70, 45, 4000, 6),
    "zap": ("zap-2", .75, 60, 2200, 0), "thunder": ("thunder-5", .65, 70, 5000, 1),
    "closecall": ("closecall-4", .55, 120, 1800, 0), "layer": ("layer-2", .55, 80, 5000, 0),
    "feather": ("feather-2", .80, 80, 6000, 0), "countdown": ("countdown-2", .60, 80, 6000, 0),
    "go": ("go-3", .85, 80, 6000, 0), "final": ("final-2", .85, 55, 6000, 1), "end": ("end-2", .70, 80, 6000, 0),
    "record": ("record-3", .85, 80, 5000, 0), "summit": ("summit-4", .95, 60, 5000, 0),
    "spawn_tail": ("spawn_tail-2", .45, 90, 4000, 0), "spawn_storm": ("spawn_storm-3", .45, 50, 3000, 3),
    "ui_move": ("ui_move-2", .16, 100, 4000, 0), "ui_confirm": ("ui_confirm-3", .50, 80, 6000, 0),
    "secret": ("secret-3", .75, 80, 6000, 0), "vote_open_1": ("vote_open-1", .70, 80, 6000, 0), "vote_open_2": ("vote_open-2", .70, 80, 6000, 0),
    "jet": ("jet-1", .75, 80, 4000, 0), "twister": ("twister-1", .75, 60, 4000, 0),
    "react": ("react-1", .25, 150, 5000, 0), "wild": ("wild-3", .85, 100, 5000, 0),
}


def shape(x, lo, hi):
    n = len(x) * 2
    f = np.fft.rfftfreq(n, 1 / SR)
    g = 1 / np.sqrt(1 + (lo / np.maximum(f, 1e-6)) ** 6) / np.sqrt(1 + (f / hi) ** 4)
    return np.fft.irfft(np.fft.rfft(x, n) * g, n)[:len(x)]


def loudness(x):
    """Loudest 100 ms after A-weighting: roughly what the ear notices."""
    f = np.fft.rfftfreq(len(x) * 2, 1 / SR)
    a = 12194**2 * f**4 / ((f**2 + 20.6**2) * np.sqrt((f**2 + 107.7**2) * (f**2 + 737.9**2)) * (f**2 + 12194**2)) * 1.2589
    y = np.fft.irfft(np.fft.rfft(x, len(x) * 2) * a)[:len(x)]
    k = int(SR * .1)
    c = np.cumsum(np.r_[0, np.r_[y, np.zeros(k)] ** 2])
    return np.sqrt((c[k:] - c[:-k]).max() / k)


def master(x, level, lo, hi, drive):
    x = shape(x - x.mean(), lo, hi)
    if drive:                                   # harmonics, so a deep thump is heard without a subwoofer
        x = shape(np.tanh(x / abs(x).max() * (1 + drive)), lo, hi)
    loud = np.nonzero(abs(x) > abs(x).max() * .03)[0]
    x = x[max(0, loud[0] - 44):min(len(x), loud[-1] + 2200)]   # starts on the hit
    x[:44] *= np.linspace(0, 1, 44)
    x[-1800:] *= np.linspace(1, 0, min(1800, len(x)))
    x = x * (.24 * level / loudness(x))
    over = abs(x) > .6                          # soft knee, never clips
    x[over] = np.sign(x[over]) * (.6 + .29 * np.tanh((abs(x[over]) - .6) / .29))
    return x


if __name__ == "__main__":
    raw, out = Path(sys.argv[1]), Path(sys.argv[2]) if len(sys.argv) > 2 else OUT
    out.mkdir(parents=True, exist_ok=True)
    for name, (take, *how) in PICKS.items():
        with wave.open(str(raw / f"{take}.wav")) as w:
            assert (w.getframerate(), w.getnchannels(), w.getsampwidth()) == (SR, 1, 2), take
            x = np.frombuffer(w.readframes(w.getnframes()), "<i2") / 32768
        y = master(x, *how)
        assert abs(y).max() < .9 and len(y) > 1800, name
        with wave.open(str(out / f"{name}.wav"), "wb") as w:
            w.setnchannels(1), w.setsampwidth(2), w.setframerate(SR)
            w.writeframes((y * 32767).astype("<i2").tobytes())
    print(len(PICKS), "sounds ->", out)
