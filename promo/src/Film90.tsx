import { AbsoluteFill, Easing, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { useMemo } from "react";
import { T } from "./theme";
import { WordDoc, WeChatWin, AppIcon } from "./ui/Win";
import { Key, followTrack, speedTrack, targetTrack, trail } from "./film2/Cursor";

/**
 * 岛记 · 78 秒（video-shotcraft 自主模式）
 *
 * 与之前版本的三处根本不同：
 *  ① 光标 = 目标轨迹 + 临界阻尼跟随 + 拖尾 + 速度倾斜（连续，不再断断续续）
 *  ② 窗口 = 弹簧长出来，出现后一直留在桌面上（不再 pop in/out，背景不跳）
 *  ③ 音频 = 只有事件音（点击/提示/切窗），键盘声压到 -34dB，BGM -26dB，不再糊在一起
 */
const S = (n: string) => staticFile(`stills/${n}.png`);

type IState = "compact" | "toast" | "notify" | "clip" | "note" | "meeting" | "surprised" | "laugh";
const EVENTS: Array<{ t: number; state: IState; badge?: number; hold?: number }> = [
  { t: 0, state: "compact" },
  { t: 7.6, state: "toast", badge: 1, hold: 6.4 },     // 7.6–14.0（给足阅读时间）
  { t: 14.4, state: "compact", badge: 1 },
  { t: 21.0, state: "notify", hold: 7.2 },             // 21.0–28.2
  { t: 28.6, state: "compact" },
  { t: 30.4, state: "clip", hold: 5.2 },               // 30.4–35.6
  { t: 36.0, state: "compact" },
  { t: 37.2, state: "note", hold: 6.6 },               // 37.2–43.8
  { t: 44.6, state: "meeting", hold: 6.7 },            // 44.6–51.3
  { t: 51.6, state: "compact" },
  { t: 60.2, state: "surprised", hold: 2.4 },
  { t: 62.7, state: "laugh", hold: 2.4 },
  { t: 65.2, state: "compact" },
];
const SRC = { compact: "d-compact", toast: "d-toast", notify: "s-notify", clip: "s-clip", note: "s-note", meeting: "s-meeting", surprised: "d-surprised", laugh: "d-laugh" } as const;
const IW = { compact: 320, toast: 470, notify: 1010, clip: 1010, note: 1010, meeting: 1010, surprised: 320, laugh: 320 } as const;

const islandState = (s: number) => {
  let cur = EVENTS[0];
  for (const e of EVENTS) if (s >= e.t) cur = e;
  const i = EVENTS.indexOf(cur);
  const next = EVENTS[i + 1];
  const end = next ? next.t : 78;
  const shown = cur.hold ? Math.min(cur.t + cur.hold, end) : end;
  return { cur, shown, next, gone: cur.state !== "compact" && s > shown + 0.6 };
};

// 光标：一条连续的路线（点 → 之后的动作都发生在这之后）
const KEYS: Key[] = [
  { t: 0, x: 1480, y: 700 },
  { t: 6.6, x: 1500, y: 690 },
  { t: 9.2, x: 1180, y: 420 },
  { t: 11.4, x: 980, y: 150 },
  { t: 13.7, x: 962, y: 96 },      // 停在 Toast 上
  { t: 15.2, x: 900, y: 200 },
  { t: 18.6, x: 560, y: 620 },     // 回到文档
  { t: 20.2, x: 800, y: 300 },
  { t: 20.7, x: 962, y: 96 },      // 点胶囊
  { t: 24.2, x: 900, y: 300 },
  { t: 27.8, x: 962, y: 300 },     // 点第一条通知
  { t: 30.2, x: 962, y: 96 },      // 点胶囊 → 剪贴板
  { t: 33.4, x: 962, y: 300 },     // 点文本条
  { t: 35.4, x: 520, y: 640 },     // 回文档粘贴
  { t: 37.0, x: 962, y: 96 },      // 点胶囊 → 速记
  { t: 44.2, x: 962, y: 96 },      // 点胶囊 → 会议
  { t: 51.2, x: 700, y: 760 },     // 点岛外收起
  { t: 55.0, x: 1240, y: 520 },
  { t: 60.0, x: 962, y: 96 },      // 点宠物
  { t: 62.5, x: 966, y: 100 },
  { t: 66.0, x: 1200, y: 600 },
];
const CLICKS = [13.9, 15.4, 20.8, 27.9, 30.3, 33.5, 35.6, 37.1, 44.3, 51.3, 60.1, 62.6];

const CAPS: Array<[number, number, string]> = [
  [0.6, 6.8, "写评审纪要时，岛收在屏幕顶部"],
  [7.8, 13.4, "群里来消息，就在岛上展开——不挡你的文档"],
  [14.2, 19.6, "点一下，直接到那条消息"],
  [21.2, 28.0, "点胶囊展开：通知、会议、剪贴板、速记都在里面"],
  [30.6, 35.4, "剪贴板里的文本、截图、文件，点一下就回到光标处"],
  [37.4, 43.6, "速记：贴图自动缩到纸宽，格式随手改"],
  [44.8, 51.0, "会议开始：录音与计时都在岛上"],
  [52.2, 59.6, "点岛外收起，主题跟着系统走"],
  [60.4, 66.4, "靠近它会看你，点一下换个心情"],
  [68.0, 77.6, "常驻 20 多 MB · 数据只在本机 · 三组快捷键"],
];

const TYPE = "产品评审 · 12 月 2 日\n\n一、岛体再轻一点，常驻 20 多 MB 内存\n二、剪贴板里的图片要能直接粘回去\n三、会议录完自动归档，文件名带日期\n四、通知直接用应用自己的 logo";
const TYPE2 = "\n\n结论：把交互再做顺一点，图片直接可粘贴。";

export const Film90: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const s = frame / fps;
  const total = 78 * fps;

  // 光标（预计算，确定性）
  const { pos, spd } = useMemo(() => {
    const p = followTrack(targetTrack(KEYS, total, fps), 0.16, 0.72);
    return { pos: p, spd: speedTrack(p) };
  }, [total, fps]);
  const cur = pos[Math.min(pos.length - 1, frame)];
  const sp = spd[Math.min(spd.length - 1, frame)];
  const tail = trail(pos, frame, 16, 2);
  const tilt = Math.max(-10, Math.min(10, (cur.x - (pos[Math.max(0, frame - 1)]?.x ?? cur.x)) * 2.4));

  const rippleT = CLICKS.map((c) => (s - c) / 0.55).find((v) => v >= 0 && v < 1) ?? -1;
  const pressT = CLICKS.map((c) => (s - c) / 0.26).find((v) => v >= 0 && v < 1) ?? -1;

  const typed1 = Math.min(TYPE.length, Math.floor(Math.max(0, s - 0.5) * 13));
  const typed2 = s >= 35.8 ? Math.min(TYPE2.length, Math.floor((s - 35.8) * 16)) : 0;
  const caret = Math.floor(frame / 15) % 2 === 0;

  const { cur: ist, shown } = islandState(s);
  const born = spring({ frame: frame - Math.floor(ist.t * fps), fps, config: { damping: 16, stiffness: 140, mass: 0.75 } });
  const retract = ist.hold ? interpolate(s, [shown, shown + 0.6], [1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }) : 1;
  const islandOpacity = ist.state === "compact" ? 1 : born * retract;
  const islandScale = (ist.state === "compact" ? 1 : 0.97 + 0.03 * born) * (1 + 0.02 * (ist.state === "notify" || ist.state === "clip" || ist.state === "note" || ist.state === "meeting" ? born : 0));

  // 企微：点击之后才长出来，之后一直留着（背景不跳）
  const chatIn = spring({ frame: frame - Math.floor(13.95 * fps), fps, config: { damping: 18, stiffness: 120, mass: 0.9 } });
  // 主题：dip-to-dark（0.45s 压暗 → 切换 → 0.45s 抬起）
  const dip = interpolate(s, [54.2, 54.75, 55.2, 55.75], [0, 1, 1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const dark = s >= 54.75;

  const brand = s >= 68 ? interpolate(s, [68, 69.4], [0, 1], { extrapolateRight: "clamp" }) : 0;
  const camPush = 1 + 0.02 * Math.min(1, s / 40);

  const capNow = CAPS.find(([a, b]) => s >= a && s < b);
  const capIn = capNow ? interpolate(s, [capNow[0], capNow[0] + 0.3], [0, 1], { extrapolateRight: "clamp" }) : 0;
  const capOut = capNow ? interpolate(s, [capNow[1] - 0.25, capNow[1]], [1, 0], { extrapolateLeft: "clamp" }) : 0;

  return (
    <AbsoluteFill style={{ background: dark ? "#0B0E13" : "#D9E3F2", overflow: "hidden" }}>
      <AbsoluteFill style={{ background: dark ? "radial-gradient(2200px 1500px at 24% 8%, #1A2029 0%, #111620 52%, #0A0D12 100%)" : "radial-gradient(2200px 1500px at 24% 8%, #EFF4FD 0%, #DCE7F6 48%, #C9D7EB 100%)" }} />

      {/* 桌面相机：整体轻推，不切镜头 */}
      <div style={{ position: "absolute", inset: 0, transform: `scale(${camPush})`, transformOrigin: "50% 40%" }}>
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
        {/* 企微：从右上角弹簧长出来（不是 pop），之后一直留在桌面 */}
        {s >= 13.95 && (
          <div style={{ position: "absolute", left: 980, top: 250, transform: `translate(${(1 - chatIn) * 60}px, ${(1 - chatIn) * -40}px) scale(${0.92 + 0.08 * chatIn})`, opacity: Math.min(1, chatIn * 1.3), transformOrigin: "100% 0%" }}>
            <WeChatWin x={0} y={0} w={720} h={460} dark={dark} highlight={0} />
          </div>
        )}
      </div>

      {/* 岛 */}
      <div style={{ position: "absolute", left: 0, right: 0, top: 26, display: "flex", justifyContent: "center", opacity: islandOpacity, transform: `scale(${islandScale})`, filter: "drop-shadow(0 22px 48px rgba(4,8,16,0.5))" }}>
        <div style={{ position: "relative" }}>
          <Img src={S(SRC[ist.state])} style={{ width: IW[ist.state], height: "auto", display: "block" }} />
          {ist.badge ? (
            <div style={{ position: "absolute", right: -8, top: -8, minWidth: 25, height: 25, borderRadius: 13, background: "#FF453A", color: "#fff", fontFamily: T.num, fontSize: 14, fontWeight: 700, display: "flex", alignItems: "center", justifyContent: "center", padding: "0 6px" }}>{ist.badge}</div>
          ) : null}
          {rippleT >= 0 && (
            <div style={{ position: "absolute", left: "50%", top: "50%", width: 80 + 160 * rippleT, height: 80 + 160 * rippleT, marginLeft: -(40 + 80 * rippleT), marginTop: -(40 + 80 * rippleT), borderRadius: "50%", border: `2px solid rgba(120,165,255,${0.5 * (1 - rippleT)})` }} />
          )}
        </div>
      </div>

      {/* 光标：拖尾 + 倾斜 + 按下缩放 */}
      {s > 1 && s < 68 && (
        <div style={{ position: "absolute", inset: 0 }}>
          {tail.map((t, i) => (
            <div key={i} style={{ position: "absolute", left: t.x, top: t.y, width: 5 - i * 0.2, height: 5 - i * 0.2, borderRadius: "50%", background: `rgba(120,165,255,${t.a})` }} />
          ))}
          <div style={{ position: "absolute", left: cur.x, top: cur.y, transform: `rotate(${tilt}deg) scale(${pressT >= 0 ? 0.86 : 1 - Math.min(0.06, sp * 0.004)})`, transformOrigin: "2px 2px", filter: "drop-shadow(0 6px 14px rgba(10,16,28,0.35))" }}>
            <svg width="28" height="36" viewBox="0 0 34 44">
              <path d="M2 2 L2 32 L10 24 L16 38 L23 35 L17 21 L28 20 Z" fill="#FFFFFF" stroke="#222B3A" strokeWidth="2" strokeLinejoin="round" />
            </svg>
          </div>
        </div>
      )}

      {/* 任务栏 */}
      <div style={{ position: "absolute", left: 0, right: 0, bottom: 0, height: 52, background: dark ? "rgba(16,20,26,0.94)" : "rgba(247,250,254,0.92)", borderTop: dark ? "1px solid rgba(255,255,255,0.06)" : "1px solid rgba(206,217,232,0.9)", display: "flex", alignItems: "center", justifyContent: "center", gap: 15 }}>
        <AppIcon kind="explorer" size={25} />
        <AppIcon kind="word" size={25} />
        <Img src={S("app-chrome")} style={{ width: 25, height: 25, borderRadius: 7, opacity: 0.92 }} />
        <Img src={S("app-wecom")} style={{ width: 25, height: 25, borderRadius: 7, opacity: 0.92 }} />
        <div style={{ width: 25, height: 25, borderRadius: 7, background: "#2E6BFF" }} />
      </div>

      {/* 主题切换：压暗过渡，不是闪切 */}
      {dip > 0 && <AbsoluteFill style={{ background: "#05070A", opacity: dip * 0.96 }} />}

      {/* 字幕 */}
      {capNow && (
        <div style={{ position: "absolute", left: 0, right: 0, bottom: 70, display: "flex", justifyContent: "center", opacity: Math.min(capIn, capOut) }}>
          <div style={{ fontFamily: T.font, fontSize: 29, letterSpacing: 1.2, color: dark ? "rgba(238,243,250,0.94)" : "#1C2634", background: dark ? "rgba(10,12,17,0.72)" : "rgba(255,255,255,0.88)", padding: "12px 26px", borderRadius: 12, border: dark ? "1px solid rgba(255,255,255,0.07)" : "1px solid rgba(190,205,225,0.9)" }}>{capNow[2]}</div>
        </div>
      )}

      {/* 落版 */}
      {brand > 0 && (
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", background: "radial-gradient(940px 680px at 50% 46%, rgba(20,26,36,0.64) 0%, rgba(6,8,12,0.95) 100%)", opacity: brand }}>
          <div style={{ fontFamily: T.font, textAlign: "center" }}>
            <div style={{ fontSize: 120, fontWeight: 800, color: "#FAFBFD", letterSpacing: -1 }}>岛记</div>
            <div style={{ marginTop: 14, fontSize: 33, color: "rgba(238,243,250,0.88)", letterSpacing: 6 }}>轻量 · 高效 · 顺滑</div>
            <div style={{ marginTop: 12, fontSize: 22, color: "rgba(226,234,246,0.60)", letterSpacing: 2 }}>常驻 20 多 MB · 所有数据只在本机</div>
          </div>
        </AbsoluteFill>
      )}
    </AbsoluteFill>
  );
};
