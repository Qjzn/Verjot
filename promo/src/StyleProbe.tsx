import { AbsoluteFill, Img, staticFile } from "remotion";
import { Dots, Ft, Grain, T } from "./theme";

/** Four visual themes, same content, so the choice is about look, not about what is shown. */
export type Variant = "a" | "b" | "c" | "d";

const CAPTION = { kicker: "02 / 通知", l1: "通知来了，", l2: "看一眼就够" };

const Kicker: React.FC<{ color: string; text: string }> = ({ color, text }) => (
  <div style={{ position: "absolute", top: 76, left: 88, fontFamily: T.font, fontSize: 22, letterSpacing: 3, color }}>{text}</div>
);

const Island: React.FC<{ width: number; style?: React.CSSProperties }> = ({ width, style }) => (
  <Img src={staticFile("stills/notify.png")} style={{ width, height: "auto", ...style }} />
);

export const StyleProbe: React.FC<{ variant?: Variant }> = ({ variant = "a" }) => {
  if (variant === "a") {
    // 暖白纸感 — Notion / Linear 的明快
    return (
      <AbsoluteFill style={{ background: T.paper }}>
        <Dots />
        <Kicker color={T.accent} text={CAPTION.kicker} />
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center" }}>
          <Island width={820} style={{ filter: "drop-shadow(0 30px 58px rgba(16,20,28,0.20))" }} />
        </AbsoluteFill>
        <div style={{ position: "absolute", bottom: 108, left: 0, right: 0, textAlign: "center", fontFamily: T.font }}>
          <div style={{ fontSize: 38, color: T.inkSoft }}>{CAPTION.l1}</div>
          <div style={{ fontSize: 58, fontWeight: 800, color: T.ink, marginTop: 8 }}>{CAPTION.l2}</div>
        </div>
        <Grain />
      </AbsoluteFill>
    );
  }
  if (variant === "b") {
    // 深色玻璃 — Apple 发布会
    return (
      <AbsoluteFill style={{ background: "radial-gradient(1100px 720px at 50% 38%, #1B2233 0%, #0A0D13 72%)" }}>
        <div style={{ position: "absolute", left: "50%", top: 300, width: 900, height: 420, transform: "translate(-50%,-50%)", background: "radial-gradient(closest-side, rgba(80,140,255,0.28), rgba(0,0,0,0))", filter: "blur(20px)" }} />
        <Kicker color="rgba(160,196,255,0.85)" text={CAPTION.kicker} />
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center" }}>
          <Island width={820} style={{ filter: "drop-shadow(0 40px 80px rgba(0,0,0,0.65))" }} />
        </AbsoluteFill>
        <div style={{ position: "absolute", bottom: 108, left: 0, right: 0, textAlign: "center", fontFamily: T.font }}>
          <div style={{ fontSize: 38, color: "rgba(214,224,240,0.66)" }}>{CAPTION.l1}</div>
          <div style={{ fontSize: 58, fontWeight: 800, color: "#F5F8FC", marginTop: 8 }}>{CAPTION.l2}</div>
        </div>
        <Grain opacity={0.07} />
      </AbsoluteFill>
    );
  }
  if (variant === "c") {
    // 科技渐变 — 蓝紫网格，年轻、动感
    return (
      <AbsoluteFill style={{ background: "linear-gradient(160deg, #1B1F4B 0%, #3B2B6B 45%, #7A3B7A 100%)" }}>
        <div style={{ position: "absolute", inset: 0, backgroundImage: "linear-gradient(rgba(255,255,255,0.06) 1px, transparent 1px), linear-gradient(90deg, rgba(255,255,255,0.06) 1px, transparent 1px)", backgroundSize: "72px 72px", maskImage: "radial-gradient(80% 70% at 50% 40%, black 40%, transparent 100%)" }} />
        <div style={{ position: "absolute", right: -160, top: -120, width: 620, height: 620, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(255,122,69,0.45), rgba(255,0,0,0))", filter: "blur(10px)" }} />
        <Kicker color="rgba(255,255,255,0.8)" text={CAPTION.kicker} />
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center" }}>
          <Island width={820} style={{ filter: "drop-shadow(0 30px 70px rgba(0,0,0,0.55))" }} />
        </AbsoluteFill>
        <div style={{ position: "absolute", bottom: 108, left: 0, right: 0, textAlign: "center", fontFamily: T.font }}>
          <div style={{ fontSize: 38, color: "rgba(255,255,255,0.72)" }}>{CAPTION.l1}</div>
          <div style={{ fontSize: 58, fontWeight: 800, color: "#FFFFFF", marginTop: 8 }}>{CAPTION.l2}</div>
        </div>
        <Grain opacity={0.06} />
      </AbsoluteFill>
    );
  }
  // 编辑杂志 — 大量留白、左对齐大字、一条暖橙细线
  return (
    <AbsoluteFill style={{ background: "#EFEAE0" }}>
      <div style={{ position: "absolute", inset: 0, background: "linear-gradient(90deg, rgba(20,24,31,0.04) 0%, rgba(20,24,31,0) 40%)" }} />
      <div style={{ position: "absolute", left: 96, top: 86, display: "flex", alignItems: "center", gap: 16 }}>
        <div style={{ width: 54, height: 6, background: T.warm }} />
        <div style={{ fontFamily: T.font, fontSize: 22, letterSpacing: 4, color: "#8A8578" }}>{CAPTION.kicker}</div>
      </div>
      <div style={{ position: "absolute", left: 96, top: 168, fontFamily: T.font, color: "#1A1D24" }}>
        <div style={{ fontSize: 92, fontWeight: 800, letterSpacing: -2, lineHeight: 1.08 }}>通知来了，</div>
        <div style={{ fontSize: 92, fontWeight: 800, letterSpacing: -2, lineHeight: 1.08 }}>看一眼就够</div>
        <div style={{ fontSize: 26, color: "#6B6A62", marginTop: 22, maxWidth: 520, lineHeight: 1.7 }}>
          微信、企业微信、系统通知，收进桌面顶上的一层。真实应用图标，未读计数，一键清空。
        </div>
      </div>
      <div style={{ position: "absolute", right: 90, bottom: 96 }}>
        <Island width={780} style={{ filter: "drop-shadow(0 26px 50px rgba(26,29,36,0.24))" }} />
      </div>
      <Grain opacity={0.045} />
    </AbsoluteFill>
  );
};
