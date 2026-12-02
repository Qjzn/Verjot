"""按 promo/motion.json 生成音轨（MOTION.md 的唯一时间源）

规则（与 MOTION.md「素材与声音」一致）：
 · BGM -26dB 且高通 90Hz，不压中频
 · 每屏切换后 0.12s 一个短 tick（声画锚点，不在切点当下）
 · 语义音（通知/通知页/会议/设置）在动作后 0.30–0.35s
 · 落版三音上行，之前 1.2s 把 BGM 收掉
 · 不使用打字声
"""
import json
import math
import os
import wave

import numpy as np

SR = 44100
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
spec = json.load(open(os.path.join(ROOT, "promo", "motion.json"), encoding="utf-8"))

holds = [s["hold"] for s in spec["shots"]]
starts = np.cumsum([0] + holds[:-1]).tolist()
body = float(sum(holds))
brand_at = body
total = body + float(spec["brandHold"])
N = int(SR * total)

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


def tick(d=0.042, bright=1.0, seed=7):
    r = np.random.default_rng(seed)
    s = lp(r.normal(0, 1, int(d * SR)), 2600 * bright)
    t = np.arange(len(s)) / SR
    return s * np.exp(-t * 62) * np.minimum(1, t / 0.004)


lag = float(spec["sound"]["sfxLag"])

# 换屏 tick：永远在画面变化之后
for i, st in enumerate(starts):
    add(sfx, tick(0.045, 1.0, 11 + i), st + lag, float(spec["sound"]["tickGain"]))

# 语义音
for cue in spec["sound"]["semantic"]:
    key = cue["at"].split(":", 1)[1]
    idx = next(j for j, s in enumerate(spec["shots"]) if s["id"] == key)
    add(sfx, bell(cue["freq"], 0.9, 0.16), starts[idx] + cue["offset"], cue["gain"])

# 落版三音
for k, f in enumerate(spec["sound"]["brand"]):
    add(sfx, bell(f, 1.8 + 0.2 * (k == 2), 0.14 - 0.015 * k), brand_at + 0.35 + 0.18 * k, 0.28)

# BGM
with wave.open(os.path.join(ROOT, "promo", "public", "audio", "bgm.wav")) as f:
    sr = f.getframerate()
    n = min(f.getnframes(), int(total * sr))
    d = np.frombuffer(f.readframes(n), dtype="<i2").astype(np.float64) / 32768
    d = d.reshape(-1, f.getnchannels())
    if f.getnchannels() == 1:
        d = np.repeat(d, 2, axis=1)

m = d[:N] * float(spec["sound"]["bgmGain"])
m[:, 0] = hp(m[:, 0], 90)
m[:, 1] = hp(m[:, 1], 90)
duck_from = int((brand_at - 1.2) * SR)
duck_len = int(4.2 * SR)
for i in range(duck_from, min(N, duck_from + duck_len)):
    m[i] *= max(0.0, 1 - (i - duck_from) / duck_len)
bed[: len(m)] = m

out = sfx + bed
out = out / max(np.max(np.abs(out)), 1e-9) * 0.86
fade = int(0.7 * SR)
out[-fade:] *= np.linspace(1, 0, fade)[:, None]

path = os.path.join(ROOT, "promo", "out", "motion-audio.wav")
pcm = (np.clip(out, -1, 1) * 32767).astype("<i2")
with wave.open(path, "wb") as f:
    f.setnchannels(2)
    f.setsampwidth(2)
    f.setframerate(SR)
    f.writeframes(pcm.tobytes())
print(f"wrote {path}  total={total:.1f}s shots={len(holds)}")
