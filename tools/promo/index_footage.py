"""素材索引器：把一段乱糟糟的录屏变成"可检索的时间线"。

不做逐帧看片。它做三件事：
  1. 找镜头切换（页面变了）—— 相邻帧差异
  2. 找岛的变化（收起→Toast→展开）—— 顶部中间那块区域的形状变化
  3. 每 10 秒生成一张联系表（10 帧一格），我只用眼睛扫这张图

用法:
  python tools/promo/index_footage.py <video.mp4> [outdir]

输出:
  <outdir>/events.csv     时间 / 类型 / 细节（这就是我的"素材笔记"）
  <outdir>/sheet-XX.jpg   每 10 秒一张联系表
  <outdir>/summary.txt    一份可读的摘要：哪些片段有岛、哪些是空转
"""
import csv
import os
import subprocess
import sys

import numpy as np
from PIL import Image

FFMPEG = os.environ.get("FFMPEG", r"C:\Users\Admin\AppData\Local\Microsoft\WinGet\Links\ffmpeg.exe")
ANALYZE_FPS = 4          # 每秒分析 4 帧足够判断形状变化
W, H = 480, 270          # 分析用的缩小尺寸


def frames(path):
    """把视频解码成小尺寸 RGB 帧流（内存友好）。"""
    cmd = [FFMPEG, "-v", "error", "-i", path, "-vf", f"fps={ANALYZE_FPS},scale={W}:{H}", "-f", "rawvideo", "-pix_fmt", "rgb24", "-"]
    proc = subprocess.Popen(cmd, stdout=subprocess.PIPE)
    size = W * H * 3
    while True:
        buf = proc.stdout.read(size)
        if len(buf) < size:
            break
        yield np.frombuffer(buf, np.uint8).reshape(H, W, 3)
    proc.stdout.close()
    proc.wait()


def island_box(frame):
    """顶部中央那块：找最暗的一团（岛是深色的），返回 (x, y, w, h) 或 None。"""
    band = frame[0:int(H * 0.55), int(W * 0.12):int(W * 0.88)]
    lum = band.mean(axis=2)
    dark = lum < 70
    if dark.sum() < 60:                       # 太小：没有岛
        return None
    ys, xs = np.where(dark)
    return int(xs.min()), int(ys.min()), int(xs.max() - xs.min() + 1), int(ys.max() - ys.min() + 1)


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        raise SystemExit(1)
    src = sys.argv[1]
    outdir = sys.argv[2] if len(sys.argv) > 2 else os.path.splitext(src)[0] + "-index"
    os.makedirs(outdir, exist_ok=True)

    events = []
    prev_frame = None
    prev_box = None
    samples = []

    t = 0.0
    for i, frame in enumerate(frames(src)):
        t = i / ANALYZE_FPS
        box = island_box(frame)
        g = frame.mean(axis=2)

        if prev_frame is not None:
            diff = np.abs(g - prev_frame).mean()
            if diff > 26:                      # 整屏变化：换页面/换应用
                events.append((round(t, 2), "scene-cut", f"diff={diff:.0f}"))
        if (box is None) != (prev_box is None):
            events.append((round(t, 2), "island-appear" if box else "island-gone", ""))
        elif box and prev_box:
            ratio = (box[2] * box[3]) / max(1, prev_box[2] * prev_box[3])
            if ratio > 1.35:
                events.append((round(t, 2), "island-grow", f"{prev_box[2]}x{prev_box[3]} → {box[2]}x{box[3]}"))
            elif ratio < 0.74:
                events.append((round(t, 2), "island-shrink", f"{prev_box[2]}x{prev_box[3]} → {box[2]}x{box[3]}"))

        prev_frame = g
        prev_box = box
        if i % int(ANALYZE_FPS) == 0:
            samples.append((t, box, frame))

    events = [e for j, e in enumerate(events) if j == 0 or e[1] != events[j - 1][1] or e[0] - events[j - 1][0] > 0.5]
    with open(os.path.join(outdir, "events.csv"), "w", newline="", encoding="utf-8-sig") as f:
        w = csv.writer(f)
        w.writerow(["t_sec", "event", "detail"])
        w.writerows(events)

    # 每 10 秒一张联系表（10 帧横排）
    sheet = []
    idx = 0
    for (t0, box, frame) in samples:
        sheet.append((t0, frame))
        if len(sheet) == 10:
            img = Image.new("RGB", (W * 5, H * 2), "black")
            for k, (ts, fr) in enumerate(sheet):
                img.paste(Image.fromarray(fr), ((k % 5) * W, (k // 5) * H))
            img.save(os.path.join(outdir, f"sheet-{idx:02d}.jpg"), quality=86)
            idx += 1
            sheet = []
    if sheet:
        img = Image.new("RGB", (W * 5, H * 2), "black")
        for k, (ts, fr) in enumerate(sheet):
            img.paste(Image.fromarray(fr), ((k % 5) * W, (k // 5) * H))
        img.save(os.path.join(outdir, f"sheet-{idx:02d}.jpg"), quality=86)

    with open(os.path.join(outdir, "summary.txt"), "w", encoding="utf-8") as f:
        f.write(f"素材: {os.path.basename(src)}\n")
        f.write(f"总时长: {t:.1f}s，分析帧率 {ANALYZE_FPS}fps，联系表 {idx + 1} 张\n\n")
        f.write("关键时刻（可直接作为切点）：\n")
        for e in events:
            f.write(f"  {e[0]:7.2f}s  {e[1]:14s} {e[2]}\n")
    print(f"events={len(events)}  sheets={idx + 1}  →  {outdir}")


if __name__ == "__main__":
    main()
