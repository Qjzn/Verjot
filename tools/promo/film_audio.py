"""成片音轨（真实节奏 47.6 秒）：键盘只在真正打字的三段里出现，其余全是事件音。

用法: python tools/promo/film_audio.py
"""
import math
import os
import wave

import numpy as np

SR = 44100
DUR = 47.6
N = int(SR * DUR)
rng = np.random.default_rng(31)
mix = np.zeros((N, 2), dtype=np.float64)
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))


def add(sig, at, gain=1.0, pan=0.0):
    i = int(at * SR)
    if i >= N or i < 0:
        return
    s = sig[: N - i]
    mix[i:i + len(s), 0] += s * gain * (1 - max(0, pan))
    mix[i:i + len(s), 1] += s * gain * (1 + min(0, pan))


def lowpass(sig, cutoff):
    a = math.exp(-2 * math.pi * cutoff / SR)
    out = np.empty_like(sig)
    y = 0.0
    for i in range(len(sig)):
        y = (1 - a) * sig[i] + a * y
        out[i] = y
    return out


def tone(f, dur, harm=3):
    t = np.arange(int(dur * SR)) / SR
    s = np.sin(2 * np.pi * f * t)
    for h in range(2, harm + 1):
        s += (1 / h) * np.sin(2 * np.pi * f * h * t)
    return s / (np.max(np.abs(s)) + 1e-9)


def rev(sig, spread=0.05, mixv=0.18):
    out = sig.copy()
    for d, g in ((spread, 0.36), (spread * 1.8, 0.22)):
        n = int(d * SR)
        buf = np.zeros(len(sig) + n)
        buf[: len(sig)] = sig
        for i in range(n, len(buf)):
            buf[i] += g * buf[i - n]
        out = out + buf[n:n + len(sig)] * mixv
    return out


def bell(f, dur=1.1, gain=1.0):
    s = tone(f, dur, harm=2) * np.exp(-np.arange(int(dur * SR)) / SR * 5.5)
    return rev(lowpass(s, 4200)) * gain


def click(dur=0.03, gain=1.0, bright=1.0):
    s = rng.normal(0, 1, int(dur * SR))
    s = lowpass(s, 3200 * bright)
    t = np.arange(len(s)) / SR
    s *= np.exp(-t * 70) * np.minimum(1, t / 0.004)
    return s * gain * 0.8


def thock(dur=0.06):
    t = np.arange(int(dur * SR)) / SR
    s = np.sin(2 * np.pi * (140 - 30 * t / dur) * t) * np.exp(-t * 45)
    return lowpass(s * 0.6, 900) + click(dur, 0.3, 0.5)


def whoosh(dur=1.0):
    s = rng.normal(0, 1, int(dur * SR))
    s = lowpass(s, 1400) - lowpass(s, 380)
    e = np.linspace(0, 1, len(s))
    return s * e ** 1.6 * 0.4


def type_burst(start, seconds, seed, gain=0.16, cps=14):
    r = np.random.default_rng(seed)
    t = 0.0
    while t < seconds:
        gap = 1.0 / cps * r.uniform(0.78, 1.22)
        sig = thock() if r.random() < 0.08 else click(0.04, 1.0, r.uniform(0.8, 1.2))
        add(sig, start + t, gain * r.uniform(0.7, 1.0), pan=r.uniform(-0.2, 0.2))
        t += gap
        if r.random() < 0.04:
            t += 0.16


# ── 键盘：三段真正在打字的时刻
type_burst(0.4, 4.6, 1)
type_burst(7.9, 3.0, 2)
type_burst(19.6, 3.0, 3, gain=0.13)

# ── 事件音（时间 = 每一拍的起点，与画面严格对齐）
add(bell(880.0, 1.1, 0.26), 5.25, 0.42)      # 第一条消息探头
add(bell(784.0, 1.0, 0.22), 11.15, 0.38)     # 三条新消息探头
add(click(0.05, 0.5), 13.80, 0.42)           # 点胶囊 → 展开
add(click(0.05, 0.45), 16.20, 0.40)          # 点第一条消息
add(whoosh(0.5), 16.34, 0.15)                # 窗口切到前台
add(click(0.05, 0.35), 22.30, 0.34)          # 复制
add(click(0.06, 0.45), 22.80, 0.38)          # 粘贴
add(whoosh(0.6), 25.00, 0.13)                # 切到资源管理器
add(whoosh(0.6), 28.20, 0.13)                # 切到速记
add(click(0.04, 0.30), 28.60, 0.30)          # 纸张落位
add(bell(659.3, 1.0, 0.18), 32.90, 0.34)     # 开始录音
add(click(0.04, 0.28), 37.40, 0.30)          # 进度
add(click(0.04, 0.28), 39.10, 0.26)
add(click(0.04, 0.28), 40.60, 0.24)
add(click(0.05, 0.4), 43.40, 0.36)           # 点宠物 → 惊讶
add(click(0.05, 0.4), 45.80, 0.34)           # 再点 → 笑
add(bell(1046.5, 1.4, 0.18), 45.90)          # 品牌铃 C
add(bell(1318.5, 1.4, 0.15), 46.08)          # G
add(bell(1568.0, 1.6, 0.13), 46.26)          # C

# ── BGM
bed = os.path.join(ROOT, "promo", "public", "audio", "bgm.wav")
with wave.open(bed) as w:
    sr = w.getframerate()
    n = min(w.getnframes(), int(DUR * sr))
    data = np.frombuffer(w.readframes(n), dtype="<i2").astype(np.float64) / 32768
    data = data.reshape(-1, w.getnchannels())
    if w.getnchannels() == 1:
        data = np.repeat(data, 2, axis=1)
music = np.zeros((N, 2))
m = data[:N] * 0.26
music[: len(m)] = m
for i in range(int(45.4 * SR), int(47.0 * SR)):
    music[i] *= 1.2

out_mix = mix + music
peak = np.max(np.abs(out_mix))
out_mix = out_mix / max(peak, 1e-9) * 0.9
fade = int(0.7 * SR)
out_mix[-fade:] *= np.linspace(1, 0, fade)[:, None]

out = os.path.join(ROOT, "promo", "out", "film-audio.wav")
pcm = (np.clip(out_mix, -1, 1) * 32767).astype("<i2")
with wave.open(out, "wb") as w:
    w.setnchannels(2)
    w.setsampwidth(2)
    w.setframerate(SR)
    w.writeframes(pcm.tobytes())
print("wrote", out, "peak", round(20 * math.log10(np.max(np.abs(out_mix)) + 1e-9), 1), "dBFS")
