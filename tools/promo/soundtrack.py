"""The 30-second promo soundtrack: an original royalty-free cue in a modern light-electronic
style (96 BPM, C minor), with sound effects placed exactly on the film's beats.

Writes artifacts/film/soundtrack.wav (stereo, 44.1 kHz, 30 s).
"""
import math
import os
import sys
import wave

import numpy as np

SR = 44100
DUR = 30.0
N = int(SR * DUR)
MOOD = (sys.argv[1] if len(sys.argv) > 1 else "pop").lower()
BPM = {"lofi": 84.0, "bright": 120.0}.get(MOOD, 96.0)
BEAT = 60.0 / BPM          # 0.625 s
BAR = 4 * BEAT             # 2.5 s

rng = np.random.default_rng(7)
mix = np.zeros((N, 2), dtype=np.float64)


def add(sig, at, gain=1.0, pan=0.0):
    """Mix a mono (or stereo) signal into the bed at time `at` seconds."""
    i = int(at * SR)
    if i >= N:
        return
    s = sig[: N - i]
    if s.ndim == 1:
        l = s * (1.0 - max(0.0, pan))
        r = s * (1.0 + min(0.0, pan))
        mix[i:i + len(s), 0] += l * gain
        mix[i:i + len(s), 1] += r * gain
    else:
        mix[i:i + len(s)] += s[: len(s)] * gain


def env(n, a=0.005, d=0.12, s=0.0, r=0.05, sus=None):
    """Simple ADSR over n samples (a/d/r in seconds)."""
    a_n, d_n, r_n = int(a * SR), int(d * SR), int(r * SR)
    a_n = max(1, a_n)
    total = n
    e = np.zeros(total)
    seg = min(a_n, total)
    e[:seg] = np.linspace(0, 1, seg, endpoint=False)
    d_end = min(seg + d_n, total)
    if d_end > seg:
        e[seg:d_end] = np.linspace(1, s, d_end - seg, endpoint=False)
    if d_end < total:
        e[d_end:] = s
    if r_n > 0 and total > r_n:
        e[-r_n:] *= np.linspace(1, 0, r_n)
    return e


def tone(freq, dur, kind="sine", detune=0.0, harmonics=1):
    t = np.arange(int(dur * SR)) / SR
    if kind == "sine":
        s = np.sin(2 * np.pi * freq * t)
    elif kind == "tri":
        s = 2 * np.abs(2 * ((t * freq) % 1) - 1) - 1
    elif kind == "saw":
        s = 2 * ((t * freq) % 1) - 1
        if detune:
            s = 0.5 * (s + (2 * ((t * freq * (1 + detune)) % 1) - 1))
    else:
        s = np.sin(2 * np.pi * freq * t)
    for h in range(2, harmonics + 1):
        s += (1.0 / h) * np.sin(2 * np.pi * freq * h * t)
    return s / np.max(np.abs(s) + 1e-9)


def lowpass(sig, cutoff):
    """One-pole low pass; cutoff in Hz."""
    a = math.exp(-2 * math.pi * cutoff / SR)
    out = np.empty_like(sig)
    y = 0.0
    for i in range(len(sig)):
        y = (1 - a) * sig[i] + a * y
        out[i] = y
    return out


def reverb(sig, spread=0.06, mixv=0.28):
    """Cheap reverb: a few feedback combs, panned apart."""
    out = sig.copy()
    for delay_s, g, pan in ((spread, 0.42, -0.6), (spread * 1.7, 0.32, 0.6), (spread * 2.9, 0.22, 0.2)):
        d = int(delay_s * SR)
        buf = np.zeros(len(sig) + d)
        buf[: len(sig)] = sig
        for i in range(d, len(buf)):
            buf[i] += g * buf[i - d]
        wet = buf[d:d + len(sig)] * mixv
        if pan < 0:
            out = out + wet * abs(pan)
        else:
            out = out + wet * pan
    return out


# ---------------------------------------------------------------- harmony

# i - VI - III - VII in C minor: Cm, Ab, Eb, Bb (roots 130.81, 103.83, 155.56, 116.54)
ROOTS = [130.81, 103.83, 155.56, 116.54]
SHAPES = [(0, 3, 7), (0, 4, 7), (0, 4, 7), (0, 4, 7)]   # minor, major, major, major
BARS = 12

progress = [0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3]

# ---- pad: soft detuned saws, filtered, long attack
for bar in range(BARS):
    t0 = bar * BAR
    deg = progress[bar]
    root = ROOTS[deg]
    for k, semi in enumerate(SHAPES[deg]):
        f = root * (2 ** (semi / 12))
        for octv, gg in ((1, 0.10), (2, 0.05)):
            s = tone(f * octv, BAR, "saw", detune=0.004, harmonics=3)
            s = lowpass(s, 900 + 40 * bar)
            s *= env(len(s), a=0.25, d=0.4, s=0.75, r=0.5)
            add(s, t0, gain=gg, pan=(-0.25 if k % 2 else 0.25))

# ---- arpeggio: 16ths from bar 2 to bar 10, plucky, drifting pan
for bar in range(1, 11):
    deg = progress[bar]
    root = ROOTS[deg]
    notes = [0, 2, 1, 2, 0, 2, 1, 2]
    for step in range(16):
        semi = SHAPES[deg][notes[step % len(notes)] % 3]
        f = root * (4 if MOOD == "bright" else 2) * (2 ** (semi / 12)) * (2 if step % 8 >= 4 else 1)
        dur = BEAT / 4 * 0.9
        s = tone(f, dur, "tri", harmonics=4)
        s *= env(len(s), a=0.004, d=0.09, s=0.0, r=0.02)
        vel = 0.05 + 0.02 * (1 if step % 4 == 0 else 0)
        add(s, bar * BAR + step * BEAT / 4, gain=vel, pan=0.35 if step % 2 else -0.35)

# ---- bass: root on the beat, an octave down
for bar in range(1, 11):
    root = ROOTS[progress[bar]] / 2
    for b in (0, 2):
        dur = BEAT * 0.9
        s = tone(root, dur, "sine", harmonics=2)
        s = lowpass(s, 400)
        s *= env(len(s), a=0.01, d=0.2, s=0.55, r=0.12)
        add(s, bar * BAR + b * BEAT, gain=0.22)

# ---- drums: kick 4-on-floor, hats offbeat, clap on 2 and 4
def kick():
    dur = 0.32
    t = np.arange(int(dur * SR)) / SR
    f = 150 * np.exp(-t * 26) + 46
    s = np.sin(2 * np.pi * np.cumsum(f) / SR)
    s *= np.exp(-t * 9)
    return s


def hat(open_=False):
    dur = 0.09 if not open_ else 0.22
    s = rng.normal(0, 1, int(dur * SR))
    s = s - lowpass(s, 6000)
    s *= np.exp(-np.arange(len(s)) / SR * (60 if not open_ else 18))
    return s * 0.5


def clap():
    dur = 0.16
    s = rng.normal(0, 1, int(dur * SR))
    s = lowpass(s, 3200)
    s *= np.exp(-np.arange(len(s)) / SR * 34)
    return s * 0.55


K = kick()
kick_gain = 0.34 if MOOD == "lofi" else 0.55
hat_gain = 0.20 if MOOD == "bright" else 0.09 if MOOD == "lofi" else 0.16
clap_from = 6 if MOOD == "lofi" else 4
for bar in range(1, 11):
    for b in range(4):
        add(K, bar * BAR + b * BEAT, gain=0.55 if b % 2 == 0 else kick_gain)
    for b in (0.5, 1.5, 2.5, 3.5):
        add(hat(), bar * BAR + b * BEAT, gain=hat_gain, pan=0.3)
    if bar >= clap_from:
        add(clap(), bar * BAR + BEAT, gain=0.22 if MOOD == "lofi" else 0.3)
        add(clap(), bar * BAR + 3 * BEAT, gain=0.22 if MOOD == "lofi" else 0.3)

if MOOD == "lofi":
    hiss = rng.normal(0, 1, N)
    hiss = lowpass(hiss, 900)
    hiss *= np.linspace(0, 1, N) * 0.012
    mix[:, 0] += hiss
    mix[:, 1] += hiss * 0.9

# ---- riser into the title, then silence for the card
rise = rng.normal(0, 1, int(3.0 * SR))
rise = rise - lowpass(rise, 2500 + 3000)
rise *= np.linspace(0, 1, len(rise)) ** 2
add(rise, 22.4, gain=0.16)

# ---------------------------------------------------------------- sound effects


def bell(freq, dur=1.2, gain=1.0):
    s = tone(freq, dur, "sine", harmonics=3)
    s *= np.exp(-np.arange(len(s)) / SR * 3.2)
    s = reverb(s, mixv=0.35)
    return s * gain


def pop(f0=760, f1=330, dur=0.12):
    t = np.arange(int(dur * SR)) / SR
    f = f0 * (f1 / f0) ** (t / dur)
    s = np.sin(2 * np.pi * np.cumsum(f) / SR)
    s *= np.exp(-t * 26)
    return s


def click(dur=0.05, gain=1.0):
    s = rng.normal(0, 1, int(dur * SR))
    s = lowpass(s, 2600)
    s *= np.exp(-np.arange(len(s)) / SR * 120)
    return s * gain


def whoosh(dur=0.7, up=True):
    s = rng.normal(0, 1, int(dur * SR))
    s = s - lowpass(s, 1200)
    e = np.linspace(0, 1, len(s)) if up else np.linspace(1, 0, len(s))
    s *= e ** 1.6
    return s * 0.5


def paper(dur=0.5):
    out = np.zeros(int(dur * SR))
    for _ in range(14):
        at = rng.uniform(0, dur * 0.85)
        c = click(0.035, gain=rng.uniform(0.15, 0.4))
        i = int(at * SR)
        out[i:i + len(c)] += c[: len(out) - i]
    return lowpass(out, 5200)

# the beats, as the film has them
add(bell(1318.5, 1.4, 0.30), 2.35, pan=0.1)          # notification ding
add(pop(), 3.02, gain=0.34)                          # the island opens
for t in (3.9, 5.4, 8.6, 11.6):                      # tab switches
    add(click(0.05, 0.22), t, pan=-0.15)
add(whoosh(0.8), 8.35, gain=0.16)                    # into the clipboard beat
add(paper(), 9.95, gain=0.5)                         # the sheet rises
add(pop(520, 240, 0.1), 11.62, gain=0.26)             # meeting starts
add(bell(987.8, 0.8, 0.18), 12.1, pan=-0.2)          # "recording" cue
for t in (15.0, 16.2, 17.4):                         # progress ticks
    add(click(0.04, 0.24), t, pan=0.2)
add(whoosh(0.6, up=True), 18.3, gain=0.14)           # theme switch
add(whoosh(0.5), 21.0, gain=0.12)
add(whoosh(0.9, up=False), 25.2, gain=0.2)           # into the title card
add(bell(523.25, 1.6, 0.20), 26.45, pan=-0.1)        # logo chime, C
add(bell(783.99, 1.6, 0.16), 26.62, pan=0.1)         # G
add(bell(1046.5, 1.8, 0.14), 26.82)                  # C
add(pop(300, 900, 0.25), 29.4, gain=0.18)            # a soft lift on the last frame

# ---------------------------------------------------------------- master

# gentle bus compression + fade at the very end
peak = np.max(np.abs(mix))
mix = mix / max(peak, 1e-9) * 0.89
fade_n = int(0.6 * SR)
mix[-fade_n:] *= np.linspace(1, 0, fade_n)[:, None]
head_n = int(0.05 * SR)
mix[:head_n] *= np.linspace(0, 1, head_n)[:, None]

name = {"lofi": "soundtrack-lofi.wav", "bright": "soundtrack-bright.wav"}.get(MOOD, "soundtrack.wav")
out = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "artifacts", "film", name)
os.makedirs(os.path.dirname(out), exist_ok=True)
pcm = (np.clip(mix, -1, 1) * 32767).astype("<i2")
with wave.open(out, "wb") as w:
    w.setnchannels(2)
    w.setsampwidth(2)
    w.setframerate(SR)
    w.writeframes(pcm.tobytes())
rms = 20 * math.log10(np.sqrt(np.mean(mix ** 2)) + 1e-9)
print(f"wrote {out}  peak={20*math.log10(np.max(np.abs(mix))+1e-9):.1f} dBFS  rms={rms:.1f} dBFS")
