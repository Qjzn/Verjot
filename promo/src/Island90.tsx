import { AbsoluteFill, Easing, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { T } from "./theme";
import { WordDoc, WeChatWin, Explorer, WinFrame, AppIcon } from "./ui/Win";

/**
 * 岛记 · 90 秒成片
 *  · 背景：正常的 Windows（浅色壁纸 + Word/微信/资源管理器 + 任务栏）——让人一眼知道这是电脑
 *  · 岛：深色真机抓图（compact/toast/展开四页/表情），只停留在顶部，默认收起、可以很小
 *  · 光标与点击涟漪：后期合成（用户已同意）
 *  · 节奏：每个动作 0.3s 落定就走，无空转
 */
const S = (n: string) => staticFile(`stills/${n}.png`);

const beats = {
  type1: [0, 6], jump: [6, 9], type2: [9, 14], toast3: [14, 17],
  expand: [17, 27], clip: [27, 33], paste: [33, 40], note: [40, 47],
  meeting: [47, 54], download: [54, 62], theme: [62, 69], pet: [69, 76], brand: [76, 90],
} as const;
type BeatId = keyof typeof beats;
const inBeat = (id: BeatId, s: number) => s >= beats[id][0] && s < beats[id][1];
const beatLocal = (id: BeatId, s: number) => s - beats[id][0];

const TYPE = "产品评审 · 12 月 2 日\n\n一、岛体再轻一点，常驻 20 多 MB 内存\n二、剪贴板里的图片要能直接粘回去\n三、会议录完自动归档，文件名带日期\n四、通知直接用应用自己的 logo";
const TYPE2 = "\n\n结论：把交互再做顺一点，图片直接可粘贴。";

export const Island90: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const s = frame / fps;
  const t90 = Math.min(1, s / 90);

  // 打字
  const typed1 = Math.min(TYPE.length, Math.floor(Math.max(0, s - 0.4) * 14));
  const typed2 = s >= 33.6 ? Math.min(TYPE2.length, Math.floor((s - 33.6) * 16)) : 0;
  const caret = Math.floor(frame / 15) % 2 === 0;

  // 岛状态（按拍）
  type IState = "compact" | "toast1" | "toast3" | "notify" | "clip" | "note" | "meeting" | "progress" | "surprised" | "laugh";
  let island: IState = "compact";
  let badge = 0;
  if (inBeat("jump", s)) { island = "toast1"; badge = 1; }
  else if (inBeat("type2", s)) { island = "compact"; badge = 1; }
  else if (inBeat("toast3", s)) { island = "toast3"; badge = 3; }
  else if (inBeat("expand", s)) { island = "notify"; badge = 3; }
  else if (inBeat("clip", s)) { island = s >= 27.72 ? "clip" : "notify"; badge = 3; }
  else if (inBeat("paste", s)) { island = s < 35.2 ? "toast1" : "compact"; }
  else if (inBeat("note", s)) { island = s >= 41.72 ? "note" : "clip"; }
  else if (inBeat("meeting", s)) { island = s >= 48.32 ? "meeting" : "clip"; }
  else if (inBeat("download", s)) { island = "progress"; }
  else if (inBeat("pet", s)) { island = beatLocal("pet", s) < 3.5 ? "surprised" : "laugh"; }

  const arrive = spring({ frame: frame - Math.floor(beats.jump[0] * fps), fps, config: { damping: 15, stiffness: 150, mass: 0.7 } });

  // 光标（后期补录的点击效果）：一条由"动作"驱动的路径
  const cursorTrack: Array<[number, number, number]> = [
    [6.2, 1380, 520], [8.4, 960, 120],       // 到 Toast 上点击
    [13.2, 1380, 520],
    [16.6, 960, 130], [21.0, 960, 320],      // 点胶囊 → 展开的通知
    [25.2, 960, 300],                        // 点第一条
    [26.8, 960, 130], [27.6, 1060, 330],     // 切到剪贴板页
    [31.2, 960, 300],
    [33.4, 1380, 520],
    [40.0, 960, 130], [41.6, 1060, 330],     // 切到速记
    [47.2, 960, 130], [48.2, 1060, 330],
    [54.2, 960, 130],
    [62.6, 960, 640],
    [69.4, 960, 118],
  ];
  let cx = 1520, cy = 700;
  for (let i = 0; i < cursorTrack.length - 1; i++) {
    const [t0, x0, y0] = cursorTrack[i];
    const [t1, x1, y1] = cursorTrack[i + 1];
    if (s >= t0 && s <= t1) {
      const p = Easing.bezier(0.35, 0, 0.3, 1)((s - t0) / (t1 - t0));
      cx = x0 + (x1 - x0) * p; cy = y0 + (y1 - y0) * p;
      break;
    }
    if (s > t1) { cx = x1; cy = y1; }
  }
  const clickTimes = [8.4, 16.6, 21.0, 25.2, 27.6, 31.2, 40.0, 41.6, 47.2, 48.2, 54.2, 62.6, 69.4];
  const rippleT = clickTimes.map((ct) => (s - ct) / 0.55).find((v) => v >= 0 && v < 1) ?? -1;
  const pressT = clickTimes.map((ct) => (s - ct) / 0.28).find((v) => v >= 0 && v < 1) ?? -1;

  // 主题切换（62–65s 整个背景变深）
  const themeP = interpolate(s, [62, 65], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const dark = themeP > 0.5;

  const cap: Array<[number, number, string]> = [
    [1.0, 5.5, "正在写文档——岛安静地待在顶部，不打断你"],
    [6.3, 8.9, "企业微信来消息：就显示在岛上"],
    [9.2, 13.5, "点一下就能跳进微信，键盘焦点没丢"],
    [14.3, 16.8, "更多消息？只加数字，不刷屏"],
    [17.3, 21.5, "点胶囊展开——通知、会议、剪贴板都在这一个岛上"],
    [22.0, 26.5, "四条通知一屏看完，点一条直达会话"],
    [27.3, 32.5, "剪贴板：文本、截图、链接、文件都在"],
    [33.6, 39.5, "点那条文本，粘回光标处——跨应用搬东西"],
    [40.3, 46.5, "速记：贴图自动缩放，格式随手改"],
    [47.3, 53.5, "会议录音：计时与波形，结束后自动归档"],
    [54.3, 61.5, "下载进度也上岛——不用切窗口"],
    [62.4, 68.5, "主题跟着系统走"],
    [69.3, 75.5, "它还有点小性格：点一下就换心情"],
    [77.0, 89.5, "常驻 20 多 MB · 所有数据只在本机 · 三组快捷键"],
  ];
  const capNow = cap.find(([a, b]) => s >= a && s < b);
  const capIn = capNow ? interpolate(s, [capNow[0], capNow[0] + 0.35], [0, 1], { extrapolateRight: "clamp" }) : 0;
  const capOut = capNow ? interpolate(s, [capNow[1] - 0.3, capNow[1]], [1, 0], { extrapolateLeft: "clamp" }) : 0;

  const ISLE = (k: IState) => ({ compact: "d-compact", toast1: "d-toast", toast3: "d-toast", notify: "s-notify", clip: "s-clip", note: "s-note", meeting: "s-meeting", progress: "d-toast", surprised: "d-surprised", laugh: "d-laugh" } as const)[k];
  const IW = (k: IState) => ({ compact: 300, toast1: 430, toast3: 430, notify: 1010, clip: 1010, note: 1010, meeting: 1010, progress: 430, surprised: 300, laugh: 300 } as const)[k];

  const pop = spring({ frame: frame - Math.floor(beats.expand[0] * fps), fps, config: { damping: 20, stiffness: 130, mass: 0.8 } });

  return (
    <AbsoluteFill style={{ background: dark ? "#0C0F14" : "#D9E3F2", overflow: "hidden" }}>
      {/* Windows 桌面（浅色 ↔ 深色） */}
      <AbsoluteFill style={{ background: dark ? "radial-gradient(2200px 1500px at 24% 8%, #1B212B 0%, #121722 50%, #0B0E14 100%)" : "radial-gradient(2200px 1500px at 24% 8%, #EFF4FD 0%, #DCE7F6 48%, #C9D7EB 100%)" }} />

      {/* 前台应用 */}
      {inBeat("note", s) || inBeat("meeting", s) ? null : (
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
      {(s > 8.55 && s < 9.0) || (inBeat("expand", s) && s > 25.4) ? (
        <WeChatWin x={360} y={170} w={1200} h={800} dark={dark} highlight={0} />
      ) : null}
      {inBeat("download", s) && (
        <Explorer
          x={280} y={180} w={1360} h={800} dark={dark}
          crumb="此电脑 › 下载"
          files={[
            { name: "素材包.zip", kind: "zip", meta: `下载中 ${Math.round(18 + 75 * Math.min(1, beatLocal("download", s) / 6))}%`, on: true },
            { name: "片头.mov", kind: "png", meta: "今天 8:31" },
            { name: "配乐.mp3", kind: "png", meta: "今天 8:30" },
          ]}
        />
      )}

      {/* 岛：深色，顶部中央，默认收起 */}
      <div style={{ position: "absolute", left: 0, right: 0, top: 26, display: "flex", justifyContent: "center", transform: `scale(${0.98 + 0.02 * pop})`, filter: "drop-shadow(0 22px 48px rgba(4,8,16,0.5))" }}>
        <div style={{ position: "relative" }}>
          <Img src={S(ISLE(island))} style={{ width: IW(island), height: "auto", display: "block" }} />
          {badge > 0 && island !== "notify" && island !== "clip" && island !== "note" && island !== "meeting" && (
            <div style={{ position: "absolute", right: -8, top: -8, minWidth: 25, height: 25, borderRadius: 13, background: "#FF453A", color: "#fff", fontFamily: T.num, fontSize: 14, fontWeight: 700, display: "flex", alignItems: "center", justifyContent: "center", padding: "0 6px", boxShadow: "0 5px 14px rgba(255,69,58,0.5)" }}>{badge}</div>
          )}
          {rippleT >= 0 && (
            <div style={{ position: "absolute", left: "50%", top: "50%", width: 90 + 170 * rippleT, height: 90 + 170 * rippleT, marginLeft: -(45 + 85 * rippleT), marginTop: -(45 + 85 * rippleT), borderRadius: "50%", border: `2px solid rgba(120,165,255,${0.55 * (1 - rippleT)})` }} />
          )}
        </div>
      </div>

      {/* 光标（后期补录的点击效果） */}
      {s >= 6.0 && s < 76 && (
        <div style={{ position: "absolute", left: cx, top: cy, transform: `scale(${pressT >= 0 ? 0.88 : 1})`, filter: "drop-shadow(0 6px 14px rgba(10,16,28,0.4))" }}>
          <svg width="30" height="38" viewBox="0 0 34 44">
            <path d="M2 2 L2 32 L10 24 L16 38 L23 35 L17 21 L28 20 Z" fill="#FFFFFF" stroke="#222B3A" strokeWidth="2" strokeLinejoin="round" />
          </svg>
        </div>
      )}

      {/* 任务栏 */}
      <div style={{ position: "absolute", left: 0, right: 0, bottom: 0, height: 52, background: dark ? "rgba(16,20,26,0.94)" : "rgba(247,250,254,0.92)", borderTop: dark ? "1px solid rgba(255,255,255,0.06)" : "1px solid rgba(206,217,232,0.9)", display: "flex", alignItems: "center", justifyContent: "center", gap: 15 }}>
        <AppIcon kind="explorer" size={25} />
        <AppIcon kind="word" size={25} />
        <Img src={S("app-chrome")} style={{ width: 25, height: 25, borderRadius: 7, opacity: 0.92 }} />
        <Img src={S("app-wechat")} style={{ width: 25, height: 25, borderRadius: 7, opacity: 0.92 }} />
        <div style={{ width: 25, height: 25, borderRadius: 7, background: "#2E6BFF" }} />
      </div>

      {/* 字幕 */}
      {capNow && (
        <div style={{ position: "absolute", left: 0, right: 0, bottom: 74, display: "flex", justifyContent: "center", opacity: Math.min(capIn, capOut) }}>
          <div style={{ fontFamily: T.font, fontSize: 30, letterSpacing: 1.5, color: dark ? "rgba(238,243,250,0.94)" : "#1C2634", background: dark ? "rgba(10,12,17,0.72)" : "rgba(255,255,255,0.86)", padding: "12px 26px", borderRadius: 12, border: dark ? "1px solid rgba(255,255,255,0.07)" : "1px solid rgba(190,205,225,0.9)", backdropFilter: "blur(8px)" }}>{capNow[2]}</div>
        </div>
      )}

      {/* 落版 */}
      {inBeat("brand", s) && (
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", background: "radial-gradient(940px 680px at 50% 46%, rgba(20,26,36,0.62) 0%, rgba(6,8,12,0.95) 100%)", opacity: interpolate(s, [76.5, 78.5], [0, 1], { extrapolateRight: "clamp" }) }}>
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
