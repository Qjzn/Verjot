"""90 秒成片的音轨：BGM + 跟随打字的键声 + 事件音效。

用法: python tools/promo/route90_audio.py
输出: promo/out/route90-audio.wav
"""
import math
import os
import wave

import numpy as np

SR = 44100
DUR = 90.0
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


def bell(f, dur=1.4, gain=1.0):
    s = tone(f, dur) * np.exp(-np.arange(int(dur * SR)) / SR * 3.0)
    return rev(s) * gain


def click(dur=0.045, gain=1.0, bright=1.0):
    s = rng.normal(0, 1, int(dur * SR))
    s = np.diff(np.concatenate([[0], s])) * bright
    s *= np.exp(-np.arange(len(s)) / SR * (140 if bright > 0.8 else 90))
    return s * gain


def thock(dur=0.07):
    """空格键：更低更闷一点。"""
    t = np.arange(int(dur * SR)) / SR
    s = np.sin(2 * np.pi * (150 - 40 * t / dur) * t) * np.exp(-t * 40)
    return s * 0.5 + click(dur, 0.35, 0.6)


def whoosh(dur=1.0, up=True):
    s = np.diff(np.concatenate([[0], rng.normal(0, 1, int(dur * SR))]))
    e = np.linspace(0, 1, len(s)) if up else np.linspace(1, 0, len(s))
    return s * e ** 1.7 * 0.45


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


type_burst(0.6, 6.6, seed=1)
type_burst(8.0, 7.6, seed=2)
type_burst(37.8, 2.6, seed=3, gain=0.13)

# ── 事件音效
add(bell(1318.5, 1.3, 0.26), 2.05, 0.55)          # 第一条消息
add(bell(1244.5, 1.2, 0.22), 9.55, 0.45)          # 第二条
add(bell(1174.7, 1.2, 0.20), 13.05, 0.40)         # 第三条
add(click(0.05, 0.5), 18.40, 0.55)                # 点岛
add(whoosh(1.6), 16.0, 0.22)                      # 镜头横移
add(whoosh(1.2), 33.2, 0.26)                      # 切回文档
add(click(0.05, 0.4), 35.0, 0.4)                  # 复制
add(click(0.06, 0.5), 38.0, 0.45)                 # 粘贴
add(whoosh(1.4), 68.5, 0.22)                      # 拉远
add(whoosh(1.2), 80.2, 0.18)                      # 收束
add(bell(1046.5, 1.8, 0.20), 82.0)                # 品牌铃 C
add(bell(1318.5, 1.8, 0.16), 82.18)               # G
add(bell(1568.0, 2.0, 0.14), 82.36)               # G 高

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
m = data[:N] * 0.30
music[: len(m)] = m
# 落版处把音乐推上去一点
for i in range(int(81 * SR), int(88 * SR)):
    music[i] *= 1.25

out_mix = mix + music
peak = np.max(np.abs(out_mix))
out_mix = out_mix / max(peak, 1e-9) * 0.9
fade = int(0.8 * SR)
out_mix[-fade:] *= np.linspace(1, 0, fade)[:, None]

out = os.path.join(ROOT, "promo", "out", "route90-audio.wav")
os.makedirs(os.path.dirname(out), exist_ok=True)
pcm = (np.clip(out_mix, -1, 1) * 32767).astype("<i2")
with wave.open(out, "wb") as w:
    w.setnchannels(2)
    w.setsampwidth(2)
    w.setframerate(SR)
    w.writeframes(pcm.tobytes())
print("wrote", out, "peak", round(20 * math.log10(np.max(np.abs(out_mix)) + 1e-9), 1), "dBFS")
