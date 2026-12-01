"""幕 1 的声音：四声提示 + 前 15 秒 BGM，混成一条 15 秒音轨。

用法: python tools/promo/act1_audio.py
输出: promo/out/act1-audio.wav
"""
import math
import os
import sys
import wave

import numpy as np

SR = 44100
DUR = 15.0
N = int(SR * DUR)
rng = np.random.default_rng(11)
mix = np.zeros((N, 2), dtype=np.float64)


def add(sig, at, gain=1.0, pan=0.0):
    i = int(at * SR)
    if i >= N:
        return
    s = sig[: N - i]
    l = s * (1.0 - max(0.0, pan))
    r = s * (1.0 + min(0.0, pan))
    mix[i:i + len(s), 0] += l * gain
    mix[i:i + len(s), 1] += r * gain


def tone(f, dur, harm=3):
    t = np.arange(int(dur * SR)) / SR
    s = np.sin(2 * np.pi * f * t)
    for h in range(2, harm + 1):
        s += (1 / h) * np.sin(2 * np.pi * f * h * t)
    return s / (np.max(np.abs(s)) + 1e-9)


def rev(sig, spread=0.05, mixv=0.35):
    out = sig.copy()
    for d, g in ((spread, 0.4), (spread * 1.7, 0.28)):
        n = int(d * SR)
        buf = np.zeros(len(sig) + n)
        buf[: len(sig)] = sig
        for i in range(n, len(buf)):
            buf[i] += g * buf[i - n]
        out = out + buf[n:n + len(sig)] * mixv
    return out


def bell(f, dur=1.5, gain=1.0):
    s = tone(f, dur) * np.exp(-np.arange(int(dur * SR)) / SR * 3.0)
    return rev(s) * gain


def pop(f0=780, f1=330, dur=0.14):
    t = np.arange(int(dur * SR)) / SR
    fr = f0 * (f1 / f0) ** (t / dur)
    s = np.sin(2 * np.pi * np.cumsum(fr) / SR) * np.exp(-t * 24)
    return s


def click(dur=0.05, gain=1.0):
    s = rng.normal(0, 1, int(dur * SR))
    s = np.diff(np.concatenate([[0], s]))  # crude high-pass
    s *= np.exp(-np.arange(len(s)) / SR * 130)
    return s * gain


def whoosh(dur=0.9):
    s = np.diff(np.concatenate([[0], rng.normal(0, 1, int(dur * SR))]))
    s *= np.linspace(0, 1, len(s)) ** 1.8
    return s * 0.5


# ── the cues, on the film's beats (120 BPM → 0.5 s grid)
add(pop(), 2.40, 0.5)                      # the island lands
add(bell(1318.5, 1.3, 0.30), 3.10, 0.55)   # notification
add(pop(620, 300, 0.10), 5.60, 0.28)       # second notification
add(whoosh(1.0), 7.90, 0.42)               # the cursor sweeps in
add(bell(987.8, 0.9, 0.20), 11.30, 0.5, -0.2)  # Caps Lock lights
add(pop(300, 780, 0.22), 13.90, 0.3)       # hand-off lift

# ── the music bed: the licensed Mixkit take, trimmed to 15 s and ducked under the cues
bed = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "promo", "public", "audio", "bgm.wav")
with wave.open(bed) as w:
    sr = w.getframerate()
    n = min(w.getnframes(), int(DUR * sr))
    data = np.frombuffer(w.readframes(n), dtype="<i2").astype(np.float64) / 32768
    data = data.reshape(-1, w.getnchannels())
    if w.getnchannels() == 1:
        data = np.repeat(data, 2, axis=1)

# resample to our rate if needed (cheap linear)
if sr != SR:
    idx = np.linspace(0, len(data) - 1, int(len(data) * SR / sr))
    data = np.stack([np.interp(idx, np.arange(len(data)), data[:, c]) for c in range(2)], axis=1)

music = np.zeros((N, 2))
m = data[:N]
music[: len(m)] = m * 0.34

# duck the music a little around the two bells
duck = np.ones(N)
for t0, width in ((3.10, 0.9), (11.30, 0.7)):
    i0, i1 = int(t0 * SR), int((t0 + width) * SR)
    duck[i0:i1] = np.minimum(duck[i0:i1], np.linspace(0.62, 1.0, i1 - i0))
music *= duck[:, None]

out_mix = mix * 0.9 + music
peak = np.max(np.abs(out_mix))
out_mix = out_mix / max(peak, 1e-9) * 0.9
fade = int(0.35 * SR)
out_mix[-fade:] *= np.linspace(1, 0, fade)[:, None]

out = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))),
                   "promo", "out", "act1-audio.wav")
os.makedirs(os.path.dirname(out), exist_ok=True)
pcm = (np.clip(out_mix, -1, 1) * 32767).astype("<i2")
with wave.open(out, "wb") as w:
    w.setnchannels(2)
    w.setsampwidth(2)
    w.setframerate(SR)
    w.writeframes(pcm.tobytes())
print("wrote", out, "peak", round(20 * math.log10(np.max(np.abs(out_mix)) + 1e-9), 1), "dBFS")
