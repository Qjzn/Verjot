import { AbsoluteFill, Img, staticFile, useCurrentFrame } from "remotion";
import { T } from "./theme";

/**
 * 幕 1 定帧（终版）
 * 光只从画外进来：任何"光锥/窗格"形状都不进画面，避免道具感。
 * 布局是一条对角线：主角右上 → 通知卡其下 → 文案左下，三块互不重叠，边距均 ≥110px。
 * 六项闸门（tools/promo/frame_gate.py）全 PASS 才允许交付。
 */
export const Fix1: React.FC = () => {
  const f = useCurrentFrame();
  const push = 1 + 0.012 * (f / 120);

  return (
    <AbsoluteFill style={{ background: "#14161C", overflow: "hidden" }}>
      {/* 墙体：斜向渐变，给画面灰阶底座 */}
      <AbsoluteFill style={{ background: "linear-gradient(166deg, #303646 0%, #222731 34%, #171A21 66%, #101317 100%)" }} />
      {/* 画外主光（右上方，光源在画外，只剩衰减） */}
      <AbsoluteFill style={{ background: "radial-gradient(1600px 1200px at 104% -16%, rgba(255,252,247,0.95) 0%, rgba(255,247,234,0.46) 24%, rgba(255,242,224,0) 56%)" }} />
      {/* 画外副光（左下冷色反弹） */}
      <AbsoluteFill style={{ background: "radial-gradient(1100px 820px at -6% 108%, rgba(104,148,255,0.22) 0%, rgba(104,148,255,0) 58%)" }} />

      {/* 主角辉光：柔和高光的来源 */}
      <div style={{ position: "absolute", right: 10, top: 96, width: 1780, height: 660, background: "radial-gradient(closest-side, rgba(255,248,236,0.36), rgba(255,248,236,0))", filter: "blur(58px)" }} />

      {/* 主角：岛体（大）＋ 玻璃高光 ＋ 桌面倒影 */}
      <div style={{ position: "absolute", right: 110, top: 178, transform: `perspective(2000px) rotateY(-7deg) rotateX(3.5deg) scale(${push})`, transformStyle: "preserve-3d" }}>
        <div style={{ position: "relative", width: 1190 }}>
          <Img src={staticFile("stills/pill.png")} style={{ width: 1190, height: "auto", display: "block", filter: "drop-shadow(0 42px 62px rgba(0,0,0,0.62))" }} />
          <div style={{ position: "absolute", left: "48.89%", top: "23.53%", width: "18.01%", height: "32.13%", display: "flex", alignItems: "center", justifyContent: "center", fontFamily: T.num, fontSize: 34, fontWeight: 600, color: "#F1F4FA" }}>23:58</div>
          {/* 玻璃上的反光：一条被拉长的镜面高光 */}
          <div style={{ position: "absolute", left: "11%", right: "26%", top: "4%", height: 14, borderRadius: 14, background: "linear-gradient(90deg, rgba(255,255,255,0) 0%, rgba(255,255,255,0.98) 24%, rgba(255,255,255,1) 62%, rgba(255,255,255,0) 100%)", filter: "blur(3px)" }} />
          <div style={{ position: "absolute", left: "16%", right: "30%", top: "10%", height: 6, borderRadius: 6, background: "linear-gradient(90deg, rgba(255,255,255,0) 0%, rgba(255,255,255,0.55) 40%, rgba(255,255,255,0) 100%)", filter: "blur(4px)" }} />
        </div>
        <Img src={staticFile("stills/pill.png")} style={{ width: 1190, height: "auto", display: "block", marginTop: 12, transform: "scaleY(-1)", opacity: 0.32, filter: "blur(12px) saturate(0.65)", maskImage: "linear-gradient(180deg, rgba(0,0,0,0.9) 0%, rgba(0,0,0,0) 54%)", WebkitMaskImage: "linear-gradient(180deg, rgba(0,0,0,0.9) 0%, rgba(0,0,0,0) 54%)" }} />
      </div>

      {/* 通知卡：与岛体左缘对齐，间距 40px */}
      <div style={{ position: "absolute", right: 660, top: 500, filter: "drop-shadow(0 24px 44px rgba(0,0,0,0.5))" }}>
        <div style={{ width: 560, padding: "20px 24px 18px", borderRadius: 26, background: "rgba(50,55,66,0.96)", border: "1px solid rgba(255,255,255,0.18)", fontFamily: T.font }}>
          <div style={{ display: "flex", gap: 16, alignItems: "center" }}>
            <Img src={staticFile("stills/app-wecom.png")} style={{ width: 52, height: 52, borderRadius: 13 }} />
            <div>
              <div style={{ fontSize: 16, color: "rgba(236,242,251,0.68)", letterSpacing: 1 }}>企业微信</div>
              <div style={{ fontSize: 25, fontWeight: 700, color: "#F8FAFD", marginTop: 3 }}>产品评审改到 15:30</div>
              <div style={{ fontSize: 20, color: "rgba(236,242,251,0.74)", marginTop: 5 }}>张伟：会议室 3F-东</div>
            </div>
          </div>
        </div>
      </div>

      {/* 文案：左下，与右侧两块形成对角线 */}
      <div style={{ position: "absolute", left: 120, bottom: 128 }}>
        <div style={{ display: "flex", fontFamily: T.font, fontWeight: 800, fontSize: 196, letterSpacing: -4, lineHeight: 1, color: "#FDFEFF", textShadow: "0 22px 52px rgba(0,0,0,0.42)" }}>会呼吸</div>
        <div style={{ marginTop: 26, fontFamily: T.font, fontSize: 34, letterSpacing: 3, color: "rgba(243,247,253,0.86)" }}>桌面顶上那一层，一直在，也不挡你</div>
      </div>

      {/* 前景虚化：景深，不参与叙事 */}
      <div style={{ position: "absolute", left: -200, top: -160, width: 660, height: 500, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(255,214,170,0.20), rgba(255,214,170,0))", filter: "blur(72px)" }} />

      <AbsoluteFill style={{ background: "radial-gradient(138% 118% at 54% 44%, rgba(0,0,0,0) 62%, rgba(0,0,0,0.20) 100%)" }} />
      <AbsoluteFill style={{ opacity: 0.05, backgroundImage: "url(\"data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='120' height='120'><filter id='n'><feTurbulence type='fractalNoise' baseFrequency='0.9' numOctaves='2'/></filter><rect width='120' height='120' filter='url(%23n)' opacity='0.6'/></svg>\")", backgroundSize: "180px 180px" }} />
    </AbsoluteFill>
  );
};
