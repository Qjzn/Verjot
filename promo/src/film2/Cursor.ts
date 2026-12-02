/**
 * 连续光标：不是关键帧之间直线飞跃，而是"目标 + 临界阻尼跟随"。
 *
 *  · 目标轨迹：关键点之间用 smoothstep 插值（连续速度）
 *  · 实际位置：对目标做临界阻尼跟随（永远不会瞬移，起停都有缓冲）
 *  · 拖尾：取 t − k·9ms 的历史位置，形成 22 个采样点的尾迹
 *  · 速度：给倾斜、拉伸、按下缩放提供依据
 */
export type Key = { t: number; x: number; y: number };

const smooth = (u: number) => u * u * (3 - 2 * u);

/** 每帧的目标位置（关键点之间 smoothstep） */
export function targetTrack(keys: Key[], frames: number, fps: number): { x: number; y: number }[] {
  const out: { x: number; y: number }[] = [];
  for (let f = 0; f < frames; f++) {
    const t = f / fps;
    let a = keys[0], b = keys[keys.length - 1];
    for (let i = 0; i < keys.length - 1; i++) {
      if (t >= keys[i].t && t <= keys[i + 1].t) { a = keys[i]; b = keys[i + 1]; break; }
    }
    const span = Math.max(0.001, b.t - a.t);
    const u = Math.min(1, Math.max(0, (t - a.t) / span));
    const e = smooth(u);
    out.push({ x: a.x + (b.x - a.x) * e, y: a.y + (b.y - a.y) * e });
  }
  return out;
}

/** 临界阻尼跟随：位置永远追着目标，不会瞬移 */
export function followTrack(targets: { x: number; y: number }[], stiffness = 0.14, damping = 0.76): { x: number; y: number }[] {
  const out: { x: number; y: number }[] = [];
  let x = targets[0]?.x ?? 0, y = targets[0]?.y ?? 0, vx = 0, vy = 0;
  for (const t of targets) {
    vx = vx * damping + (t.x - x) * stiffness;
    vy = vy * damping + (t.y - y) * stiffness;
    x += vx; y += vy;
    out.push({ x, y });
  }
  return out;
}

/** 每帧速度（像素/帧），用于倾斜与拉伸 */
export function speedTrack(pos: { x: number; y: number }[]): number[] {
  return pos.map((p, i) => {
    const q = pos[Math.max(0, i - 1)];
    return Math.hypot(p.x - q.x, p.y - q.y);
  });
}

/** 拖尾：往回取 k 帧，越远越淡 */
export function trail(pos: { x: number; y: number }[], i: number, samples = 18, step = 2): { x: number; y: number; a: number }[] {
  const out: { x: number; y: number; a: number }[] = [];
  for (let k = 1; k <= samples; k++) {
    const j = i - k * step;
    if (j < 0) break;
    out.push({ x: pos[j].x, y: pos[j].y, a: 0.22 * (1 - k / samples) });
  }
  return out;
}
