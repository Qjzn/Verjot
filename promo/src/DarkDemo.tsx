import { AbsoluteFill, Easing, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { T } from "./theme";

/**
 * 深色版演示（约 26 秒）· 不注入任何鼠标事件
 *
 * 岛的画面全部来自真机深色主题抓图：d-compact / d-toast / d-expanded / d-surprised / d-laugh。
 * 点击不画假光标，用岛自己的按下涟漪与形变来表达（这也是真机真实存在的反馈）。
 */
type Beat = { id: string; sec: number; island: "compact" | "toast" | "expanded" | "surprised" | "laugh"; badge?: number; cap?: string; press?: boolean; progress?: number };

const BEATS: Beat[] = [
  { id: "idle", sec: 2.4, island: "compact", cap: "" },
  { id: "n1", sec: 3.0, island: "toast", badge: 1, cap: "消息就显示在岛上，不弹第二个窗口" },
  { id: "rest1", sec: 1.4, island: "compact", badge: 1, cap: "两秒后自己收回，只留角标" },
  { id: "n3", sec: 3.0, island: "toast", badge: 3, cap: "多条消息只加数字，不刷屏" },
  { id: "press", sec: 0.5, island: "compact", badge: 3, cap: "", press: true },
  { id: "open", sec: 3.2, island: "expanded", badge: 3, cap: "点一下展开，内容都在岛里" },
  { id: "pet1", sec: 2.6, island: "surprised", cap: "鼠标靠近，它会看你" },
  { id: "pet2", sec: 2.6, island: "laugh", cap: "点一下，换个心情" },
  { id: "brand", sec: 4.0, island: "compact", cap: "" },
];

const START: number[] = [];
BEATS.reduce((a, b, i) => { START[i] = a; return a + b.sec; }, 0);
export const TOTAL = BEATS.reduce((a, b) => a + b.sec, 0);

const SRC = { compact: "d-compact", toast: "d-toast", expanded: "d-expanded", surprised: "d-surprised", laugh: "d-laugh" };
const W = { compact: 620, toast: 780, expanded: 1520, surprised: 620, laugh: 620 };

export const DarkDemo: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const s = frame / fps;

  const idx = Math.max(0, BEATS.findIndex((b, i) => s >= START[i] && s < START[i] + b.sec));
  const beat = BEATS[idx];
  const local = s - START[idx];

  // 岛的进出：每个状态都用弹簧落位
  const pop = spring({ frame: frame - START[idx] * fps, fps, config: { damping: 17, stiffness: 150, mass: 0.7 } });
  const scale = beat.island === "compact" ? 1 : 0.985 + 0.015 * pop;
  const rise = beat.island === "expanded" ? -8 + 8 * pop : 0;

  // 按下涟漪（真机里也有）
  const pressT = beat.press ? local / beat.sec : -1;
  const ripple = pressT >= 0 ? Math.min(1, pressT * 1.6) : -1;

  const caption = beat.cap;
  const capIn = interpolate(local, [0.15, 0.5], [0, 1], { extrapolateRight: "clamp" });
  const capOut = interpolate(local, [beat.sec - 0.45, beat.sec - 0.1], [1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });

  const brand = beat.id === "brand" ? interpolate(local, [0.2, 1.4], [0, 1], { extrapolateRight: "clamp" }) : 0;
  const darkBg = 1;

  return (
    <AbsoluteFill style={{ background: "#07080B", overflow: "hidden" }}>
      {/* 深色桌面：极低的亮度梯度 + 两团冷/暖光，保持"流体"感 */}
      <AbsoluteFill style={{ background: "linear-gradient(172deg, #14171D 0%, #0C0E13 46%, #07080B 100%)" }} />
      <AbsoluteFill style={{ background: "radial-gradient(1200px 820px at 76% -10%, rgba(90,130,255,0.20) 0%, rgba(90,130,255,0) 62%)" }} />
      <AbsoluteFill style={{ background: "radial-gradient(1000px 760px at 4% 108%, rgba(255,150,90,0.14) 0%, rgba(255,150,90,0) 60%)" }} />
      {/* 真实的深色文档窗口：给"岛在桌面之上"的上下文 */}
      <div style={{ position: "absolute", left: 250, top: 200, width: 1420, height: 540, borderRadius: 10, background: "#17191E", border: "1px solid rgba(255,255,255,0.07)", boxShadow: "0 40px 90px rgba(0,0,0,0.55)", overflow: "hidden", fontFamily: T.font }}>
        <div style={{ height: 38, background: "#202329", borderBottom: "1px solid rgba(255,255,255,0.06)", display: "flex", alignItems: "center", gap: 8, padding: "0 14px" }}>
          <div style={{ width: 10, height: 10, borderRadius: 5, background: "#3A3F49" }} />
          <div style={{ width: 10, height: 10, borderRadius: 5, background: "#3A3F49" }} />
          <div style={{ width: 10, height: 10, borderRadius: 5, background: "#3A3F49" }} />
          <div style={{ marginLeft: 12, fontSize: 12.5, color: "rgba(226,232,242,0.55)" }}>评审纪要.docx — Word</div>
        </div>
        <div style={{ padding: "34px 52px", color: "rgba(232,238,248,0.90)" }}>
          <div style={{ fontSize: 22, fontWeight: 700 }}>产品评审 · 12 月 2 日</div>
          <div style={{ marginTop: 16, fontSize: 15.5, lineHeight: 2.0, color: "rgba(232,238,248,0.78)" }}>
            一、岛体再轻一点，常驻 20 多 MB 内存<br />
            二、剪贴板里的图片要能直接粘回去，不用另存<br />
            三、会议录完自动归档，文件名带日期<br />
            四、通知直接用应用自己的 logo<br />
            五、气泡和通知都用同一套圆角与投影<br />
            六、主题要能跟着系统变<span style={{ opacity: Math.floor(frame / 16) % 2 ? 1 : 0, color: "#4C8DFF" }}>|</span>
          </div>
        </div>
      </div>

      {/* 岛：真机深色抓图 */}
      {!brand && (
        <div style={{ position: "absolute", left: 0, right: 0, top: 40, display: "flex", justifyContent: "center", transform: `scale(${scale}) translateY(${rise}px)`, filter: "drop-shadow(0 26px 60px rgba(0,0,0,0.66))" }}>
          <div style={{ position: "relative" }}>
            <Img src={staticFile(`stills/${SRC[beat.island]}.png`)} style={{ width: W[beat.island], height: "auto", display: "block" }} />
            {beat.badge ? (
              <div style={{ position: "absolute", right: -10, top: -8, minWidth: 26, height: 26, borderRadius: 13, background: "#FF453A", color: "#fff", fontFamily: T.num, fontSize: 14, fontWeight: 700, display: "flex", alignItems: "center", justifyContent: "center", padding: "0 6px", boxShadow: "0 6px 16px rgba(255,69,58,0.5)" }}>{beat.badge}</div>
            ) : null}
            {beat.progress !== undefined && (
              <div style={{ position: "absolute", left: "6%", right: "22%", bottom: 12, height: 4, borderRadius: 2, background: "rgba(255,255,255,0.14)" }}>
                <div style={{ width: `${beat.progress}%`, height: "100%", borderRadius: 2, background: "#4C8DFF" }} />
              </div>
            )}
            {ripple >= 0 && ripple < 1 && (
              <div style={{ position: "absolute", left: "50%", top: "50%", width: 120 + 160 * ripple, height: 120 + 160 * ripple, marginLeft: -(60 + 80 * ripple), marginTop: -(60 + 80 * ripple), borderRadius: "50%", border: `2px solid rgba(150,185,255,${0.5 * (1 - ripple)})` }} />
            )}
          </div>
        </div>
      )}

      {/* 字幕：只在动作发生时出现 */}
      {caption && (
        <div style={{ position: "absolute", left: 0, right: 0, bottom: 62, display: "flex", justifyContent: "center", opacity: Math.min(capIn, capOut) }}>
          <div style={{ fontFamily: T.font, fontSize: 34, letterSpacing: 2, color: "rgba(238,243,250,0.92)", background: "rgba(8,10,14,0.82)", padding: "14px 28px", borderRadius: 14, border: "1px solid rgba(255,255,255,0.07)", backdropFilter: "blur(6px)" }}>{caption}</div>
        </div>
      )}

      {/* 落版 */}
      {brand > 0 && (
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", opacity: brand }}>
          <div style={{ fontFamily: T.font, textAlign: "center" }}>
            <div style={{ fontSize: 118, fontWeight: 800, color: "#FAFBFD", letterSpacing: -1 }}>岛记</div>
            <div style={{ marginTop: 16, fontSize: 34, color: "rgba(238,243,250,0.86)", letterSpacing: 6 }}>轻量 · 高效 · 顺滑</div>
            <div style={{ marginTop: 12, fontSize: 23, color: "rgba(226,234,246,0.58)", letterSpacing: 2 }}>常驻 20 多 MB · 所有数据只在本机</div>
          </div>
        </AbsoluteFill>
      )}

      {/* 收尾暗角 + 颗粒 */}
      <AbsoluteFill style={{ background: "radial-gradient(130% 110% at 50% 44%, rgba(0,0,0,0) 58%, rgba(0,0,0,0.52) 100%)" }} />
      <AbsoluteFill style={{ opacity: 0.05, backgroundImage: "url(\"data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='120' height='120'><filter id='n'><feTurbulence type='fractalNoise' baseFrequency='0.9' numOctaves='2'/></filter><rect width='120' height='120' filter='url(%23n)' opacity='0.6'/></svg>\")", backgroundSize: "180px 180px" }} />
    </AbsoluteFill>
  );
};
