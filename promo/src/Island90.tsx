import { AbsoluteFill, Easing, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { T } from "./theme";
import { WordDoc, WeChatWin, AppIcon } from "./ui/Win";

/**
 * 岛记 · 90 秒（连贯版）
 *
 * 一条故事线讲到底：同一份文档（评审纪要.docx）→ 同一个群（项目评审群）→ 同一场评审会。
 *  · 所有通知都来自企业微信，点哪个都是打开同一个会话——不再"点一条换一个应用"
 *  · Toast 停留 4.4 秒、0.6 秒平缓收回，绝不"一闪就没"
 *  · 每一次状态变化都发生在对应点击之后的 0.15–0.25 秒
 *  · 岛的画面 = 深色主题真机抓图；背景 = 正常浅色 Windows
 *  · 结尾演示真实特色：全屏应用时让位，回桌面它还在
 */
const S = (n: string) => staticFile(`stills/${n}.png`);

type IState = "compact" | "toast" | "notify" | "clip" | "note" | "meeting" | "surprised" | "laugh";
const EVENTS: Array<{ t: number; state: IState; badge?: number; hold?: number }> = [
  { t: 0, state: "compact" },
  { t: 8.5, state: "toast", badge: 1, hold: 4.4 },
  { t: 13.6, state: "compact", badge: 1 },
  { t: 19.0, state: "toast", badge: 2, hold: 4.4 },
  { t: 23.4, state: "compact", badge: 2 },
  { t: 24.7, state: "notify", hold: 5.3 },
  { t: 30.0, state: "compact" },
  { t: 31.9, state: "clip", hold: 3.9 },
  { t: 35.8, state: "compact" },
  { t: 37.3, state: "note", hold: 7.2 },
  { t: 44.5, state: "meeting", hold: 7.7 },
  { t: 52.2, state: "compact" },
  { t: 59.6, state: "surprised", hold: 2.4 },
  { t: 62.0, state: "laugh", hold: 2.4 },
  { t: 64.4, state: "compact" },
];
const FULLSCREEN: [number, number] = [67.5, 72.0];

const islandAt = (s: number) => {
  let cur = EVENTS[0];
  for (const e of EVENTS) if (s >= e.t) cur = e;
  const idx = EVENTS.indexOf(cur);
  const next = EVENTS[idx + 1];
  const end = next ? next.t : 90;
  const shown = cur.hold ? Math.min(cur.t + cur.hold, end) : end;
  const visible = cur.state === "compact" || s < shown + 0.55;
  return { cur, shown, visible };
};

const clicks: Array<[number, number, number]> = [
  [13.8, 960, 110],
  [18.5, 420, 620],
  [24.4, 960, 110],
  [29.9, 960, 300],
  [31.5, 960, 110],
  [35.2, 960, 110],
  [38.0, 960, 300],
  [37.0, 960, 110],
  [44.3, 960, 110],
  [52.0, 700, 760],
  [59.5, 960, 108],
  [62.1, 960, 108],
];

const CAPS: Array<[number, number, string]> = [
  [0.8, 7.6, "正在写评审纪要——岛收起来，不打扰"],
  [8.6, 12.6, "群里的消息，直接显示在岛上"],
  [13.9, 17.8, "点一下，直接到那条消息——还是同一个会话"],
  [19.1, 22.8, "第二条也只在这里，不抢屏幕"],
  [24.8, 29.6, "点胶囊展开：四条通知一屏看完"],
  [30.2, 32.6, "已读的自动归档，角标清零"],
  [32.4, 37.4, "剪贴板：文本、截图、链接、文件都在"],
  [38.2, 41.6, "点文本条，粘回光标处"],
  [42.0, 44.2, "速记里已经有这次评审的要点"],
  [44.8, 51.8, "会议开始：录音、计时都在岛上"],
  [52.4, 55.4, "不用的时候，点一下岛外它就收起"],
  [56.0, 59.2, "主题跟着系统走"],
  [59.8, 64.6, "它还有点小性格：靠近会看你，点一下换心情"],
  [66.8, 71.6, "全屏工作的时候，它会让位"],
  [72.3, 76.0, "回到桌面，它还在"],
  [77.5, 89.5, "常驻 20 多 MB · 所有数据只在本机 · 三组快捷键"],
];

const SRC = { compact: "d-compact", toast: "d-toast", notify: "s-notify", clip: "s-clip", note: "s-note", meeting: "s-meeting", surprised: "d-surprised", laugh: "d-laugh" } as const;
const W = { compact: 310, toast: 460, notify: 1000, clip: 1000, note: 1000, meeting: 1000, surprised: 310, laugh: 310 } as const;

const TYPE = "产品评审 · 12 月 2 日\n\n一、岛体再轻一点，常驻 20 多 MB 内存\n二、剪贴板里的图片要能直接粘回去\n三、会议录完自动归档，文件名带日期\n四、通知直接用应用自己的 logo";
const TYPE2 = "\n\n结论：把交互再做顺一点，图片直接可粘贴。";

export const Island90: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const s = frame / fps;

  const typed1 = Math.min(TYPE.length, Math.floor(Math.max(0, s - 0.4) * 14));
  const typed2 = s >= 38.8 ? Math.min(TYPE2.length, Math.floor((s - 38.8) * 16)) : 0;
  const caret = Math.floor(frame / 15) % 2 === 0;

  const { cur, shown, visible } = islandAt(s);
  const born = spring({ frame: frame - Math.floor(cur.t * fps), fps, config: { damping: 17, stiffness: 150, mass: 0.7 } });
  const leaving = cur.state !== "compact" && cur.hold ? interpolate(s, [shown, shown + 0.55], [1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }) : 1;
  const opacity = (cur.state === "compact" ? 1 : born) * leaving * (visible ? 1 : 0);
  const scale = (cur.state === "compact" ? 1 : 0.98 + 0.02 * born) * (1 - 0.05 * (1 - leaving));

  let cx = 1500, cy = 660;
  for (let i = 0; i < clicks.length - 1; i++) {
    const [t0, x0, y0] = clicks[i];
    const [t1, x1, y1] = clicks[i + 1];
    if (s >= t0 && s <= t1) {
      const p = Easing.bezier(0.35, 0, 0.3, 1)((s - t0) / (t1 - t0));
      cx = x0 + (x1 - x0) * p; cy = y0 + (y1 - y0) * p;
      break;
    }
    if (s > t1) { cx = x1; cy = y1; }
  }
  const rippleT = clicks.map(([ct]) => (s - ct) / 0.55).find((v) => v >= 0 && v < 1) ?? -1;
  const pressT = clicks.map(([ct]) => (s - ct) / 0.28).find((v) => v >= 0 && v < 1) ?? -1;

  const themeP = interpolate(s, [55.6, 58.6], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const dark = themeP > 0.5;
  const fs = s >= FULLSCREEN[0] && s < FULLSCREEN[1];

  const capNow = CAPS.find(([a, b]) => s >= a && s < b);
  const capIn = capNow ? interpolate(s, [capNow[0], capNow[0] + 0.35], [0, 1], { extrapolateRight: "clamp" }) : 0;
  const capOut = capNow ? interpolate(s, [capNow[1] - 0.3, capNow[1]], [1, 0], { extrapolateLeft: "clamp" }) : 0;

  const wechatOn = s >= 13.95;
  const brand = interpolate(s, [77.5, 79.5], [0, 1], { extrapolateRight: "clamp" });

  return (
    <AbsoluteFill style={{ background: dark ? "#0C0F14" : "#D9E3F2", overflow: "hidden" }}>
      <AbsoluteFill style={{ background: dark ? "radial-gradient(2200px 1500px at 24% 8%, #1B212B 0%, #121722 50%, #0B0E14 100%)" : "radial-gradient(2200px 1500px at 24% 8%, #EFF4FD 0%, #DCE7F6 48%, #C9D7EB 100%)" }} />

      {fs && (
        <AbsoluteFill style={{ background: "radial-gradient(1400px 900px at 50% 30%, #0B1E33 0%, #050A12 70%)", alignItems: "center", justifyContent: "center" }}>
          <div style={{ fontFamily: T.font, fontSize: 20, color: "rgba(180,200,230,0.55)", letterSpacing: 4 }}>全屏演示 · 岛会自己退开</div>
        </AbsoluteFill>
      )}

      {!fs && s < 77.5 && (
        <WordDoc
          x={140} y={168} w={1240} h={780} dark={dark}
          text={
            <div style={{ whiteSpace: "pre-wrap", fontSize: 16 }}>
              {TYPE.slice(0, typed1)}
              <span style={{ opacity: caret ? 1 : 0, color: "#2E6BFF" }}>|</span>
              {typed2 > 0 && <span style={{ color: "#1F7A4D" }}>{TYPE2.slice(0, typed2)}</span>}
            </div>
          }
        />
      )}

      {wechatOn && !fs && s < 77.5 && <WeChatWin x={620} y={430} w={980} h={520} dark={dark} highlight={0} />}

      {!fs && s < 77.5 && (
        <div style={{ position: "absolute", left: 0, right: 0, top: 26, display: "flex", justifyContent: "center", opacity, transform: `scale(${scale})`, filter: "drop-shadow(0 22px 48px rgba(4,8,16,0.5))" }}>
          <div style={{ position: "relative" }}>
            <Img src={S(SRC[cur.state])} style={{ width: W[cur.state], height: "auto", display: "block" }} />
            {cur.badge ? (
              <div style={{ position: "absolute", right: -8, top: -8, minWidth: 25, height: 25, borderRadius: 13, background: "#FF453A", color: "#fff", fontFamily: T.num, fontSize: 14, fontWeight: 700, display: "flex", alignItems: "center", justifyContent: "center", padding: "0 6px", boxShadow: "0 5px 14px rgba(255,69,58,0.5)" }}>{cur.badge}</div>
            ) : null}
            {rippleT >= 0 && (
              <div style={{ position: "absolute", left: "50%", top: "50%", width: 90 + 170 * rippleT, height: 90 + 170 * rippleT, marginLeft: -(45 + 85 * rippleT), marginTop: -(45 + 85 * rippleT), borderRadius: "50%", border: `2px solid rgba(120,165,255,${0.55 * (1 - rippleT)})` }} />
            )}
          </div>
        </div>
      )}

      {s >= 6 && s < 77 && !fs && (
        <div style={{ position: "absolute", left: cx, top: cy, transform: `scale(${pressT >= 0 ? 0.88 : 1})`, filter: "drop-shadow(0 6px 14px rgba(10,16,28,0.4))" }}>
          <svg width="30" height="38" viewBox="0 0 34 44">
            <path d="M2 2 L2 32 L10 24 L16 38 L23 35 L17 21 L28 20 Z" fill="#FFFFFF" stroke="#222B3A" strokeWidth="2" strokeLinejoin="round" />
          </svg>
        </div>
      )}

      <div style={{ position: "absolute", left: 0, right: 0, bottom: 0, height: 52, background: dark ? "rgba(16,20,26,0.94)" : "rgba(247,250,254,0.92)", borderTop: dark ? "1px solid rgba(255,255,255,0.06)" : "1px solid rgba(206,217,232,0.9)", display: "flex", alignItems: "center", justifyContent: "center", gap: 15, opacity: fs ? 0 : 1 }}>
        <AppIcon kind="explorer" size={25} />
        <AppIcon kind="word" size={25} />
        <Img src={S("app-chrome")} style={{ width: 25, height: 25, borderRadius: 7, opacity: 0.92 }} />
        <Img src={S("app-wecom")} style={{ width: 25, height: 25, borderRadius: 7, opacity: 0.92 }} />
        <div style={{ width: 25, height: 25, borderRadius: 7, background: "#2E6BFF" }} />
      </div>

      {capNow && (
        <div style={{ position: "absolute", left: 0, right: 0, bottom: 72, display: "flex", justifyContent: "center", opacity: Math.min(capIn, capOut) }}>
          <div style={{ fontFamily: T.font, fontSize: 30, letterSpacing: 1.5, color: dark ? "rgba(238,243,250,0.94)" : "#1C2634", background: dark ? "rgba(10,12,17,0.72)" : "rgba(255,255,255,0.86)", padding: "12px 26px", borderRadius: 12, border: dark ? "1px solid rgba(255,255,255,0.07)" : "1px solid rgba(190,205,225,0.9)", backdropFilter: "blur(8px)" }}>{capNow[2]}</div>
        </div>
      )}

      {brand > 0 && (
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", background: "radial-gradient(940px 680px at 50% 46%, rgba(20,26,36,0.62) 0%, rgba(6,8,12,0.95) 100%)", opacity: brand }}>
          <div style={{ fontFamily: T.font, textAlign: "center" }}>
            <div style={{ fontSize: 122, fontWeight: 800, color: "#FAFBFD", letterSpacing: -1 }}>岛记</div>
            <div style={{ marginTop: 16, fontSize: 34, color: "rgba(238,243,250,0.88)", letterSpacing: 6 }}>轻量 · 高效 · 顺滑</div>
            <div style={{ marginTop: 12, fontSize: 23, color: "rgba(226,234,246,0.60)", letterSpacing: 2 }}>常驻 20 多 MB · 所有数据只在本机</div>
          </div>
        </AbsoluteFill>
      )}
    </AbsoluteFill>
  );
};
