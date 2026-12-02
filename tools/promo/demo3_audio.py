"""产品演示 60.3 秒 · 后期音轨

BGM 压到 -24dB 并高通 90Hz（不糊中频），事件音单独一层、全部落在画面对应段落之后。
"""
import math
import os
import wave

import numpy as np

SR = 44100
DUR = 60.3
N = int(SR * DUR)
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
sfx = np.zeros((N, 2))
bed = np.zeros((N, 2))


def add(track, sig, at, g=1.0):
    i = int(at * SR)
    if i >= N:
        return
    s = sig[: N - i]
    track[i:i + len(s), 0] += s * g
    track[i:i + len(s), 1] += s * g


def lp(x, cut):
    a = math.exp(-2 * math.pi * cut / SR)
    out = np.empty_like(x)
    y = 0.0
    for i in range(len(x)):
        y = (1 - a) * x[i] + a * y
        out[i] = y
    return out


def hp(x, cut):
    return x - lp(x, cut)


def tone(f, d, h=2):
    t = np.arange(int(d * SR)) / SR
    s = np.sin(2 * np.pi * f * t)
    for k in range(2, h + 1):
        s += (1 / k) * np.sin(2 * np.pi * f * k * t)
    return s / (np.max(np.abs(s)) + 1e-9)


def bell(f, d=1.2, g=1.0):
    return lp(tone(f, d, 2) * np.exp(-np.arange(int(d * SR)) / SR * 4.6), 4200) * g


def tick(d=0.04, bright=1.0, seed=5):
    r = np.random.default_rng(seed)
    s = lp(r.normal(0, 1, int(d * SR)), 2600 * bright)
    t = np.arange(len(s)) / SR
    return s * np.exp(-t * 62) * np.minimum(1, t / 0.004)


def whoosh(d=0.7, seed=7):
    r = np.random.default_rng(seed)
    s = hp(lp(r.normal(0, 1, int(d * SR)), 1300), 240)
    e = np.linspace(0, 1, len(s))
    return s * e ** 1.7 * 0.32


# ── 段首提示：与画面段落一一对应（都在段落出现之后 0.2–0.3s）
add(sfx, bell(880, 1.1, 0.22), 1.10, 0.36)       # 通知到达
add(sfx, bell(784, 1.0, 0.20), 6.70, 0.30)       # 多条消息
add(sfx, bell(659, 1.0, 0.16), 14.30, 0.30)      # 展开通知
add(sfx, tick(0.045, 1.0, 21), 18.70, 0.26)      # 剪贴板页
add(sfx, tick(0.045, 0.9, 22), 22.30, 0.24)      # 速记页
add(sfx, bell(523.3, 0.9, 0.14), 26.30, 0.28)    # 开始录音
add(sfx, bell(587, 0.9, 0.13), 36.20, 0.24)      # 下载
add(sfx, whoosh(0.8), 44.10, 0.16)               # 主题压暗
add(sfx, bell(1046.5, 1.2, 0.16), 44.90, 0.30)   # 主题切换完成

# 结尾三个音，收在最后一次切主题之后
add(sfx, bell(1046.5, 2.0, 0.16), 56.60)
add(sfx, bell(1318.5, 2.0, 0.13), 56.80)
add(sfx, bell(1568.0, 2.2, 0.11), 57.00)

# ── BGM
with wave.open(os.path.join(ROOT, "promo", "public", "audio", "bgm.wav")) as f:
    sr = f.getframerate()
    n = min(f.getnframes(), int(DUR * sr))
    d = np.frombuffer(f.readframes(n), dtype="<i2").astype(np.float64) / 32768
    d = d.reshape(-1, f.getnchannels())
    if f.getnchannels() == 1:
        d = np.repeat(d, 2, axis=1)
m = d[:N] * 0.062
m[:, 0] = hp(m[:, 0], 90)
m[:, 1] = hp(m[:, 1], 90)
# 结尾把音乐收掉，留出品牌三音
for i in range(int(55.5 * SR), N):
    m[i] *= max(0.0, 1 - (i - 55.5 * SR) / (4.8 * SR))
bed[: len(m)] = m

out = sfx + bed
out = out / max(np.max(np.abs(out)), 1e-9) * 0.86
fade = int(0.7 * SR)
out[-fade:] *= np.linspace(1, 0, fade)[:, None]

path = os.path.join(ROOT, "promo", "out", "demo3-audio.wav")
pcm = (np.clip(out, -1, 1) * 32767).astype("<i2")
with wave.open(path, "wb") as f:
    f.setnchannels(2)
    f.setsampwidth(2)
    f.setframerate(SR)
    f.writeframes(pcm.tobytes())
print("wrote", path)
