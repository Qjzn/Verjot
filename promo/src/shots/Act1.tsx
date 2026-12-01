import { AbsoluteFill, Easing, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { T } from "../theme";

/**
 * 幕 1 · 10 s（300 帧）｜ 它在，它不挡你
 *
 * 想清楚的四件事：
 *  ① 光只从画外来（无光锥/窗格），保持定帧的舞台感
 *  ② 一个连续变形：胶囊原地变宽、再变高（宽先高后，与真机录制一致），不是"弹出一个新窗口"
 *  ③ 内容在同一个容器里被揭开（宽度过半才露出页签与列表），所以看不出"换图"
 *  ④ 光标只做一次有目的的点击：进入 → 悬停 → 按下（涟漪）→ 变形
 */
const CARD = { logo: "app-wecom", app: "企业微信", title: "产品评审改到 15:30", body: "张伟：会议室 3F-东" };
const ROWS = [
  { k: "text", v: "下周一定稿：把灵动岛的交互再做顺一点" },
  { k: "img", v: "" },
  { k: "url", v: "github.com/Qjzn/Verjot/releases/tag/v1.0.0" },
  { k: "file", v: "会议纪要.docx · 数据.xlsx" },
];

export const Act1: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();

  const T_NOTICE = 1.0, T_CURSOR = 1.8, T_PRESS = 2.35, T_MORPH = 2.6, T_ROWS = 3.15, T_COPY = 5.4;

  const appear = interpolate(frame, [0, 0.7 * fps], [0, 1], { extrapolateRight: "clamp" });

  // 变形：宽度先走、高度后走（真机顺序），带轻微过冲回落
  const mw = spring({ frame: frame - T_MORPH * fps, fps, config: { damping: 20, stiffness: 90, mass: 1.1 }, durationInFrames: 55 });
  const mh = spring({ frame: frame - (T_MORPH + 0.35) * fps, fps, config: { damping: 22, stiffness: 80, mass: 1.1 }, durationInFrames: 60 });
  const W = 740 + 470 * mw;
  const H = 186 + 392 * mh;

  const content = interpolate(mw, [0.55, 0.95], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const tabs = interpolate(mw, [0.7, 1.0], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const rows = interpolate(frame, [T_ROWS * fps, (T_ROWS + 0.9) * fps], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const copy = interpolate(frame, [T_COPY * fps, (T_COPY + 0.7) * fps], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });

  const cardOut = interpolate(mw, [0.18, 0.62], [1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const notice = spring({ frame: frame - T_NOTICE * fps, fps, config: { damping: 17, stiffness: 110, mass: 0.9 } });

  const curIn = interpolate(frame, [T_CURSOR * fps, (T_CURSOR + 0.55) * fps], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp", easing: Easing.bezier(0.3, 0, 0.2, 1) });
  const cx = 1720 - 300 * curIn;
  const cy = 690 - 350 * curIn;
  const press = interpolate(frame, [T_PRESS * fps, T_PRESS * fps + 4, T_PRESS * fps + 12], [0, 1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const ripple = interpolate(frame, [T_PRESS * fps, T_PRESS * fps + 16], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const cursorVisible = frame > T_CURSOR * fps && frame < (T_MORPH + 0.45) * fps;

  return (
    <AbsoluteFill style={{ background: "#0E1015", overflow: "hidden" }}>
      <AbsoluteFill style={{ background: "linear-gradient(166deg, #303646 0%, #222731 34%, #171A21 66%, #101317 100%)" }} />
      <AbsoluteFill style={{ background: "radial-gradient(1600px 1200px at 104% -16%, rgba(255,252,247,0.92) 0%, rgba(255,247,234,0.44) 24%, rgba(255,242,224,0) 56%)" }} />
      <AbsoluteFill style={{ background: "radial-gradient(1100px 820px at -6% 108%, rgba(104,148,255,0.22) 0%, rgba(104,148,255,0) 58%)" }} />

      <div style={{ position: "absolute", right: 40, top: 40, width: 1760, height: 800, background: "radial-gradient(closest-side, rgba(255,248,236,0.30), rgba(255,248,236,0))", filter: "blur(62px)", opacity: appear }} />

      {/* 岛体：同一个容器，胶囊 → 面板 */}
      <div
        style={{
          position: "absolute",
          right: 300,
          top: 176,
          width: W,
          height: H,
          opacity: appear,
          transform: `perspective(2100px) rotateY(-6deg) rotateX(3deg) scale(${1 - 0.03 * press})`,
          borderRadius: mh > 0.02 ? 44 : 999,
          overflow: "hidden",
          background: "linear-gradient(178deg, rgba(13,14,18,0.97) 0%, rgba(7,8,11,0.99) 100%)",
          boxShadow: "0 44px 70px rgba(0,0,0,0.62), inset 0 1px 0 rgba(255,255,255,0.18)",
        }}
      >
        <Img src={staticFile("stills/pill.png")} style={{ position: "absolute", left: 0, top: 0, width: 760, height: "auto", opacity: 1 - Math.min(1, content * 1.6) }} />

        <div style={{ position: "absolute", inset: 0, opacity: content }}>
          <div style={{ position: "absolute", left: 30, top: 24, display: "flex", gap: 9, alignItems: "center", opacity: tabs, transform: `translateY(${(1 - tabs) * -8}px)` }}>
            {["通知", "会议", "对话", "剪贴板", "速记"].map((label) => {
              const on = label === "剪贴板";
              return (
                <div key={label} style={{
                  fontFamily: T.font, fontSize: 18, padding: "8px 15px", borderRadius: 999,
                  color: on ? "#12151C" : "rgba(240,245,252,0.88)",
                  background: on ? "#E9EDF5" : "rgba(255,255,255,0.10)",
                  border: on ? "none" : "1px solid rgba(255,255,255,0.08)",
                  fontWeight: on ? 700 : 500,
                }}>{label}</div>
              );
            })}
          </div>
          <div style={{ position: "absolute", right: 30, top: 31, fontFamily: T.num, fontSize: 21, color: "rgba(232,238,248,0.62)" }}>23:58</div>

          <div style={{ position: "absolute", left: 30, right: 30, top: 88 }}>
            {ROWS.map((row, i) => {
              const p = interpolate(rows, [i * 0.18, i * 0.18 + 0.4], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
              return (
                <div key={row.k} style={{ display: "flex", alignItems: "center", gap: 16, height: 88, opacity: p, transform: `translateY(${(1 - p) * 14}px)`, borderBottom: "1px solid rgba(255,255,255,0.06)", fontFamily: T.font }}>
                  {row.k === "img"
                    ? <Img src={staticFile("stills/sticky.png")} style={{ width: 120, height: 70, objectFit: "cover", borderRadius: 10 }} />
                    : <div style={{ width: 44, height: 44, borderRadius: 11, background: "rgba(255,255,255,0.08)" }} />}
                  <div style={{ fontSize: 21, color: "rgba(240,244,250,0.92)", whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis" }}>{row.v}</div>
                  <div style={{ marginLeft: "auto", fontSize: 14, color: "rgba(226,232,242,0.42)" }}>{row.k === "file" ? "文件" : row.k === "img" ? "图片" : "文本"}</div>
                </div>
              );
            })}
          </div>
        </div>

        <div style={{ position: "absolute", left: "8%", right: "16%", top: 8, height: 12, borderRadius: 12, background: "linear-gradient(90deg, rgba(255,255,255,0) 0%, rgba(255,255,255,0.96) 24%, rgba(255,255,255,1) 62%, rgba(255,255,255,0) 100%)", filter: "blur(3px)", opacity: 0.9 }} />
      </div>

      {/* 通知卡：贴着岛体下沿 */}
      <div style={{ position: "absolute", right: 830, top: 468 + 40 * (1 - notice) + 60 * (1 - cardOut), opacity: notice * cardOut, transform: `translateY(${(1 - notice) * -24}px)`, filter: "drop-shadow(0 24px 44px rgba(0,0,0,0.5))" }}>
        <div style={{ width: 520, padding: "19px 23px 17px", borderRadius: 24, background: "rgba(50,55,66,0.96)", border: "1px solid rgba(255,255,255,0.17)", fontFamily: T.font }}>
          <div style={{ display: "flex", gap: 15, alignItems: "center" }}>
            <Img src={staticFile(`stills/${CARD.logo}.png`)} style={{ width: 50, height: 50, borderRadius: 13 }} />
            <div>
              <div style={{ fontSize: 15, color: "rgba(236,242,251,0.66)", letterSpacing: 1 }}>{CARD.app}</div>
              <div style={{ fontSize: 24, fontWeight: 700, color: "#F8FAFD", marginTop: 3 }}>{CARD.title}</div>
              <div style={{ fontSize: 19, color: "rgba(236,242,251,0.72)", marginTop: 4 }}>{CARD.body}</div>
            </div>
          </div>
        </div>
      </div>

      {/* 文案 */}
      <div style={{ position: "absolute", left: 112, bottom: 108, opacity: copy, transform: `translateY(${(1 - copy) * 18}px)` }}>
        <div style={{ display: "flex", fontFamily: T.font, fontWeight: 800, fontSize: 168, letterSpacing: -4, lineHeight: 1, color: "#FDFEFF", textShadow: "0 22px 52px rgba(0,0,0,0.42)" }}>会呼吸</div>
        <div style={{ marginTop: 24, fontFamily: T.font, fontSize: 34, letterSpacing: 3, color: "rgba(243,247,253,0.86)" }}>桌面顶上那一层，一直在，也不挡你</div>
      </div>

      {cursorVisible && (
        <>
          <div style={{ position: "absolute", left: cx, top: cy, filter: "drop-shadow(0 10px 20px rgba(0,0,0,0.55))" }}>
            <svg width="40" height="52" viewBox="0 0 34 44">
              <path d="M2 2 L2 32 L10 24 L16 38 L23 35 L17 21 L28 20 Z" fill="#FFFFFF" stroke="#0E1015" strokeWidth="2" strokeLinejoin="round" />
            </svg>
          </div>
          {ripple > 0 && ripple < 1 && (
            <div style={{ position: "absolute", left: cx - 58, top: cy - 58, width: 116, height: 116, borderRadius: "50%", border: `2px solid rgba(150,190,255,${0.6 * (1 - ripple)})`, transform: `scale(${0.4 + ripple * 1.25})` }} />
          )}
        </>
      )}

      <div style={{ position: "absolute", left: -200, top: -160, width: 660, height: 500, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(255,214,170,0.20), rgba(255,214,170,0))", filter: "blur(72px)" }} />
      <AbsoluteFill style={{ background: "radial-gradient(138% 118% at 54% 44%, rgba(0,0,0,0) 62%, rgba(0,0,0,0.34) 100%)" }} />
      <AbsoluteFill style={{ opacity: 0.05, backgroundImage: "url(\"data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='120' height='120'><filter id='n'><feTurbulence type='fractalNoise' baseFrequency='0.9' numOctaves='2'/></filter><rect width='120' height='120' filter='url(%23n)' opacity='0.6'/></svg>\")", backgroundSize: "180px 180px" }} />
    </AbsoluteFill>
  );
};
