"""岛记 78 秒音轨（干净版）

三条原则，针对"打字音与 BGM 糊在一起"：
 1. BGM 压到 -26dB 并高通 90Hz，让出中频
 2. 键盘声只做"存在感"：稀疏（每 3 字一声）、-34dB，且只在两段打字时出现
 3. 事件音单独一层：点击、提示、切窗，各自留 0.15–0.3s 的响应延迟
"""
import math
import os
import wave

import numpy as np

SR = 44100
DUR = 78.0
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


def lp(sig, cut):
    a = math.exp(-2 * math.pi * cut / SR)
    out = np.empty_like(sig)
    y = 0.0
    for i in range(len(sig)):
        y = (1 - a) * sig[i] + a * y
        out[i] = y
    return out


def hp(sig, cut):
    return sig - lp(sig, cut)


def tone(f, d, h=2):
    t = np.arange(int(d * SR)) / SR
    s = np.sin(2 * np.pi * f * t)
    for k in range(2, h + 1):
        s += (1 / k) * np.sin(2 * np.pi * f * k * t)
    return s / (np.max(np.abs(s)) + 1e-9)


def bell(f, d=1.0, g=1.0):
    return lp(tone(f, d, 2) * np.exp(-np.arange(int(d * SR)) / SR * 5.0), 4000) * g


def tick(d=0.035, bright=1.0, seed=1):
    r = np.random.default_rng(seed)
    s = r.normal(0, 1, int(d * SR))
    s = lp(s, 2600 * bright)
    t = np.arange(len(s)) / SR
    s *= np.exp(-t * 65) * np.minimum(1, t / 0.004)
    return s


def whoosh(d=0.5, seed=3):
    r = np.random.default_rng(seed)
    s = hp(lp(r.normal(0, 1, int(d * SR)), 1200), 260)
    e = np.linspace(0, 1, len(s))
    return s * e ** 1.7 * 0.35


# ── 事件音：与点击/弹出严格对齐（声音在动作之后 0.15–0.3s）
CLICKS = [13.9, 15.4, 20.8, 27.9, 30.3, 33.5, 35.6, 37.1, 44.3, 51.3, 60.1, 62.6]
for c in CLICKS:
    add(sfx, tick(0.04, 1.0, seed=int(c * 10)), c, 0.30)

add(sfx, bell(880, 1.0, 0.22), 7.90, 0.34)      # Toast 出现后 0.3s
add(sfx, whoosh(0.45), 14.05, 0.14)             # 企微长出来
add(sfx, bell(1046.5, 0.8, 0.13), 14.30, 0.26)  # 进入会话
add(sfx, bell(659, 0.9, 0.15), 21.35, 0.28)     # 展开完成
add(sfx, bell(587, 0.8, 0.13), 30.75, 0.24)     # 剪贴板页
add(sfx, bell(523.3, 0.8, 0.13), 37.55, 0.22)   # 速记页
add(sfx, bell(659, 0.9, 0.15), 44.90, 0.26)     # 会议页
add(sfx, whoosh(0.8), 54.30, 0.16)              # 主题压暗
add(sfx, bell(587, 0.9, 0.13), 55.90, 0.22)     # 主题抬起
add(sfx, bell(1046.5, 1.4, 0.15), 68.10)        # 品牌三音
add(sfx, bell(1318.5, 1.4, 0.12), 68.28)
add(sfx, bell(1568.0, 1.6, 0.11), 68.46)

# ── 键盘：稀疏、极轻，只做存在感（每 3 字一声，-34dB）
def sparse_keys(start, seconds, seed, gain=0.055):
    r = np.random.default_rng(seed)
    t = 0.0
    while t < seconds:
        add(sfx, tick(0.035, r.uniform(0.85, 1.15), int(seed * 100 + t * 10)), start + t, gain * r.uniform(0.6, 1.0))
        t += r.uniform(0.17, 0.26)


sparse_keys(0.6, 6.0, 1)
sparse_keys(35.9, 2.2, 2, 0.045)

# ── BGM：高通 + 低音量，不抢中频
with wave.open(os.path.join(ROOT, "promo", "public", "audio", "bgm.wav")) as f:
    sr = f.getframerate()
    n = min(f.getnframes(), int(DUR * sr))
    d = np.frombuffer(f.readframes(n), dtype="<i2").astype(np.float64) / 32768
    d = d.reshape(-1, f.getnchannels())
    if f.getnchannels() == 1:
        d = np.repeat(d, 2, axis=1)
m = d[:N] * 0.055
m[:, 0] = hp(m[:, 0], 90)
m[:, 1] = hp(m[:, 1], 90)
bed[: len(m)] = m

out = sfx + bed
peak = np.max(np.abs(out))
out = out / max(peak, 1e-9) * 0.85
fade = int(0.8 * SR)
out[-fade:] *= np.linspace(1, 0, fade)[:, None]

path = os.path.join(ROOT, "promo", "out", "film90-audio.wav")
pcm = (np.clip(out, -1, 1) * 32767).astype("<i2")
with wave.open(path, "wb") as f:
    f.setnchannels(2)
    f.setsampwidth(2)
    f.setframerate(SR)
    f.writeframes(pcm.tobytes())
print("wrote", path)
