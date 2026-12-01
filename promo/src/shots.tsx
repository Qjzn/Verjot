import { AbsoluteFill, Easing, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { BEAT, Dots, Gloss, Grain, Still, T, useEnter, usePulse } from "./theme";

const Center: React.FC<{ children: React.ReactNode; style?: React.CSSProperties }> = ({ children, style }) => (
  <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", ...style }}>{children}</AbsoluteFill>
);

/* ───────────────────────────── 01 · wordmark: each character springs, an accent line draws under it */
export const Wordmark: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const chars = ["岛", "记"];
  const line = interpolate(frame, [22, 46], [0, 1], { extrapolateRight: "clamp", easing: Easing.bezier(0.2, 0.9, 0.2, 1) });
  const sub = interpolate(frame, [34, 52], [0, 1], { extrapolateRight: "clamp" });
  return (
    <AbsoluteFill style={{ background: T.paper }}>
      <Dots />
      <Center style={{ flexDirection: "column" }}>
        <div style={{ display: "flex", gap: 6, fontFamily: T.font, fontWeight: 800, fontSize: 230, color: T.ink, letterSpacing: -6 }}>
          {chars.map((c, i) => {
            const s = spring({ frame: frame - i * 5, fps, config: { damping: 12, stiffness: 160, mass: 0.6 } });
            if (s <= 0) return null;
            return (
              <span key={c} style={{ display: "inline-block", transform: `translateY(${(1 - s) * 90}px) scale(${0.72 + s * 0.28})`, opacity: Math.min(1, s * 1.6) }}>
                {c}
              </span>
            );
          })}
        </div>
        <div style={{ marginTop: 26, width: 430 * line, height: 8, borderRadius: 8, background: `linear-gradient(90deg, ${T.accent}, ${T.warm})` }} />
        <div style={{ marginTop: 30, fontFamily: T.font, fontSize: 34, letterSpacing: 10, color: T.inkSoft, opacity: sub }}>
          灵动岛 · Windows 桌面伴侣
        </div>
      </Center>
      <Grain />
    </AbsoluteFill>
  );
};

/* ───────────────────────────── 02 · the pill drops in, three real notices fan out */
const CARDS = [
  { icon: "app-chrome", name: "Chrome", title: "下载完成", body: "Verjot-1.0.0.0.zip · 75.6 MB", dx: -430, dy: 210, rot: -7 },
  { icon: "app-wechat", name: "微信", title: "项目群 · 3 条新消息", body: "李工 @你 看一下接口文档", dx: 0, dy: 300, rot: 0 },
  { icon: "app-wecom", name: "企业微信", title: "产品评审改到 15:30", body: "张伟：会议室 3F-东", dx: 430, dy: 210, rot: 7 },
];

export const Drop: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const drop = spring({ frame, fps, config: { damping: 11, stiffness: 110, mass: 0.9 }, durationInFrames: 30 });
  const title = interpolate(frame, [4, 20], [0, 1], { extrapolateRight: "clamp" });
  return (
    <AbsoluteFill style={{ background: `linear-gradient(180deg, ${T.paper} 0%, #F1EEE6 100%)` }}>
      <Dots />
      <div style={{ position: "absolute", top: 96, left: 0, right: 0, textAlign: "center", fontFamily: T.font, fontWeight: 700, fontSize: 40, color: T.inkSoft, opacity: title }}>
        通知直接落在桌面顶上
      </div>
      <AbsoluteFill style={{ alignItems: "center", justifyContent: "flex-start" }}>
        <div
          style={{
            marginTop: -40 + drop * 150,
            opacity: Math.min(1, drop * 2),
            filter: `drop-shadow(0 ${10 + 26 * drop}px ${20 + 40 * drop}px rgba(16,20,28,${0.18 + 0.12 * drop}))`,
          }}
        >
          <Still name="pill" width={560} />
        </div>
        {CARDS.map((c, i) => {
          const s = spring({ frame: frame - 12 - i * 5, fps, config: { damping: 13, stiffness: 95, mass: 0.8 } });
          if (s <= 0) return null;
          return (
            <div
              key={c.name}
              style={{
                position: "absolute",
                top: 300 + c.dy * 0.25,
                left: `calc(50% + ${c.dx * s}px)`,
                transform: `translate(-50%, ${c.dy * (1 - s)}px) scale(${0.86 + 0.14 * s}) rotate(${c.rot * s}deg)`,
                opacity: s,
                width: 470,
                padding: "20px 24px",
                display: "flex",
                gap: 18,
                alignItems: "center",
                background: "rgba(255,255,255,0.92)",
                border: "1px solid rgba(20,24,31,0.07)",
                borderRadius: 26,
                boxShadow: "0 18px 44px rgba(16,20,28,0.16)",
                fontFamily: T.font,
              }}
            >
              <Img src={staticFile(`stills/${c.icon}.png`)} style={{ width: 56, height: 56, borderRadius: 14 }} />
              <div>
                <div style={{ fontSize: 22, fontWeight: 700, color: T.ink }}>{c.title}</div>
                <div style={{ fontSize: 18, color: T.inkSoft, marginTop: 4 }}>{c.body}</div>
              </div>
            </div>
          );
        })}
      </AbsoluteFill>
      <Grain />
    </AbsoluteFill>
  );
};

/* ───────────────────────────── 03 · the panel morphs up and its rows land one by one */
export const Morph: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const grow = spring({ frame, fps, config: { damping: 15, stiffness: 90, mass: 0.9 } });
  const tilt = interpolate(grow, [0, 1], [9, 0]);
  const reveal = interpolate(frame, [6, 30], [0, 1], { extrapolateRight: "clamp", easing: Easing.bezier(0.16, 1, 0.3, 1) });
  const label = interpolate(frame, [30, 46], [0, 1], { extrapolateRight: "clamp" });
  return (
    <AbsoluteFill style={{ background: T.paperDeep }}>
      <Dots color="rgba(20,24,31,0.06)" />
      <Center>
        <div
          style={{
            transform: `perspective(1600px) rotateX(${tilt}deg) translateY(${(1 - grow) * 60}px) scale(${0.9 + 0.1 * grow})`,
            clipPath: `inset(${(1 - reveal) * 46}% ${(1 - reveal) * 12}% ${(1 - reveal) * 22}% ${(1 - reveal) * 12}% round ${28 + (1 - reveal) * 30}px)`,
            filter: "drop-shadow(0 34px 60px rgba(16,20,28,0.20))",
            position: "relative",
          }}
        >
          <Still name="clip" width={760} />
          <Gloss start={20} dur={34} opacity={0.35} />
        </div>
      </Center>
      <div style={{ position: "absolute", bottom: 108, left: 0, right: 0, textAlign: "center", fontFamily: T.font, fontWeight: 700, fontSize: 38, color: T.inkSoft, opacity: label }}>
        点一下胶囊 · 通知、剪贴板、速记、会议都在里面
      </div>
      <Grain />
    </AbsoluteFill>
  );
};

/* ───────────────────────────── 04 · the paper rises in 3D and settles */
export const Paper: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const s = spring({ frame, fps, config: { damping: 14, stiffness: 80, mass: 1 } });
  const ry = interpolate(s, [0, 1], [-26, -6]);
  const rx = interpolate(s, [0, 1], [16, 2]);
  const shadow = interpolate(s, [0, 1], [0.10, 0.28]);
  return (
    <AbsoluteFill style={{ background: `radial-gradient(1200px 700px at 50% 40%, #FBFAF6 0%, #EAE6DC 100%)` }}>
      <Dots color="rgba(20,24,31,0.05)" />
      <Center>
        <div
          style={{
            transform: `perspective(1800px) rotateX(${rx}deg) rotateY(${ry}deg) translateY(${(1 - s) * 120}px) scale(${0.86 + 0.14 * s})`,
            filter: `drop-shadow(0 40px 70px rgba(16,20,28,${shadow}))`,
            opacity: Math.min(1, s * 1.4),
          }}
        >
          <Still name="sticky" width={720} />
        </div>
      </Center>
      <div style={{ position: "absolute", top: 96, left: 0, right: 0, textAlign: "center", fontFamily: T.font, fontWeight: 800, fontSize: 46, color: T.ink, opacity: interpolate(frame, [8, 26], [0, 1], { extrapolateRight: "clamp" }) }}>
        灵感来了，30 秒写完
      </div>
      <Grain />
    </AbsoluteFill>
  );
};

/* ───────────────────────────── 05 · the recording ring pulses on the beat, the counter runs */
export const Pulse: React.FC = () => {
  const frame = useCurrentFrame();
  const pulse = usePulse();
  const seconds = Math.min(42, Math.floor(interpolate(frame, [8, 150], [0, 42], { extrapolateRight: "clamp" })));
  const mm = String(Math.floor(seconds / 60)).padStart(2, "0");
  const ss = String(seconds % 60).padStart(2, "0");
  return (
    <AbsoluteFill style={{ background: `linear-gradient(160deg, #101521 0%, #1A2233 100%)` }}>
      <Dots color="rgba(255,255,255,0.06)" />
      <Center>
        <div style={{ position: "relative", transform: `scale(${1 + 0.02 * pulse})` }}>
          <div style={{ position: "absolute", inset: -30, borderRadius: 60, border: `3px solid rgba(255,90,70,${0.25 + 0.35 * pulse})`, transform: `scale(${1 + 0.05 * (1 - pulse)})` }} />
          <div style={{ position: "absolute", inset: -62, borderRadius: 80, border: `2px solid rgba(255,90,70,${0.10 + 0.20 * pulse})`, transform: `scale(${1 + 0.09 * (1 - pulse)})` }} />
          <Still name="meeting" width={760} style={{ filter: "drop-shadow(0 30px 60px rgba(0,0,0,0.45))" }} />
        </div>
      </Center>
      <div style={{ position: "absolute", bottom: 96, left: 0, right: 0, display: "flex", justifyContent: "center", gap: 26, alignItems: "center" }}>
        <div style={{ width: 18, height: 18, borderRadius: 9, background: "#FF5A46", opacity: 0.4 + 0.6 * pulse }} />
        <div style={{ fontFamily: T.num, fontSize: 76, fontWeight: 300, color: "#F4F7FB", letterSpacing: 4, fontVariantNumeric: "tabular-nums" }}>
          {mm}:{ss}
        </div>
        <div style={{ fontFamily: T.font, fontSize: 30, color: "rgba(244,247,251,0.62)" }}>会议录音中</div>
      </div>
      <Grain opacity={0.06} />
    </AbsoluteFill>
  );
};

/* ───────────────────────────── 06 · a download advances: gloss sweep, counter, crossfade of three states */
export const Progress: React.FC = () => {
  const frame = useCurrentFrame();
  const states = ["progress1", "progress2", "progress3"];
  const idx = frame < 30 ? 0 : frame < 60 ? 1 : 2;
  const pct = Math.round(interpolate(frame, [0, 89], [18, 93], { extrapolateRight: "clamp" }));
  return (
    <AbsoluteFill style={{ background: `linear-gradient(180deg, #F7F5F0 0%, #EFEDE6 100%)` }}>
      <Dots />
      <Center style={{ flexDirection: "column", gap: 34 }}>
        <div style={{ fontFamily: T.num, fontSize: 120, fontWeight: 250, color: T.ink, fontVariantNumeric: "tabular-nums", letterSpacing: -2 }}>
          {pct}
          <span style={{ fontSize: 54, color: T.inkSoft, fontWeight: 400 }}>%</span>
        </div>
        <div style={{ position: "relative", filter: "drop-shadow(0 18px 36px rgba(16,20,28,0.18))" }}>
          <Still name={states[idx]} width={560} />
          <Gloss start={idx * 30 + 4} dur={26} opacity={0.55} />
        </div>
        <div style={{ width: 560, height: 10, borderRadius: 10, background: "rgba(20,24,31,0.10)", overflow: "hidden" }}>
          <div style={{ width: `${interpolate(frame, [0, 89], [18, 93], { extrapolateRight: "clamp" })}%`, height: "100%", background: `linear-gradient(90deg, ${T.accent}, ${T.warm})` }} />
        </div>
        <div style={{ fontFamily: T.font, fontSize: 30, color: T.inkSoft }}>复制 · 下载 · 解压，进度就在岛上</div>
      </Center>
      <Grain />
    </AbsoluteFill>
  );
};

/* ───────────────────────────── 07 · one diagonal wipe carries the whole product from light to dark */
export const ThemeWipe: React.FC = () => {
  const frame = useCurrentFrame();
  const p = interpolate(frame, [12, 60], [0, 1], { extrapolateRight: "clamp", easing: Easing.bezier(0.7, 0, 0.3, 1) });
  const wipe = `polygon(0 0, ${p * 130}% 0, ${p * 130 - 30}% 100%, 0 100%)`;
  const label = interpolate(frame, [4, 22], [0, 1], { extrapolateRight: "clamp" });
  return (
    <AbsoluteFill style={{ background: T.paper }}>
      <Dots />
      <Center>
        <Still name="clip-light" width={720} style={{ filter: "drop-shadow(0 26px 50px rgba(16,20,28,0.16))" }} />
      </Center>
      <AbsoluteFill style={{ background: `linear-gradient(160deg, #0E1118 0%, #1A2233 100%)`, clipPath: wipe }}>
        <Dots color="rgba(255,255,255,0.07)" />
        <Center>
          <Still name="clip" width={720} style={{ filter: "drop-shadow(0 26px 50px rgba(0,0,0,0.45))" }} />
        </Center>
      </AbsoluteFill>
      <div style={{ position: "absolute", top: 92, left: 0, right: 0, textAlign: "center", fontFamily: T.font, fontWeight: 800, fontSize: 44, color: p > 0.5 ? "#F4F7FB" : T.ink, opacity: label }}>
        深色亮色，都好看
      </div>
      <Grain />
    </AbsoluteFill>
  );
};

/* ───────────────────────────── 08 · the feature wall: four stills drift apart, four words land on the beat */
export const Wall: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const drift = interpolate(frame, [0, 89], [0, 1], { extrapolateRight: "clamp" });
  const words = ["通知", "剪贴板", "速记", "会议"];
  const items = [
    { name: "notify", x: -430, y: -170, w: 470 },
    { name: "clip", x: 400, y: -150, w: 470 },
    { name: "sticky", x: -420, y: 210, w: 380 },
    { name: "meeting", x: 410, y: 220, w: 470 },
  ];
  return (
    <AbsoluteFill style={{ background: T.paper }}>
      <Dots color="rgba(20,24,31,0.06)" />
      {items.map((it, i) => {
        const s = spring({ frame: frame - i * 4, fps, config: { damping: 16, stiffness: 70, mass: 1 } });
        return (
          <div
            key={it.name}
            style={{
              position: "absolute",
              left: `calc(50% + ${it.x + (i % 2 ? -14 : 14) * drift}px)`,
              top: `calc(50% + ${it.y - 10 * drift}px)`,
              transform: `translate(-50%, -50%) scale(${0.9 + 0.1 * s})`,
              opacity: 0.95 * s,
              filter: `drop-shadow(0 22px 44px rgba(16,20,28,${0.12 + 0.06 * drift}))`,
            }}
          >
            <Still name={it.name} width={it.w} />
          </div>
        );
      })}
      <AbsoluteFill style={{ alignItems: "center", justifyContent: "center" }}>
        <div style={{ display: "flex", gap: 26, fontFamily: T.font, fontWeight: 800, fontSize: 64, color: T.ink }}>
          {words.map((w, i) => {
            const s = spring({ frame: frame - 4 - i * 6, fps, config: { damping: 12, stiffness: 170, mass: 0.6 } });
            return (
              <span key={w} style={{ opacity: s, transform: `translateY(${(1 - s) * 26}px)`, color: i % 2 ? T.warm : T.accent }}>
                {w}
              </span>
            );
          })}
        </div>
      </AbsoluteFill>
      <Grain />
    </AbsoluteFill>
  );
};

/* ───────────────────────────── 09 · the island collapses to a dot, the dot opens into the card */
export const End: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const collapse = interpolate(frame, [0, 26], [1, 0.06], { extrapolateRight: "clamp", easing: Easing.bezier(0.6, 0, 0.4, 1) });
  const open = spring({ frame: frame - 26, fps, config: { damping: 16, stiffness: 90, mass: 0.9 } });
  const cardW = 260 + 460 * open;
  const cardH = 260 * open + 300 * open;
  const name = spring({ frame: frame - 42, fps, config: { damping: 14, stiffness: 120 } });
  const tag = interpolate(frame, [58, 76], [0, 1], { extrapolateRight: "clamp" });
  const foot = interpolate(frame, [70, 86], [0, 1], { extrapolateRight: "clamp" });
  const ringP = interpolate(frame, [30, 78], [0, 1], { extrapolateRight: "clamp" });
  return (
    <AbsoluteFill style={{ background: `radial-gradient(900px 620px at 50% 45%, #1B2231 0%, #0B0E14 100%)` }}>
      <Dots color="rgba(255,255,255,0.05)" />
      <Center>
        <div style={{ position: "relative", display: "flex", alignItems: "center", justifyContent: "center" }}>
          <div style={{ position: "absolute", width: 300 + 620 * ringP, height: 300 + 620 * ringP, borderRadius: "50%", border: `2px solid rgba(127,178,255,${0.30 * (1 - ringP)})`, transform: `scale(${0.6 + ringP * 0.8})` }} />
          <div
            style={{
              width: Math.max(56, cardW * collapse + cardW * open * (1 - collapse)),
              height: Math.max(56, cardH),
              borderRadius: 44,
              background: "linear-gradient(160deg, rgba(255,255,255,0.96) 0%, rgba(244,246,250,0.92) 100%)",
              boxShadow: "0 40px 90px rgba(0,0,0,0.45)",
              display: "flex",
              flexDirection: "column",
              alignItems: "center",
              justifyContent: "center",
              overflow: "hidden",
              opacity: 0.2 + 0.8 * Math.min(1, open * 1.4),
            }}
          >
            <div style={{ fontFamily: T.font, fontSize: 104, fontWeight: 800, color: T.ink, letterSpacing: -2, opacity: name, transform: `translateY(${(1 - name) * 18}px)` }}>岛记</div>
            <div style={{ fontFamily: T.font, fontSize: 30, color: T.inkSoft, marginTop: 12, letterSpacing: 6, opacity: tag }}>轻量 · 高效 · 顺滑</div>
          </div>
        </div>
      </Center>
      <div style={{ position: "absolute", bottom: 96, left: 0, right: 0, textAlign: "center", fontFamily: T.font, fontSize: 26, color: "rgba(220,228,240,0.62)", opacity: foot }}>
        v1.0.0 · 所有数据只在本机
      </div>
      <Grain opacity={0.06} />
    </AbsoluteFill>
  );
};
