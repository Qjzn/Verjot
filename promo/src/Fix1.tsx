import { AbsoluteFill, Img, staticFile, useCurrentFrame } from "remotion";
import { T } from "./theme";

/**
 * 合格帧样张：同一画面，按闸门六项指标重做。
 *  · 主体放大到 30–40%（胶囊 1150px）
 *  · 暗场有灰阶：天花板暖光、桌面反光、产品轮廓光、前景虚化
 *  · 死黑压到 62% 以下，高光补到 6% 以上
 *  · 辅文提到 34px（Q11 辅助文字下限 32px）
 */
export const Fix1: React.FC = () => {
  const f = useCurrentFrame();
  const t = f / 120;
  const zoom = 1 + 0.02 * t;

  return (
    <AbsoluteFill style={{ background: "#191C23", overflow: "hidden" }}>
      {/* 1 · ambient: warm ceiling, cool floor bounce, mid-grey wall — three tonal zones, no dead black */}
      <AbsoluteFill
        style={{
          background:
            "radial-gradient(1400px 900px at 72% -6%, rgba(255,206,160,0.42) 0%, rgba(255,206,160,0.10) 38%, rgba(255,206,160,0) 62%)," +
            "radial-gradient(1100px 760px at 10% 108%, rgba(96,140,255,0.30) 0%, rgba(96,140,255,0) 62%)," +
            "linear-gradient(168deg, #2A303C 0%, #1C2029 46%, #12151B 100%)",
        }}
      />
      {/* 2a · a window: one genuinely bright source, out of focus */}
      <div style={{ position: "absolute", left: -360, top: -300, width: 900, height: 860, transform: "rotate(-18deg)", background: "radial-gradient(closest-side, rgba(255,246,232,0.85), rgba(255,236,210,0))", filter: "blur(70px)", opacity: 0.72 }} />
      <div style={{ position: "absolute", left: -150, top: -120, width: 330, height: 520, transform: "rotate(-18deg)", background: "linear-gradient(180deg, rgba(255,255,253,0.95) 0%, rgba(255,250,240,0.62) 70%, rgba(255,250,240,0) 100%)", filter: "blur(22px)", opacity: 0.8 }} />

      {/* 2 · a soft wall highlight behind the product: separates it from the field */}
      <div style={{ position: "absolute", right: -60, top: 60, width: 1180, height: 620, background: "radial-gradient(closest-side, rgba(255,222,184,0.16), rgba(255,222,184,0))", filter: "blur(38px)" }} />

      {/* 3 · the product, large, on a reflective surface, with a rim light */}
      <div style={{ position: "absolute", right: 248, top: 322, transform: `perspective(1900px) rotateY(-9deg) rotateX(5deg) scale(${zoom})`, transformStyle: "preserve-3d" }}>
        <div style={{ position: "relative", width: 1150 }}>
          <Img src={staticFile("stills/pill.png")} style={{ width: 1150, height: "auto", display: "block", filter: "drop-shadow(0 40px 60px rgba(0,0,0,0.55))" }} />
          {/* the clock the still carries a gap for */}
          <div style={{ position: "absolute", left: "48.89%", top: "23.53%", width: "18.01%", height: "32.13%", display: "flex", alignItems: "center", justifyContent: "center", fontFamily: T.num, fontSize: 36, fontWeight: 600, color: "#EDF1F7" }}>23:58</div>
          {/* specular: a narrow, genuinely bright run along the glass edge */}
          <div style={{ position: "absolute", left: "12%", right: "18%", top: "2.5%", height: 7, borderRadius: 8, background: "linear-gradient(90deg, rgba(255,255,255,0) 0%, rgba(255,255,255,0.92) 26%, rgba(255,255,255,0.98) 54%, rgba(255,255,255,0) 100%)", filter: "blur(1.5px)" }} />
          {/* rim light: a thin bright edge along the top-left of the glass */}
          <div style={{ position: "absolute", inset: 0, borderRadius: 62, background: "linear-gradient(155deg, rgba(255,255,255,0.30) 0%, rgba(255,255,255,0) 26%)", maskImage: "linear-gradient(155deg, black 0%, black 18%, transparent 34%)", WebkitMaskImage: "linear-gradient(155deg, black 0%, black 18%, transparent 34%)" }} />
        </div>
        {/* reflection + contact shadow */}
        <Img src={staticFile("stills/pill.png")} style={{ width: 1150, height: "auto", display: "block", marginTop: 12, transform: "scaleY(-1)", opacity: 0.30, filter: "blur(11px) saturate(0.7)", maskImage: "linear-gradient(180deg, rgba(0,0,0,0.9) 0%, rgba(0,0,0,0) 60%)", WebkitMaskImage: "linear-gradient(180deg, rgba(0,0,0,0.9) 0%, rgba(0,0,0,0) 60%)" }} />
      </div>

      {/* 3a · the desk catches the window light: a bright pool, the second tone anchor */}
      <div style={{ position: "absolute", right: 40, top: 470, width: 1500, height: 380, background: "radial-gradient(closest-side, rgba(255,240,222,0.28), rgba(255,240,222,0))", filter: "blur(46px)" }} />

      {/* 4 · the notice, resting on the same surface (Q9: it lands in a real slot, not floats) */}
      <div style={{ position: "absolute", right: 700, top: 636, filter: "drop-shadow(0 26px 44px rgba(0,0,0,0.45))" }}>
        <div style={{ width: 560, padding: "20px 24px 18px", borderRadius: 26, background: "rgba(38,42,51,0.94)", border: "1px solid rgba(255,255,255,0.10)", fontFamily: T.font }}>
          <div style={{ display: "flex", gap: 16, alignItems: "center" }}>
            <Img src={staticFile("stills/app-wecom.png")} style={{ width: 52, height: 52, borderRadius: 13 }} />
            <div>
              <div style={{ fontSize: 15, color: "rgba(230,236,246,0.62)", letterSpacing: 1 }}>企业微信</div>
              <div style={{ fontSize: 24, fontWeight: 700, color: "#F4F7FB", marginTop: 3 }}>产品评审改到 15:30</div>
              <div style={{ fontSize: 18, color: "rgba(230,236,246,0.66)", marginTop: 5 }}>张伟：会议室 3F-东</div>
            </div>
          </div>
        </div>
      </div>

      {/* 5 · copy: headline + a 34px note (Q11) */}
      <div style={{ position: "absolute", left: 132, top: 386 }}>
        <div style={{ display: "flex", fontFamily: T.font, fontWeight: 800, fontSize: 208, letterSpacing: -6, lineHeight: 1, color: "#FAFBFD", textShadow: "0 26px 60px rgba(0,0,0,0.45)" }}>会呼吸</div>
        <div style={{ marginTop: 30, fontFamily: T.font, fontSize: 34, letterSpacing: 3, color: "rgba(238,242,249,0.80)" }}>桌面顶上那一层，一直在，也不挡你</div>
      </div>

      {/* 6 · foreground: out-of-focus highlights create depth and lift the tonal range */}
      <div style={{ position: "absolute", left: -140, bottom: -60, width: 620, height: 380, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(255,196,140,0.34), rgba(255,196,140,0))", filter: "blur(64px)" }} />
      <div style={{ position: "absolute", right: 210, bottom: 40, width: 380, height: 260, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(96,140,255,0.26), rgba(96,140,255,0))", filter: "blur(48px)" }} />

      {/* 7 · finish: gentle vignette only at the corners, plus grain */}
      <AbsoluteFill style={{ background: "radial-gradient(128% 108% at 50% 48%, rgba(0,0,0,0) 52%, rgba(0,0,0,0.42) 100%)" }} />
      <AbsoluteFill style={{ opacity: 0.055, backgroundImage: "url(\"data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='120' height='120'><filter id='n'><feTurbulence type='fractalNoise' baseFrequency='0.9' numOctaves='2'/></filter><rect width='120' height='120' filter='url(%23n)' opacity='0.6'/></svg>\")", backgroundSize: "180px 180px" }} />
    </AbsoluteFill>
  );
};
