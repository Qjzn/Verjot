"""90 秒成片的音轨：BGM + 跟随打字的键声 + 事件音效。

用法: python tools/promo/route90_audio.py
输出: promo/out/route90-audio.wav
"""
import math
import os
import wave

import numpy as np

SR = 44100
DUR = 78.0
N = int(SR * DUR)
rng = np.random.default_rng(23)
mix = np.zeros((N, 2), dtype=np.float64)
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))


def add(sig, at, gain=1.0, pan=0.0):
    i = int(at * SR)
    if i >= N or i < 0:
        return
    s = sig[: N - i]
    mix[i:i + len(s), 0] += s * gain * (1 - max(0, pan))
    mix[i:i + len(s), 1] += s * gain * (1 + min(0, pan))


def tone(f, dur, harm=3):
    t = np.arange(int(dur * SR)) / SR
    s = np.sin(2 * np.pi * f * t)
    for h in range(2, harm + 1):
        s += (1 / h) * np.sin(2 * np.pi * f * h * t)
    return s / (np.max(np.abs(s)) + 1e-9)


def rev(sig, spread=0.05, mixv=0.3):
    out = sig.copy()
    for d, g in ((spread, 0.38), (spread * 1.8, 0.24)):
        n = int(d * SR)
        buf = np.zeros(len(sig) + n)
        buf[: len(sig)] = sig
        for i in range(n, len(buf)):
            buf[i] += g * buf[i - n]
        out = out + buf[n:n + len(sig)] * mixv
    return out


def bell(f, dur=1.2, gain=1.0):
    """木琴质感：基频 + 二次谐波，快衰减 + 低通，去掉刺耳的高频。"""
    s = tone(f, dur, harm=2) * np.exp(-np.arange(int(dur * SR)) / SR * 5.5)
    s = lowpass(s, 4200)
    return rev(s, mixv=0.18) * gain


def lowpass(sig, cutoff):
    a = math.exp(-2 * math.pi * cutoff / SR)
    out = np.empty_like(sig)
    y = 0.0
    for i in range(len(sig)):
        y = (1 - a) * sig[i] + a * y
        out[i] = y
    return out


def click(dur=0.03, gain=1.0, bright=1.0):
    """键帽：25ms 噪声脉冲 + 低通，起音慢一点，不刺耳。"""
    s = rng.normal(0, 1, int(dur * SR))
    s = lowpass(s, 3200 * bright)
    t = np.arange(len(s)) / SR
    s *= np.exp(-t * 70) * np.minimum(1, t / 0.004)
    return s * gain * 0.8


def thock(dur=0.06):
    """空格：低频"咚" + 一点噪声，整体低通 900Hz。"""
    t = np.arange(int(dur * SR)) / SR
    s = np.sin(2 * np.pi * (140 - 30 * t / dur) * t) * np.exp(-t * 45)
    s = lowpass(s * 0.6, 900)
    return s + click(dur, 0.3, 0.5)


def whoosh(dur=1.0, up=True):
    s = rng.normal(0, 1, int(dur * SR))
    s = lowpass(s, 1400) - lowpass(s, 380)
    e = np.linspace(0, 1, len(s)) if up else np.linspace(1, 0, len(s))
    return s * e ** 1.6 * 0.4


# ── 打字：严格跟着画面出字的节奏（13 字符/秒，标点停顿）
def type_burst(start, seconds, cps=13, seed=0, gain=0.16):
    r = np.random.default_rng(seed)
    t = 0.0
    while t < seconds:
        gap = 1.0 / cps * r.uniform(0.75, 1.25)
        sig = thock() if r.random() < 0.08 else click(0.045, 1.0, r.uniform(0.7, 1.2))
        add(sig, start + t, gain * r.uniform(0.7, 1.0), pan=r.uniform(-0.25, 0.25))
        t += gap
        if r.random() < 0.035:      # 标点后的停顿
            t += 0.18


type_burst(0.5, 6.5, seed=1)
type_burst(7.0, 6.4, seed=2)
type_burst(31.6, 2.4, seed=3, gain=0.12)

# ── 事件音效
add(bell(880.0, 1.1, 0.26), 2.20, 0.5)          # 第一条消息
add(bell(784.0, 1.0, 0.22), 9.40, 0.42)          # 第二条
add(bell(698.5, 1.0, 0.20), 13.00, 0.38)         # 第三条
add(click(0.05, 0.5), 14.20, 0.5)                # 点岛
add(whoosh(1.6), 13.8, 0.18)                      # 镜头横移
add(whoosh(1.2), 20.4, 0.2)                      # 切回文档
add(click(0.05, 0.4), 28.60, 0.36)                  # 复制
add(click(0.06, 0.5), 32.30, 0.4)                 # 粘贴
add(whoosh(1.4), 66.8, 0.18)                      # 拉远
add(whoosh(1.2), 71.2, 0.15)                      # 收束
add(bell(1046.5, 1.6, 0.18), 72.4)                # 品牌铃 C
add(bell(1318.5, 1.6, 0.15), 72.58)               # G
add(bell(1568.0, 1.8, 0.13), 72.76)               # G 高

# ── BGM：Mixkit 那首，铺满 90 秒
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
# 落版处把音乐推上去一点
for i in range(int(71.5 * SR), int(76 * SR)):
    music[i] *= 1.25

out_mix = mix + music
peak = np.max(np.abs(out_mix))
out_mix = out_mix / max(peak, 1e-9) * 0.9
fade = int(0.8 * SR)
out_mix[-fade:] *= np.linspace(1, 0, fade)[:, None]

out = os.path.join(ROOT, "promo", "out", "route90-v5-audio.wav")
os.makedirs(os.path.dirname(out), exist_ok=True)
pcm = (np.clip(out_mix, -1, 1) * 32767).astype("<i2")
with wave.open(out, "wb") as w:
    w.setnchannels(2)
    w.setsampwidth(2)
    w.setframerate(SR)
    w.writeframes(pcm.tobytes())
print("wrote", out, "peak", round(20 * math.log10(np.max(np.abs(out_mix)) + 1e-9), 1), "dBFS")
