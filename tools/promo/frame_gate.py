"""交货前的帧检闸门（对应 video-shotcraft 的 P1 + Q11 + Q3）。

用法: python tools/promo/frame_gate.py <frame1.png> [frame2.png ...]

它不猜"好不好看"，只量六个数，逐条对照硬指标给出 PASS/FAIL。
"""
import sys

import numpy as np
from PIL import Image

# ── the thresholds, taken from video-shotcraft references/aesthetic-rules.md
MIN_SUBJECT_COVER = 0.18      # 主角至少占画面 18%（低于此，画面像"黑底上放了个小东西"）
MAX_DEAD_DARK = 0.62          # 近乎纯黑的像素不超过 62%（超过就没有灰阶层次）
MIN_TONAL_STD = 55            # 亮度标准差 ≥55，画面才有层次
MIN_TEXT_PX = 56              # 要读的主文案有效字高 ≥56px（1080p）
MIN_TEXT_CONTRAST = 4.5       # 文字与背景对比度 ≥4.5:1
MIN_EDGE_LIGHT = 0.06         # 画面必须有≥6% 的亮部（高光/轮廓光），否则发闷


def analyse(path: str) -> dict:
    im = Image.open(path).convert("RGB")
    w, h = im.size
    a = np.asarray(im).astype(np.float32) / 255.0
    lum = 0.2126 * a[:, :, 0] + 0.7152 * a[:, :, 1] + 0.0722 * a[:, :, 2]

    # subject: anything that departs from the frame's mid-tone field — a black glass product on a
    # grey wall and white type both count, which is what "the eye lands here" really means.
    mid = float(np.median(lum))
    subject = float((np.abs(lum - mid) > 0.13).mean())

    dead_dark = float((lum < 0.13).mean())
    tonal_std = float(lum.std() * 255)
    edge_light = float((lum > 0.72).mean())

    # the headline: the tallest run of bright pixels in the left half (its glyph height in px)
    left = lum[:, : w // 2]
    mask = left > 0.62
    rows = np.where(mask.any(axis=1))[0]
    text_px = int(rows.max() - rows.min() + 1) if len(rows) else 0

    # contrast of the headline against what sits behind it
    contrast = 0.0
    if len(rows) and text_px > 0:
        y0, y1 = max(0, rows.min() - 24), min(h, rows.max() + 24)
        patch = lum[y0:y1, : w // 2]
        glyphs = patch > 0.62
        if glyphs.any():
            hi = float(np.mean(patch[glyphs]))
            lo = float(np.percentile(patch[~glyphs], 20)) if (~glyphs).any() else 0.02
            contrast = (hi + 0.05) / (lo + 0.05)

    return dict(
        subject=subject,
        dead_dark=dead_dark,
        tonal_std=tonal_std,
        text_px=text_px,
        contrast=contrast,
        edge_light=edge_light,
    )


def verdict(m: dict) -> list[str]:
    out = []
    out.append(("主角占比", f"{m['subject']*100:.1f}%", f"≥{MIN_SUBJECT_COVER*100:.0f}%", m["subject"] >= MIN_SUBJECT_COVER))
    out.append(("死黑面积", f"{m['dead_dark']*100:.1f}%", f"≤{MAX_DEAD_DARK*100:.0f}%", m["dead_dark"] <= MAX_DEAD_DARK))
    out.append(("灰阶层次", f"{m['tonal_std']:.0f}", f"≥{MIN_TONAL_STD}", m["tonal_std"] >= MIN_TONAL_STD))
    out.append(("主文案字高", f"{m['text_px']}px", f"≥{MIN_TEXT_PX}px", m["text_px"] >= MIN_TEXT_PX))
    out.append(("文字对比度", f"{m['contrast']:.1f}:1", f"≥{MIN_TEXT_CONTRAST}:1", m["contrast"] >= MIN_TEXT_CONTRAST))
    out.append(("高光占比", f"{m['edge_light']*100:.1f}%", f"≥{MIN_EDGE_LIGHT*100:.0f}%", m["edge_light"] >= MIN_EDGE_LIGHT))
    return [f"{'PASS' if ok else 'FAIL'}  {name}: {val}（要求 {need}）" for name, val, need, ok in out]


if __name__ == "__main__":
    if len(sys.argv) < 2:
        print(__doc__)
        raise SystemExit(1)
    total_fail = 0
    for p in sys.argv[1:]:
        print(f"\n=== {p}")
        try:
            rows = verdict(analyse(p))
        except Exception as exc:  # noqa: BLE001
            print(f"  ERROR {exc}")
            total_fail += 1
            continue
        for r in rows:
            print("  " + r)
        total_fail += sum(1 for r in rows if r.startswith("FAIL"))
    print(f"\n合计不达标项: {total_fail}")
    raise SystemExit(1 if total_fail else 0)
