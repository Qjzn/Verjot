import { AbsoluteFill, Img, staticFile, useCurrentFrame } from "remotion";
import { T } from "./theme";

/**
 * 概念帧：岛活在桌面之上（不是黑舞台）。
 * 一台正在写文档的电脑：浅色壁纸 + 文档窗口 + 任务栏，岛压在内容之上，一条企微消息刚落下。
 * 目的只有一个——让人一眼看出"这是电脑上的灵动岛"，而不是"一个悬浮窗"。
 */
export const Desktop1: React.FC = () => {
  const f = useCurrentFrame();
  const blink = Math.floor(f / 15) % 2 === 0;

  return (
    <AbsoluteFill style={{ background: "#DDE5F0", overflow: "hidden" }}>
      {/* 壁纸：Win11 式的柔光渐变 */}
      <AbsoluteFill style={{ background: "radial-gradient(1200px 800px at 18% 12%, #EAF1FB 0%, #D7E2F2 46%, #C6D4E8 100%)" }} />
      <div style={{ position: "absolute", right: -180, top: -160, width: 900, height: 900, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(120,170,255,0.35), rgba(120,170,255,0))", filter: "blur(60px)" }} />
      <div style={{ position: "absolute", left: -120, bottom: -220, width: 780, height: 780, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(255,190,150,0.28), rgba(255,190,150,0))", filter: "blur(60px)" }} />

      {/* 文档窗口：用户正在写东西 */}
      <div style={{ position: "absolute", left: 210, top: 150, width: 1080, height: 720, borderRadius: 14, background: "#FFFFFF", boxShadow: "0 40px 80px rgba(24,40,72,0.22), 0 2px 0 rgba(255,255,255,0.9) inset", overflow: "hidden" }}>
        <div style={{ height: 46, background: "#F6F8FB", borderBottom: "1px solid #E6EBF3", display: "flex", alignItems: "center", padding: "0 16px", gap: 8 }}>
          <div style={{ width: 12, height: 12, borderRadius: 6, background: "#FF5F57" }} />
          <div style={{ width: 12, height: 12, borderRadius: 6, background: "#FEBC2E" }} />
          <div style={{ width: 12, height: 12, borderRadius: 6, background: "#28C840" }} />
          <div style={{ marginLeft: 18, fontFamily: T.font, fontSize: 15, color: "#5A6478" }}>评审纪要.md — Typora</div>
        </div>
        <div style={{ padding: "34px 44px" }}>
          <div style={{ fontFamily: T.font, fontSize: 34, fontWeight: 800, color: "#1A1F29" }}>产品评审 · 12 月 2 日</div>
          <div style={{ marginTop: 18, fontFamily: T.font, fontSize: 20, color: "#4A5464", lineHeight: 1.9 }}>
            一、岛体再轻一点，常驻控制在 70MB 以内。<br />
            二、剪贴板里的图片要能直接粘回去，不用另存。<br />
            三、会议录完自动归档，文件名带日期，方便检索<span style={{ opacity: blink ? 1 : 0 }}>|</span>
          </div>
          <div style={{ marginTop: 22, display: "flex", flexDirection: "column", gap: 14 }}>
            {[880, 960, 640].map((w, i) => (
              <div key={i} style={{ height: 16, borderRadius: 8, background: "#EDF1F7", width: w }} />
            ))}
          </div>
        </div>
      </div>

      {/* 第二个窗口：聊天，露出一角，暗示"多个应用同时在跑" */}
      <div style={{ position: "absolute", right: 120, top: 380, width: 560, height: 460, borderRadius: 14, background: "rgba(255,255,255,0.94)", boxShadow: "0 34px 70px rgba(24,40,72,0.20)", overflow: "hidden" }}>
        <div style={{ height: 40, background: "#F2F5FA", display: "flex", alignItems: "center", padding: "0 14px", fontFamily: T.font, fontSize: 14, color: "#5A6478" }}>项目群 · 8 人</div>
        {[0, 1, 2].map((i) => (
          <div key={i} style={{ display: "flex", gap: 12, padding: "16px 18px", alignItems: "flex-start" }}>
            <div style={{ width: 34, height: 34, borderRadius: 17, background: ["#C9D8F5", "#F3D5C0", "#D5E8D4"][i] }} />
            <div style={{ flex: 1 }}>
              <div style={{ height: 12, width: 90, borderRadius: 6, background: "#E4EAF2" }} />
              <div style={{ height: 12, width: 260 - i * 40, borderRadius: 6, background: "#EEF2F8", marginTop: 9 }} />
            </div>
          </div>
        ))}
      </div>

      {/* 任务栏 */}
      <div style={{ position: "absolute", left: 0, right: 0, bottom: 0, height: 54, background: "rgba(246,249,253,0.86)", backdropFilter: "blur(18px)", borderTop: "1px solid rgba(210,220,235,0.9)", display: "flex", alignItems: "center", justifyContent: "center", gap: 14 }}>
        {[0, 1, 2, 3, 4].map((i) => (
          <div key={i} style={{ width: 30, height: 30, borderRadius: 8, background: i === 4 ? "#2E6BFF" : "#C9D4E4", opacity: i === 4 ? 1 : 0.85 }} />
        ))}
      </div>

      {/* ── 岛：压在内容之上，带投影，一条消息刚落下 */}
      <div style={{ position: "absolute", left: "50%", top: 42, transform: "translateX(-50%)", display: "flex", flexDirection: "column", alignItems: "center", gap: 10 }}>
        <div style={{ position: "relative", filter: "drop-shadow(0 22px 34px rgba(10,16,28,0.34))" }}>
          <Img src={staticFile("stills/pill.png")} style={{ width: 470, height: "auto", display: "block" }} />
          <div style={{ position: "absolute", left: "48.89%", top: "23.53%", width: "18.01%", height: "32.13%", display: "flex", alignItems: "center", justifyContent: "center", fontFamily: T.num, fontSize: 15, fontWeight: 600, color: "#EDF1F8" }}>23:58</div>
        </div>
        {/* 消息卡：从岛下沿展开 */}
        <div style={{ width: 470, padding: "14px 18px 14px", borderRadius: 20, background: "rgba(20,22,28,0.96)", boxShadow: "0 20px 40px rgba(10,16,28,0.30)", border: "1px solid rgba(255,255,255,0.10)", fontFamily: T.font, display: "flex", gap: 13, alignItems: "center" }}>
          <Img src={staticFile("stills/app-wecom.png")} style={{ width: 38, height: 38, borderRadius: 10 }} />
          <div style={{ flex: 1 }}>
            <div style={{ fontSize: 13, color: "rgba(236,242,251,0.62)" }}>企业微信 · 现在</div>
            <div style={{ fontSize: 18, fontWeight: 700, color: "#F7FAFD", marginTop: 2 }}>产品评审改到 15:30</div>
          </div>
          <div style={{ width: 22, height: 22, borderRadius: 11, background: "#FF453A", color: "#fff", fontSize: 13, fontWeight: 700, display: "flex", alignItems: "center", justifyContent: "center" }}>2</div>
        </div>
      </div>
    </AbsoluteFill>
  );
};
