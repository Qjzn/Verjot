"""Original soundtrack for the 岛记 2.0 film: a calm, modern bed that lifts with the island.

Pure standard library (no numpy): pad chords + plucky arpeggio + soft kick + hats.
Usage: python music20.py <out.wav> [seconds]
"""
import math
import struct
import sys
import wave
from array import array

SR = 44100
DUR = float(sys.argv[2]) if len(sys.argv) > 2 else 89.0
OUT = sys.argv[1] if len(sys.argv) > 1 else "music20.wav"

BPM = 100.0
BEAT = 60.0 / BPM
BAR = BEAT * 4

# Am7 – Fmaj7 – Cmaj7 – G, one bar each
CHORDS = [
    [220.00, 261.63, 329.63, 392.00],   # A C E G
    [174.61, 220.00, 261.63, 329.63],   # F A C E
    [261.63, 329.63, 392.00, 493.88],   # C E G B
    [196.00, 246.94, 293.66, 392.00],   # G B D G
]
ARP = [0, 2, 1, 3, 2, 3, 1, 2]

n = int(SR * DUR)
L = array("f", [0.0]) * n
R = array("f", [0.0]) * n


def add(buf, start, length, fn, gain):
    i0 = int(start * SR)
    i1 = min(n, i0 + int(length * SR))
    for i in range(max(0, i0), i1):
        t = (i - i0) / SR
        buf[i] += fn(t) * gain


def pad_note(freq, length):
    def f(t):
        env = min(1.0, t / 0.9) * min(1.0, max(0.0, (length - t) / 1.1))
        v = math.sin(2 * math.pi * freq * t) * 0.5
        v += math.sin(2 * math.pi * freq * 2 * t) * 0.16
        v += math.sin(2 * math.pi * freq * 3.01 * t) * 0.06
        return v * env
    return f


def pluck(freq):
    def f(t):
        env = math.exp(-t * 7.0)
        v = math.sin(2 * math.pi * freq * t) + 0.3 * math.sin(2 * math.pi * freq * 2 * t)
        return v * env * min(1.0, t / 0.004)
    return f


def kick():
    def f(t):
        pitch = 48.0 + 70.0 * math.exp(-t * 26.0)
        return math.sin(2 * math.pi * pitch * t) * math.exp(-t * 9.0)
    return f


def hat(seed):
    def f(t):
        # cheap noise: a few high partials with random-ish phases
        v = 0.0
        for k in range(6):
            v += math.sin(2 * math.pi * (5200 + k * 1337 + seed * 91) * t + k)
        return v / 6.0 * math.exp(-t * 60.0)
    return f


bars = int(DUR / BAR) + 2
for b in range(bars):
    chord = CHORDS[b % 4]
    t0 = b * BAR
    if t0 >= DUR:
        break
    for i, fq in enumerate(chord):
        fn = pad_note(fq, BAR + 0.6)
        add(L, t0, BAR + 0.6, fn, 0.085)
        add(R, t0 + 0.012, BAR + 0.6, fn, 0.085)
    # arpeggio on eighth notes, a little brighter on the right
    for step in range(8):
        ts = t0 + step * BEAT / 2
        if ts >= DUR:
            break
        note = chord[ARP[step]] * (2 if step % 4 == 3 else 1)
        fn = pluck(note * 2)
        add(L, ts, 0.5, fn, 0.050)
        add(R, ts + 0.008, 0.5, fn, 0.062)
    # soft kick on 1 and 3, hats on the off-beats
    for beat in (0, 2):
        ts = t0 + beat * BEAT
        if ts < DUR:
            add(L, ts, 0.35, kick(), 0.30)
            add(R, ts, 0.35, kick(), 0.30)
    for step in range(8):
        ts = t0 + step * BEAT / 2 + BEAT / 4
        if ts < DUR and step % 2 == 1:
            add(L, ts, 0.08, hat(step), 0.035)
            add(R, ts, 0.08, hat(step + 3), 0.035)

# master: fade in/out, soft clip, normalise
fade_in, fade_out = 1.2, 3.5
peak = 0.0
for i in range(n):
    t = i / SR
    g = min(1.0, t / fade_in) * min(1.0, max(0.0, (DUR - t) / fade_out))
    for buf in (L, R):
        buf[i] = math.tanh(buf[i] * 1.6) * g
    peak = max(peak, abs(L[i]), abs(R[i]))
scale = 0.89 / (peak or 1.0)

with wave.open(OUT, "wb") as w:
    w.setnchannels(2)
    w.setsampwidth(2)
    w.setframerate(SR)
    data = bytearray()
    for i in range(n):
        data += struct.pack("<hh", int(L[i] * scale * 32767), int(R[i] * scale * 32767))
    w.writeframes(bytes(data))
print("wrote", OUT, round(DUR, 1), "s")
