import { AbsoluteFill, Video, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { T } from "./theme";

/**
 * 岛记 · 真机交互片（TourFilm）
 *
 * 素材：artifacts/tour/interaction.mp4 —— ffmpeg ddagrab 录的桌面合成画面（含真实光标）。
 * 每一段都是「同一段连续录像」的不同取景：不切戏、不换场景，只推近、只换焦点。
 * 语法取自 OpenMotion 的 hidden-feature-demo：钩子 → 推近到控件 → 按住可见 → 落在结果。
 */
const S = (n: string) => staticFile(n);

type Seg = {
  from: number; dur: number;          // 源视频时间（秒）
  crop: [number, number, number, number]; // x, y, w, h（源为 1920×1080）
  chip: string; cap: string;
};

const SEGS: Seg[] = [
  { from: 0.8,  dur: 3.0, crop: [0, 0, 1920, 1080],        chip: "01 形态",   cap: "收起时只有 200×36，就在屏幕最上面" },
  { from: 2.0,  dur: 3.4, crop: [680, 0, 560, 320],        chip: "02 通知",   cap: "消息落在岛上，不弹第二个窗口" },
  { from: 5.8,  dur: 3.6, crop: [680, 0, 560, 320],        chip: "02 通知",   cap: "多条消息只加数字，不刷屏" },
  { from: 10.8, dur: 3.6, crop: [310, 0, 1300, 900],       chip: "03 通知页", cap: "展开：四条通知一屏看完" },
  { from: 13.2, dur: 3.2, crop: [310, 0, 1300, 900],       chip: "04 剪贴板", cap: "剪贴板：文本 / 截图 / 链接 / 文件" },
  { from: 15.4, dur: 3.0, crop: [310, 0, 1300, 900],       chip: "05 速记",   cap: "速记：贴图自动缩放到纸宽" },
  { from: 17.4, dur: 6.6, crop: [310, 0, 1300, 900],       chip: "06 会议",   cap: "会议：录音、计时、波形都在岛上" },
  { from: 29.4, dur: 3.4, crop: [680, 0, 560, 320],        chip: "07 下载",   cap: "下载：进度在岛上，不用切窗口" },
  { from: 34.2, dur: 2.4, crop: [310, 0, 1300, 900],       chip: "08 设置",   cap: "设置：液态玻璃 · 深色主题" },
];

const START: number[] = [];
const BODY = SEGS.reduce((a, s, i) => { START[i] = a; return a + s.dur; }, 0);
export const TOUR_TOTAL = BODY + 4.2;

export const TourFilm: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const s = frame / fps;

  let idx = SEGS.findIndex((g, i) => s >= START[i] && s < START[i] + g.dur);
  const brand = idx === -1;
  if (brand) idx = SEGS.length - 1;
  const seg = SEGS[idx];
  const local = s - START[idx];

  // 每段：从 1.0 推到 1.06，只推不摇（hidden-feature-demo 的 push-in）
  const push = 1 + 0.06 * Math.min(1, local / Math.max(0.8, seg.dur - 0.4));
  const [cx, cy, cw, ch] = seg.crop;
  const scale = 1920 / cw;
  const enter = spring({ frame: frame - Math.floor(START[idx] * fps), fps, config: { damping: 22, stiffness: 130, mass: 0.9 } });
  const out = interpolate(local, [seg.dur - 0.35, seg.dur], [1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const brandIn = interpolate(s, [BODY, BODY + 1.2], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });

  return (
    <AbsoluteFill style={{ background: "#08090C", overflow: "hidden" }}>
      {!brand && (
        <AbsoluteFill style={{ opacity: Math.min(1, enter * 1.3) * out }}>
          {/* 取景窗口：整段录像的不同裁切，连续、不切戏 */}
          <div style={{ position: "absolute", inset: 0, overflow: "hidden" }}>
            <div
              style={{
                position: "absolute",
                width: 1920 * scale,
                height: 1080 * scale,
                left: -cx * scale,
                top: -cy * scale + 34,
                transform: `scale(${push})`,
                transformOrigin: "50% 22%",
              }}
            >
              <Video
                src={S("tour.mp4")}
                startFrom={Math.round(seg.from * fps)}
                endAt={Math.round((seg.from + seg.dur) * fps)}
                muted
                style={{ width: 1920 * scale, height: 1080 * scale }}
              />
            </div>
          </div>

          {/* 只压顶部与底部的暗角，保证字幕可读 */}
          <AbsoluteFill style={{ background: "linear-gradient(180deg, rgba(6,8,12,0.55) 0%, rgba(6,8,12,0) 18%, rgba(6,8,12,0) 62%, rgba(6,8,12,0.86) 100%)" }} />

          <div style={{ position: "absolute", left: 110, bottom: 96 }}>
            <div style={{ display: "inline-block", fontFamily: T.font, fontSize: 17, letterSpacing: 3, color: "rgba(180,205,245,0.9)", background: "rgba(10,14,20,0.72)", border: "1px solid rgba(255,255,255,0.09)", padding: "7px 14px", borderRadius: 8 }}>{seg.chip}</div>
            <div style={{ fontFamily: T.font, fontSize: 44, fontWeight: 800, color: "#F6F9FD", marginTop: 14, textShadow: "0 4px 24px rgba(0,0,0,0.7)" }}>{seg.cap}</div>
          </div>

          <div style={{ position: "absolute", right: 110, bottom: 104, fontFamily: T.num, fontSize: 15, color: "rgba(200,215,235,0.45)", letterSpacing: 2 }}>
            {String(idx + 1).padStart(2, "0")} / {String(SEGS.length).padStart(2, "0")}
          </div>
        </AbsoluteFill>
      )}

      {brandIn > 0 && (
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", background: "radial-gradient(900px 640px at 50% 46%, #12161D 0%, #06080C 100%)", opacity: brandIn }}>
          <div style={{ fontFamily: T.font, textAlign: "center" }}>
            <div style={{ fontSize: 112, fontWeight: 800, color: "#FAFBFD", letterSpacing: -1 }}>岛记</div>
            <div style={{ marginTop: 14, fontSize: 30, color: "rgba(238,243,250,0.86)", letterSpacing: 6 }}>轻量 · 高效 · 顺滑</div>
            <div style={{ marginTop: 12, fontSize: 20, color: "rgba(226,234,246,0.56)", letterSpacing: 2 }}>所有数据只在本机 · 收起时 200×36</div>
          </div>
        </AbsoluteFill>
      )}
    </AbsoluteFill>
  );
};
