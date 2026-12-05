import React from "react";
import {
  AbsoluteFill,
  Img,
  Sequence,
  Easing,
  interpolate,
  spring,
  staticFile,
  useCurrentFrame,
  useVideoConfig,
} from "remotion";

const FPS = 30;
const FONT = '"Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", sans-serif';
const INK = "#F4F6FB";
const SUB = "#9AA6C4";
const ACCENT = "#8B7BFF";
const BG0 = "#0A0C12";
const BG1 = "#12162A";

/* ------------------------------------------------------------------ atoms */

const Bg: React.FC<{ hue?: number }> = ({ hue = 0 }) => {
  const f = useCurrentFrame();
  const drift = interpolate(f, [0, 2670], [0, 360]);
  return (
    <AbsoluteFill
      style={{
        background: `radial-gradient(1200px 700px at ${50 + Math.sin(drift / 60) * 8}% ${
          34 + Math.cos(drift / 90) * 6
        }%, ${hue ? "rgba(120,96,255,0.20)" : "rgba(70,96,180,0.20)"}, transparent 70%), linear-gradient(180deg, ${BG1}, ${BG0})`,
      }}
    />
  );
};

const Fade: React.FC<{ children: React.ReactNode; dur: number; hold?: number }> = ({ children, dur, hold }) => {
  const f = useCurrentFrame();
  const o = interpolate(f, [0, 14, dur - 14, dur], [0, 1, 1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const y = interpolate(f, [0, 18], [26, 0], { easing: Easing.out(Easing.cubic), extrapolateRight: "clamp" });
  return <AbsoluteFill style={{ opacity: o, transform: `translateY(${y}px)` }}>{children}</AbsoluteFill>;
};

const Caption: React.FC<{ kicker: string; title: string; sub?: string; align?: "left" | "center"; top?: number }> = ({
  kicker,
  title,
  sub,
  align = "left",
  top = 620,
}) => {
  const f = useCurrentFrame();
  const { fps } = useVideoConfig();
  const a = spring({ frame: f, fps, config: { damping: 200 } });
  const b = spring({ frame: f - 6, fps, config: { damping: 200 } });
  const c = spring({ frame: f - 12, fps, config: { damping: 200 } });
  const x = align === "center" ? 0 : interpolate(a, [0, 1], [-40, 0]);
  return (
    <div style={{ position: "absolute", top, left: align === "center" ? 0 : 150, right: align === "center" ? 0 : 150, textAlign: align, fontFamily: FONT }}>
      <div style={{ opacity: a, transform: `translateX(${x}px)`, color: ACCENT, fontSize: 30, letterSpacing: 6, fontWeight: 600 }}>
        {kicker}
      </div>
      <div style={{ opacity: b, color: INK, fontSize: 76, fontWeight: 800, lineHeight: 1.12, marginTop: 12 }}>{title}</div>
      {sub ? <div style={{ opacity: c, color: SUB, fontSize: 34, marginTop: 18, lineHeight: 1.4 }}>{sub}</div> : null}
    </div>
  );
};

/** A product screenshot: rounded, shadowed, springing in, slowly breathing. */
const Shot: React.FC<{
  src: string;
  width: number;
  top?: number;
  left?: number;
  delay?: number;
  zoom?: [number, number];
  from?: "bottom" | "right" | "top";
}> = ({ src, width, top = 150, left, delay = 0, zoom = [1, 1.05], from = "bottom" }) => {
  const f = useCurrentFrame();
  const { fps } = useVideoConfig();
  const p = spring({ frame: f - delay, fps, config: { damping: 18, mass: 0.8 } });
  const s = interpolate(f, [0, 400], zoom, { extrapolateRight: "clamp" });
  const off = from === "bottom" ? [0, 90] : from === "right" ? [140, 0] : [0, -90];
  return (
    <div
      style={{
        position: "absolute",
        top,
        left: left ?? (1920 - width) / 2,
        width,
        opacity: interpolate(p, [0, 0.6], [0, 1], { extrapolateRight: "clamp" }),
        transform: `translate(${interpolate(p, [0, 1], off)}px) scale(${s})`,
        transformOrigin: "center top",
      }}
    >
      <Img src={staticFile(src)} style={{ width: "100%", display: "block", filter: "drop-shadow(0 40px 80px rgba(0,0,0,0.55))" }} />
    </div>
  );
};

/** The island itself, pinned to the top of the frame in every scene after it lands. */
const Island: React.FC<{ src?: string; scale?: number }> = ({ src = "stills/state-compact.png", scale = 1 }) => {
  const f = useCurrentFrame();
  const { fps } = useVideoConfig();
  const p = spring({ frame: f, fps, config: { damping: 16, mass: 0.7 } });
  return (
    <div style={{ position: "absolute", top: 34, left: 0, right: 0, display: "flex", justifyContent: "center" }}>
      <Img
        src={staticFile(src)}
        style={{ width: 420 * scale, opacity: interpolate(p, [0, 1], [0, 1]), transform: `translateY(${interpolate(p, [0, 1], [-60, 0])}px)` }}
      />
    </div>
  );
};

const Chip: React.FC<{ text: string; delay: number; x: number; y: number }> = ({ text, delay, x, y }) => {
  const f = useCurrentFrame();
  const { fps } = useVideoConfig();
  const p = spring({ frame: f - delay, fps, config: { damping: 14 } });
  return (
    <div
      style={{
        position: "absolute",
        left: x,
        top: y,
        opacity: p,
        transform: `translateY(${interpolate(p, [0, 1], [30, 0])}px) scale(${interpolate(p, [0, 1], [0.9, 1])})`,
        padding: "14px 26px",
        borderRadius: 999,
        background: "rgba(255,255,255,0.07)",
        border: "1px solid rgba(255,255,255,0.14)",
        color: INK,
        fontFamily: FONT,
        fontSize: 30,
        fontWeight: 600,
      }}
    >
      {text}
    </div>
  );
};

/* ------------------------------------------------------------------ scenes */

// 1 · the pain: a desktop drowning in notifications
const Chaos: React.FC = () => {
  const f = useCurrentFrame();
  const cards = [
    { icon: "stills/app-wechat.png", t: "微信 · 项目群", b: "3 条新消息", x: 180, y: 180, d: 6 },
    { icon: "stills/app-wecom.png", t: "企业微信", b: "李工 @了你", x: 980, y: 120, d: 14 },
    { icon: "stills/app-chrome.png", t: "Chrome", b: "素材包.zip 已下载", x: 480, y: 380, d: 22 },
    { icon: "stills/app-wechat.png", t: "微信 · 老妈", b: "晚上回家吃饭吗", x: 1240, y: 420, d: 30 },
    { icon: "stills/app-wecom.png", t: "企业微信", b: "产品评审改到 15:30", x: 260, y: 600, d: 38 },
    { icon: "stills/app-chrome.png", t: "下载", b: "季度报表.xlsx 完成", x: 1060, y: 660, d: 46 },
    { icon: "stills/app-wechat.png", t: "微信 · 快递", b: "您的包裹已签收", x: 620, y: 740, d: 54 },
    { icon: "stills/app-wecom.png", t: "企业微信", b: "会议室已预定", x: 1400, y: 740, d: 62 },
  ];
  const suck = interpolate(f, [150, 196], [0, 1], { easing: Easing.in(Easing.cubic), extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  return (
    <AbsoluteFill>
      <Img src={staticFile("wall-dark.png")} style={{ position: "absolute", inset: 0, width: "100%", height: "100%", objectFit: "cover", opacity: 0.5 }} />
      {cards.map((c, i) => {
        const { fps } = { fps: FPS };
        const p = spring({ frame: f - c.d, fps, config: { damping: 15 } });
        const tx = interpolate(suck, [0, 1], [0, 960 - c.x - 180]);
        const ty = interpolate(suck, [0, 1], [0, 60 - c.y]);
        const sc = interpolate(suck, [0, 1], [1, 0.1]);
        return (
          <div
            key={i}
            style={{
              position: "absolute",
              left: c.x,
              top: c.y,
              width: 430,
              opacity: interpolate(p, [0, 1], [0, 1]) * interpolate(suck, [0.7, 1], [1, 0], { extrapolateRight: "clamp" }),
              transform: `translate(${tx}px, ${ty}px) scale(${interpolate(p, [0, 1], [0.86, 1]) * sc})`,
              padding: 22,
              borderRadius: 26,
              background: "rgba(24,28,40,0.92)",
              border: "1px solid rgba(255,255,255,0.10)",
              display: "flex",
              gap: 18,
              alignItems: "center",
              fontFamily: FONT,
              boxShadow: "0 24px 60px rgba(0,0,0,0.5)",
            }}
          >
            <Img src={staticFile(c.icon)} style={{ width: 56, height: 56 }} />
            <div>
              <div style={{ color: SUB, fontSize: 24 }}>{c.t}</div>
              <div style={{ color: INK, fontSize: 30, fontWeight: 600 }}>{c.b}</div>
            </div>
          </div>
        );
      })}
      <div style={{ position: "absolute", bottom: 70, left: 0, right: 0, textAlign: "center", fontFamily: FONT, color: INK, fontSize: 64, fontWeight: 800, opacity: interpolate(f, [70, 96, 150, 176], [0, 1, 1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }) }}>
        你的桌面，被通知淹没了
      </div>
    </AbsoluteFill>
  );
};

// 2 · the island lands
const Landing: React.FC = () => {
  const f = useCurrentFrame();
  const { fps } = useVideoConfig();
  const drop = spring({ frame: f, fps, config: { damping: 13, mass: 0.9 } });
  const eyes = f < 96 ? "stills/d-emote-surprised.png" : "stills/d-emote-laugh.png";
  const title = spring({ frame: f - 40, fps, config: { damping: 200 } });
  const sub = spring({ frame: f - 54, fps, config: { damping: 200 } });
  return (
    <AbsoluteFill>
      <div style={{ position: "absolute", top: 70, left: 0, right: 0, display: "flex", justifyContent: "center" }}>
        <Img
          src={staticFile(eyes)}
          style={{ width: 620, transform: `translateY(${interpolate(drop, [0, 1], [-220, 0])}px) scale(${interpolate(drop, [0, 1], [0.8, 1])})`, opacity: interpolate(drop, [0, 0.5], [0, 1], { extrapolateRight: "clamp" }) }}
        />
      </div>
      <div style={{ position: "absolute", top: 520, left: 0, right: 0, textAlign: "center", fontFamily: FONT }}>
        <div style={{ opacity: title, color: INK, fontSize: 120, fontWeight: 900, letterSpacing: 6, transform: `translateY(${interpolate(title, [0, 1], [40, 0])}px)` }}>
          岛记 <span style={{ color: ACCENT }}>2.0</span>
        </div>
        <div style={{ opacity: sub, color: SUB, fontSize: 46, marginTop: 18 }}>把灵动岛，带到 Windows</div>
      </div>
      <Chip text="通知" delay={84} x={420} y={800} />
      <Chip text="剪贴板" delay={92} x={720} y={860} />
      <Chip text="速记" delay={100} x={1040} y={800} />
      <Chip text="会议录音" delay={108} x={1290} y={860} />
      <Chip text="下载进度" delay={116} x={1560} y={800} />
    </AbsoluteFill>
  );
};

// 3 · notifications on the island
const Notify: React.FC = () => {
  const f = useCurrentFrame();
  const page = interpolate(f, [150, 176], [0, 1], { easing: Easing.out(Easing.cubic), extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  return (
    <AbsoluteFill>
      <Island />
      <div style={{ opacity: interpolate(f, [30, 46, 140, 160], [0, 1, 1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }) }}>
        <Shot src="stills/toast-wecom.png" width={900} top={230} left={860} from="top" />
      </div>
      <div style={{ opacity: page }}>
        <Shot src="stills/s-notify.png" width={960} top={210} left={860} delay={150} />
      </div>
      <div style={{ opacity: interpolate(f, [20, 36, 140, 156], [0, 1, 1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }) }}>
        <Caption kicker="通知上岛" title="消息来了，岛自己变形" sub="微信 · 企业微信 · 系统通知，真实应用图标" top={380} />
      </div>
      <div style={{ opacity: interpolate(f, [156, 172], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }) }}>
        <Caption kicker="点一下" title="直达那个会话" sub="未读角标 · 按应用筛选 · 一键已读" top={380} />
      </div>
    </AbsoluteFill>
  );
};

// 4 · meeting recording
const Meeting: React.FC = () => {
  const f = useCurrentFrame();
  const bars = Array.from({ length: 28 }, (_, i) => {
    const h = 20 + Math.abs(Math.sin((f + i * 7) / 6)) * 90 + Math.abs(Math.cos((f + i * 3) / 9)) * 40;
    return h;
  });
  return (
    <AbsoluteFill>
      <Island />
      <Shot src="stills/s-meeting.png" width={960} top={210} left={860} delay={20} />
      <div style={{ position: "absolute", top: 760, left: 150, display: "flex", gap: 8, height: 150, alignItems: "flex-end" }}>
        {bars.map((h, i) => (
          <div key={i} style={{ width: 14, height: h, borderRadius: 8, background: `linear-gradient(180deg, ${ACCENT}, #4BD6FF)`, opacity: interpolate(f, [40, 60], [0, 0.9], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }) }} />
        ))}
      </div>
      <Caption kicker="会议录音" title="一键开始，双轨录制" sub="麦克风 + 电脑声音 · 结束自动归档 192kbps MP3 · 名称 + 时间 + 时长" top={360} />
    </AbsoluteFill>
  );
};

// 5 · quick note
const Note: React.FC = () => (
  <AbsoluteFill>
    <Island />
    <Shot src="stills/sticky.png" width={940} top={200} left={880} delay={16} from="right" />
    <Caption kicker="速记" title="随手记一条" sub="置顶便签 · Markdown · 贴图自动缩放 · 500ms 自动保存" top={380} />
  </AbsoluteFill>
);

// 6 · clipboard
const Clip: React.FC = () => (
  <AbsoluteFill>
    <Island />
    <Shot src="stills/s-clip.png" width={960} top={210} left={860} delay={16} />
    <Caption kicker="剪贴板" title="点一下，粘回光标处" sub="文本 · 截图 · 链接 · 文件，最多 50 条" top={380} />
  </AbsoluteFill>
);

// 7 · downloads
const Downloads: React.FC = () => {
  const f = useCurrentFrame();
  const step = f < 90 ? "stills/progress1.png" : f < 150 ? "stills/progress2.png" : "stills/progress3.png";
  return (
    <AbsoluteFill>
      <Island />
      <div style={{ opacity: interpolate(f, [14, 30], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }) }}>
        <Shot src={step} width={940} top={240} left={880} delay={14} from="top" />
      </div>
      <Caption kicker="下载 / 长任务" title="进度就长在岛上" sub="Chrome · Edge · Firefox · Opera，完成一键定位文件" top={380} />
    </AbsoluteFill>
  );
};

// 8 · looks
const Looks: React.FC = () => {
  const f = useCurrentFrame();
  const face = f % 90 < 45 ? "stills/d-emote-surprised.png" : "stills/d-emote-laugh.png";
  return (
    <AbsoluteFill>
      <Island src={face} scale={1.2} />
      <Shot src="stills/s-settings.png" width={960} top={210} left={860} delay={18} />
      <Chip text="19 套主题" delay={60} x={150} y={760} />
      <Chip text="38 个角色" delay={72} x={420} y={760} />
      <Chip text="一行文本分享主题" delay={84} x={150} y={850} />
      <Chip text="液态玻璃" delay={96} x={520} y={850} />
    </AbsoluteFill>
  );
};

// 9 · do not disturb
const Calm: React.FC = () => {
  const f = useCurrentFrame();
  const thin = interpolate(f, [90, 120], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  return (
    <AbsoluteFill>
      <div style={{ opacity: 1 - thin }}>
        <Island />
      </div>
      <div style={{ position: "absolute", top: 44, left: 0, right: 0, display: "flex", justifyContent: "center", opacity: thin }}>
        <div style={{ width: 130, height: 10, borderRadius: 6, background: "#2A2F42", boxShadow: "0 0 30px rgba(120,140,255,0.35)" }} />
      </div>
      <div style={{ position: "absolute", top: 300, left: 0, right: 0, textAlign: "center", fontFamily: FONT }}>
        <div style={{ color: ACCENT, fontSize: 30, letterSpacing: 6, fontWeight: 600 }}>不打扰</div>
        <div style={{ color: INK, fontSize: 76, fontWeight: 800, marginTop: 14 }}>该出现时出现，该消失时消失</div>
        <div style={{ color: SUB, fontSize: 36, marginTop: 22 }}>全屏与游戏自动隐藏 · 空闲收成一条细线 · 鼠标掠过自动让位</div>
      </div>
      <Chip text="全屏自动隐藏" delay={30} x={380} y={700} />
      <Chip text="空闲收成细线" delay={42} x={820} y={760} />
      <Chip text="鼠标掠过让位" delay={54} x={1240} y={700} />
      <Chip text="打字时通知排队" delay={66} x={760} y={860} />
    </AbsoluteFill>
  );
};

// 10 · the ask
const Outro: React.FC = () => {
  const f = useCurrentFrame();
  const { fps } = useVideoConfig();
  const a = spring({ frame: f - 10, fps, config: { damping: 200 } });
  const b = spring({ frame: f - 26, fps, config: { damping: 200 } });
  const c = spring({ frame: f - 42, fps, config: { damping: 200 } });
  return (
    <AbsoluteFill>
      <div style={{ position: "absolute", top: 60, left: 0, right: 0, display: "flex", justifyContent: "center" }}>
        <Img src={staticFile("stills/d-emote-laugh.png")} style={{ width: 560 }} />
      </div>
      <div style={{ position: "absolute", top: 420, left: 0, right: 0, textAlign: "center", fontFamily: FONT }}>
        <div style={{ opacity: a, color: INK, fontSize: 132, fontWeight: 900, letterSpacing: 8 }}>
          岛记 <span style={{ color: ACCENT }}>2.0</span>
        </div>
        <div style={{ opacity: b, color: SUB, fontSize: 44, marginTop: 10 }}>通知 · 剪贴板 · 速记 · 会议录音 · 下载进度</div>
        <div style={{ opacity: c, marginTop: 60, display: "flex", gap: 28, justifyContent: "center", alignItems: "center" }}>
          <div style={{ padding: "22px 54px", borderRadius: 999, background: ACCENT, color: "#fff", fontSize: 40, fontWeight: 800 }}>免费下载 2.0</div>
          <div style={{ padding: "22px 44px", borderRadius: 999, border: "1px solid rgba(255,255,255,0.22)", color: INK, fontSize: 36 }}>github.com/Qjzn/Verjot</div>
        </div>
        <div style={{ opacity: c, color: SUB, fontSize: 30, marginTop: 44 }}>Windows 10 / 11 · 数据 100% 本机 · MIT 开源</div>
      </div>
    </AbsoluteFill>
  );
};

/* ------------------------------------------------------------------ film */

const SCENES: { id: string; dur: number; node: React.ReactNode }[] = [
  { id: "chaos", dur: 210, node: <Chaos /> },
  { id: "landing", dur: 240, node: <Landing /> },
  { id: "notify", dur: 360, node: <Notify /> },
  { id: "meeting", dur: 300, node: <Meeting /> },
  { id: "note", dur: 240, node: <Note /> },
  { id: "clip", dur: 240, node: <Clip /> },
  { id: "downloads", dur: 210, node: <Downloads /> },
  { id: "looks", dur: 270, node: <Looks /> },
  { id: "calm", dur: 240, node: <Calm /> },
  { id: "outro", dur: 300, node: <Outro /> },
];

export const TOTAL_20 = SCENES.reduce((n, s) => n + s.dur, 0);

export const Verjot20: React.FC = () => {
  let at = 0;
  return (
    <AbsoluteFill style={{ background: BG0 }}>
      <Bg />
      {SCENES.map((s) => {
        const from = at;
        at += s.dur;
        return (
          <Sequence key={s.id} from={from} durationInFrames={s.dur}>
            <Fade dur={s.dur}>{s.node}</Fade>
          </Sequence>
        );
      })}
    </AbsoluteFill>
  );
};
