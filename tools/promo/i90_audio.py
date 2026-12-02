"""岛记 90 秒终版音轨：键盘跟随打字、事件音与光标点击对齐、木琴提示音。"""
import math
import os
import wave

import numpy as np

SR = 44100
DUR = 90.0
N = int(SR * DUR)
mix = np.zeros((N, 2))
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))


def add(sig, at, g=1.0):
    i = int(at * SR)
    if i >= N:
        return
    s = sig[: N - i]
    mix[i:i + len(s), 0] += s * g
    mix[i:i + len(s), 1] += s * g


def lp(sig, cut):
    a = math.exp(-2 * math.pi * cut / SR)
    out = np.empty_like(sig)
    y = 0.0
    for i in range(len(sig)):
        y = (1 - a) * sig[i] + a * y
        out[i] = y
    return out


def tone(f, d, h=2):
    t = np.arange(int(d * SR)) / SR
    s = np.sin(2 * np.pi * f * t)
    for k in range(2, h + 1):
        s += (1 / k) * np.sin(2 * np.pi * f * k * t)
    return s / (np.max(np.abs(s)) + 1e-9)


def bell(f, d=1.1, g=1.0):
    return lp(tone(f, d, 2) * np.exp(-np.arange(int(d * SR)) / SR * 5.0), 4200) * g


def click(d=0.05, g=1.0, bright=1.0):
    r = np.random.default_rng(9 + int(bright * 100))
    s = r.normal(0, 1, int(d * SR))
    s = lp(s, 2500 * bright)
    t = np.arange(len(s)) / SR
    s *= np.exp(-t * 60) * np.minimum(1, t / 0.005)
    return s * g


def whoosh(d=0.6):
    r = np.random.default_rng(11)
    s = r.normal(0, 1, int(d * SR))
    s = lp(s, 1400) - lp(s, 380)
    e = np.linspace(0, 1, len(s))
    return s * e ** 1.6 * 0.4


def type_burst(start, seconds, seed, gain=0.15, cps=14):
    r = np.random.default_rng(seed)
    t = 0.0
    while t < seconds:
        gap = 1.0 / cps * r.uniform(0.78, 1.22)
        sig = click(0.04, 1.0, r.uniform(0.8, 1.2))
        add(sig, start + t, gain * r.uniform(0.7, 1.0))
        t += gap
        if r.random() < 0.04:
            t += 0.16


type_burst(0.4, 5.4, 1)
type_burst(9.2, 4.2, 2)
type_burst(33.6, 3.4, 3, gain=0.12)

clicks = [8.4, 16.6, 21.0, 25.2, 27.6, 31.2, 40.0, 41.6, 47.2, 48.2, 54.2, 62.6, 69.4]
for c in clicks:
    add(click(0.05, 0.45), c, 0.4)

add(bell(880, 1.0, 0.22), 6.25, 0.4)
add(bell(784, 1.0, 0.20), 14.25, 0.36)
add(bell(1046.5, 0.8, 0.14), 8.70, 0.30)
add(whoosh(0.5), 8.55, 0.15)
add(whoosh(0.5), 25.35, 0.14)
add(bell(659, 1.0, 0.16), 47.9, 0.30)
add(bell(587, 0.9, 0.14), 62.7, 0.28)
add(bell(880, 0.9, 0.14), 69.45, 0.26)
add(bell(1046.5, 1.4, 0.16), 77.2)
add(bell(1318.5, 1.4, 0.13), 77.38)
add(bell(1568.0, 1.6, 0.12), 77.56)

with wave.open(os.path.join(ROOT, "promo", "public", "audio", "bgm.wav")) as f:
    sr = f.getframerate()
    n = min(f.getnframes(), int(DUR * sr))
    d = np.frombuffer(f.readframes(n), dtype="<i2").astype(np.float64) / 32768
    d = d.reshape(-1, f.getnchannels())
    if f.getnchannels() == 1:
        d = np.repeat(d, 2, axis=1)
music = np.zeros((N, 2))
m = d[:N] * 0.20
music[: len(m)] = m
for i in range(int(77 * SR), int(88 * SR)):
    music[i] *= 1.22

out = mix + music
out = out / max(np.max(np.abs(out)), 1e-9) * 0.9
fade = int(0.9 * SR)
out[-fade:] *= np.linspace(1, 0, fade)[:, None]

out_path = os.path.join(ROOT, "promo", "out", "i90-audio.wav")
pcm = (np.clip(out, -1, 1) * 32767).astype("<i2")
with wave.open(out_path, "wb") as f:
    f.setnchannels(2)
    f.setsampwidth(2)
    f.setframerate(SR)
    f.writeframes(pcm.tobytes())
print("audio ok 90s")
