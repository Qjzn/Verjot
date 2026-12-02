import { AbsoluteFill, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { T } from "./theme";

/**
 * 岛记 · 产品演示（状态序列版）
 *
 * 每一屏都是深色液态玻璃主题下的真机状态抓图，按功能顺序走一遍：
 * 收起 → 通知 → 通知页 → 剪贴板 → 速记 → 会议 → 下载 → 设置（主题切换）→ 表情。
 * 不拼接假 UI，不做时间轴推测；节奏按"看得清"来定。
 */
const S = (n: string) => staticFile(`stills/${n}.png`);

type Card = { img: string; w: number; title: string; sub: string; hold: number };
const CARDS: Card[] = [
  { img: "d-compact", w: 380, title: "默认收起", sub: "只占屏幕顶部一条，眼睛与时间常驻", hold: 4.2 },
  { img: "d-toast", w: 560, title: "通知：就在岛上", sub: "应用自己的 logo、标题、正文，不弹第二个窗口", hold: 5.4 },
  { img: "s-notify", w: 1120, title: "通知页：一屏看完", sub: "按应用筛选、一键已读清空，点一条直达会话", hold: 6.4 },
  { img: "s-clip", w: 1120, title: "剪贴板：四类都收", sub: "文本 / 截图 / 链接 / 文件，点一下回到光标处", hold: 6.2 },
  { img: "s-note", w: 1120, title: "速记：像便签一样快", sub: "贴图自动缩到纸宽，加粗与列表随手改", hold: 6.2 },
  { img: "s-meeting", w: 1120, title: "会议：录音与计时", sub: "麦克风 + 电脑声音双轨，结束后自动归档", hold: 6.4 },
  { img: "toast-progress", w: 560, title: "下载：进度在岛上", sub: "不用切窗口，完成后点一下就打开", hold: 4.6 },
  { img: "s-settings", w: 1120, title: "设置：主题与外观", sub: "液态玻璃 / 半透明 / 深色，跟着系统走", hold: 6.4 },
  { img: "d-surprised", w: 380, title: "它还有点小性格", sub: "靠近会看你，点一下换个心情", hold: 3.4 },
];
const FADE = 0.55;
const START: number[] = [];
CARDS.reduce((a, c, i) => { START[i] = a; return a + c.hold; }, 0);
export const DEMO_TOTAL = CARDS.reduce((a, c) => a + c.hold, 0) + 5.5;   // + 落版

export const DemoFilm: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const s = frame / fps;

  let idx = CARDS.findIndex((c, i) => s >= START[i] && s < START[i] + c.hold);
  const inBrand = idx === -1;
  if (inBrand) idx = CARDS.length - 1;
  const card = CARDS[idx];
  const local = s - START[idx];

  const enter = spring({ frame: frame - Math.floor(START[idx] * fps), fps, config: { damping: 20, stiffness: 120, mass: 0.9 } });
  const leave = interpolate(local, [card.hold - FADE, card.hold], [1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const opacity = Math.min(1, enter * 1.2) * (idx === CARDS.length - 1 ? leave : leave);
  const scale = 0.985 + 0.015 * enter;

  const t = Math.min(1, s / DEMO_TOTAL);
  const brand = interpolate(s, [DEMO_TOTAL - 5.5, DEMO_TOTAL - 4.2], [0, 1], { extrapolateRight: "clamp" });

  return (
    <AbsoluteFill style={{ background: "#080A0E", overflow: "hidden" }}>
      {/* 深色桌面底：暖冷两团光，保持"液态"的呼吸 */}
      <AbsoluteFill style={{ background: "linear-gradient(168deg, #171B22 0%, #0D1015 48%, #070809 100%)" }} />
      <AbsoluteFill style={{ background: `radial-gradient(1100px 760px at ${72 + 4 * Math.sin(t * 6)}% ${6 + 3 * Math.cos(t * 5)}%, rgba(88,128,255,0.18) 0%, rgba(88,128,255,0) 62%)` }} />
      <AbsoluteFill style={{ background: "radial-gradient(900px 700px at 6% 104%, rgba(255,150,90,0.13) 0%, rgba(255,150,90,0) 58%)" }} />

      {!inBrand && (
        <AbsoluteFill style={{ opacity, transform: `scale(${scale})` }}>
          <div style={{ position: "absolute", left: 0, right: 0, top: 128, display: "flex", justifyContent: "center", filter: "drop-shadow(0 28px 64px rgba(0,0,0,0.6))" }}>
            <Img src={S(card.img)} style={{ width: card.w, height: "auto", display: "block" }} />
          </div>
          <div style={{ position: "absolute", left: 120, bottom: 132, maxWidth: 900 }}>
            <div style={{ fontFamily: T.font, fontSize: 15, letterSpacing: 6, color: "rgba(150,175,215,0.7)" }}>{String(idx + 1).padStart(2, "0")} / {String(CARDS.length).padStart(2, "0")}</div>
            <div style={{ fontFamily: T.font, fontSize: 46, fontWeight: 800, color: "#F6F9FD", marginTop: 10, letterSpacing: 0.5 }}>{card.title}</div>
            <div style={{ fontFamily: T.font, fontSize: 24, color: "rgba(226,234,246,0.62)", marginTop: 10 }}>{card.sub}</div>
          </div>
        </AbsoluteFill>
      )}

      {brand > 0 && (
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", opacity: brand }}>
          <div style={{ fontFamily: T.font, textAlign: "center" }}>
            <div style={{ fontSize: 116, fontWeight: 800, color: "#FAFBFD", letterSpacing: -1 }}>岛记</div>
            <div style={{ marginTop: 16, fontSize: 32, color: "rgba(238,243,250,0.86)", letterSpacing: 6 }}>轻量 · 高效 · 顺滑</div>
            <div style={{ marginTop: 12, fontSize: 21, color: "rgba(226,234,246,0.58)", letterSpacing: 2 }}>常驻 20 多 MB · 所有数据只在本机</div>
          </div>
        </AbsoluteFill>
      )}

      <AbsoluteFill style={{ background: "radial-gradient(130% 110% at 50% 44%, rgba(0,0,0,0) 56%, rgba(0,0,0,0.55) 100%)" }} />
    </AbsoluteFill>
  );
};
