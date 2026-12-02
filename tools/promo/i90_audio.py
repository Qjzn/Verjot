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


# ── 事件音（连贯版时间线；声音永远在动作之后）
type_burst(0.4, 6.6, 1)                    # 开场打字
add(bell(880, 1.0, 0.22), 8.75, 0.40)      # Toast 探头（8.5 出现后 0.25s）
add(click(0.05, 0.45), 13.80, 0.42)        # 点 Toast
add(whoosh(0.5), 13.95, 0.15)              # 企微到前台
add(bell(1046.5, 0.8, 0.14), 14.15, 0.30)  # 进入会话
type_burst(18.5, 3.2, 2, gain=0.13)        # 回到 Word 打字
add(bell(784, 1.0, 0.20), 19.25, 0.36)     # 第二条探头
add(click(0.05, 0.45), 24.40, 0.42)        # 点胶囊
add(bell(659, 1.0, 0.16), 24.90, 0.32)     # 展开完成
add(click(0.05, 0.40), 29.90, 0.38)        # 点第一条通知
add(click(0.05, 0.40), 31.50, 0.36)        # 点胶囊 → 剪贴板
add(bell(587, 0.9, 0.14), 32.10, 0.28)
add(click(0.05, 0.38), 38.00, 0.34)        # 点文本条
add(click(0.06, 0.42), 38.85, 0.36)        # 粘贴
type_burst(38.9, 2.2, 3, gain=0.12)        # 粘完继续写
add(click(0.05, 0.40), 37.00, 0.30)        # 点胶囊 → 速记
add(bell(523.3, 0.9, 0.14), 37.45, 0.26)
add(click(0.05, 0.40), 44.30, 0.34)        # 点会议页签
add(bell(659, 1.0, 0.16), 44.80, 0.30)     # 开始录音
add(click(0.05, 0.40), 52.00, 0.36)        # 点岛外收起
add(bell(587, 0.9, 0.14), 56.30, 0.28)     # 主题切换
add(click(0.05, 0.40), 59.50, 0.36)        # 点宠物
add(click(0.05, 0.40), 62.10, 0.34)        # 再点
add(whoosh(1.2), 67.50, 0.14)              # 全屏让位
add(whoosh(1.2), 72.00, 0.12)              # 回到桌面
add(bell(1046.5, 1.4, 0.16), 77.60)        # 品牌铃
add(bell(1318.5, 1.4, 0.13), 77.78)
add(bell(1568.0, 1.6, 0.12), 77.96)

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
