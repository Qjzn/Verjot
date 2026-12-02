import { AbsoluteFill, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig, Easing } from "remotion";
import { T } from "./theme";
import { WordDoc, WeChatWin, Explorer, WinFrame, AppIcon } from "./ui/Win";

/**
 * 岛记 · 按真实节奏走（不卡秒数）
 *
 * 节奏全部来自产品本身：
 *  · 打字 14 字/秒（画面出字 = 键入节拍）
 *  · 打字中通知排队（WhenNotTyping），停手 0.5s 后才 Toast
 *  · Toast 显示 2.5s 后自动收回，只留角标
 *  · 悬停 100ms / 点击才展开（Expanded）
 *  · 点消息 → 窗口 0.15s 切到前台（硬切，不平移）
 *  · 点宠物换情绪，每次 2.4s（源码 EmoteTime）
 *
 * 岛的形状全部使用应用真实抓图：state-compact / state-toast / state-expanded / state-*（表情）
 */
type Beat = { id: string; sec: number; note: string };

const BEATS: Beat[] = [
  { id: "type", sec: 5.0, note: "Word 里打字，岛保持收起（通知在排队）" },
  { id: "toast1", sec: 2.9, note: "停手 0.5s → Toast 探头 2.5s（岛内显示）→ 自动收回，留角标 1" },
  { id: "type2", sec: 3.0, note: "继续打字（第二条通知继续排队）" },
  { id: "toast3", sec: 2.9, note: "再探头：3 条新消息 → 收回，角标 3" },
  { id: "expand", sec: 2.4, note: "点胶囊 → 展开工具条（真实 Expanded 态）" },
  { id: "jump", sec: 3.4, note: "点第一条 → 微信窗口 0.15s 切到前台，会话高亮" },
  { id: "clip", sec: 5.4, note: "回 Word 复制 → 岛探头 2.2s → 点它 → 粘回光标处" },
  { id: "explorer", sec: 3.2, note: "资源管理器：刚保存的 docx 被选中" },
  { id: "sticky", sec: 4.6, note: "速记：贴图自动缩放 + 加粗列表" },
  { id: "meeting", sec: 4.2, note: "会议录音 → 岛探头计时 → 收回" },
  { id: "download", sec: 4.2, note: "下载进度探头 → 收回" },
  { id: "pet", sec: 6.4, note: "点宠物：惊讶 → 笑（各 2.4s）→ 落版 20 多 MB" },
];

const START: number[] = [];
BEATS.reduce((acc, b, i) => { START[i] = acc; return acc + b.sec; }, 0);
export const TOTAL = BEATS.reduce((a, b) => a + b.sec, 0);

const at = (id: string) => {
  const i = BEATS.findIndex((b) => b.id === id);
  return { start: START[i], sec: BEATS[i].sec, end: START[i] + BEATS[i].sec };
};

const TYPE = "产品评审 · 12 月 2 日\n\n一、岛体再轻一点，常驻 20 多 MB\n二、剪贴板里的图片要能直接粘回去\n三、会议录完自动归档，文件名带日期\n四、通知直接用应用自己的 logo";
const TYPE_END = "\n\n结论：交互再顺一点，图片直接可粘贴。";

/** 岛的三种真实形态 + 表情 */
const IslandState: React.FC<{ kind: "compact" | "toast" | "expanded" | "surprised" | "laugh"; badge?: number; progress?: number; scale?: number }> = ({ kind, badge = 0, scale = 1 }) => {
  const file = { compact: "state-compact", toast: "state-toast", expanded: "state-expanded", surprised: "state-surprised", laugh: "state-laugh" }[kind];
  const width = kind === "expanded" ? 900 : kind === "toast" ? 470 : 320;
  return (
    <div style={{ position: "relative", transform: `scale(${scale})`, transformOrigin: "50% 0%", filter: "drop-shadow(0 18px 34px rgba(8,12,20,0.35))" }}>
      <Img src={staticFile(`stills/${file}.png`)} style={{ width, height: "auto", display: "block" }} />
      {badge > 0 && (
        <div style={{ position: "absolute", right: -8, top: -6, minWidth: 24, height: 24, borderRadius: 12, background: "#FF453A", color: "#fff", fontFamily: T.num, fontSize: 14, fontWeight: 700, display: "flex", alignItems: "center", justifyContent: "center", padding: "0 6px", boxShadow: "0 4px 12px rgba(255,69,58,0.45)" }}>{badge}</div>
      )}
    </div>
  );
};

export const Film: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const s = frame / fps;

  // 当前拍
  const idx = BEATS.findIndex((b, i) => s >= START[i] && s < START[i] + b.sec);
  const beat = BEATS[Math.max(0, idx)].id;
  const local = s - START[Math.max(0, idx)];

  // 打字进度：type 拍里逐字出现；clip 拍后段继续补一句
  const typeStart = 0.4;
  const typed1 = Math.min(TYPE.length, Math.floor(Math.max(0, s - typeStart) * 14));
  const typed2 = s >= at("clip").start + 3.4 ? Math.min(TYPE_END.length, Math.floor((s - at("clip").start - 3.4) * 16)) : 0;
  const caret = Math.floor(frame / 15) % 2 === 0;

  // 岛：状态与角标（严格按拍）
  let island: "compact" | "toast" | "expanded" | "surprised" | "laugh" = "compact";
  let badge = 0;
  if (beat === "toast1") { island = "toast"; badge = 1; }
  else if (beat === "type2") { island = "compact"; badge = 1; }
  else if (beat === "toast3") { island = "toast"; badge = 3; }
  else if (beat === "expand") { island = "expanded"; badge = 3; }
  else if (beat === "jump") { island = local < 0.5 ? "expanded" : "compact"; badge = local < 0.5 ? 3 : 0; }
  else if (beat === "clip") { island = local > 0.9 && local < 3.3 ? "toast" : "compact"; badge = local > 0.9 && local < 3.3 ? 0 : 0; }
  else if (beat === "pet") { island = local < 2.2 ? "compact" : local < 4.6 ? "surprised" : "laugh"; }
  else island = "compact";

  // Toast 的进退：0.25s 弹入，末端 0.2s 收回（模拟 _toastTimer）
  const toastP = island === "toast" ? Math.min(1, local / 0.25) * (beat === "toast1" ? 1 : 1) : 0;
  const toastOut = beat === "toast1" && local > at("toast1").sec - 0.22 ? 1 - (local - (at("toast1").sec - 0.22)) / 0.22 : 1;
  const islandScale = island === "toast" ? (0.96 + 0.04 * toastP) * Math.max(0.001, toastOut) : 1;

  // 展开：0.35s 弹簧
  const expandIn = island === "expanded" ? spring({ frame: frame - (at("expand").start * fps), fps, config: { damping: 22, stiffness: 110, mass: 0.9 } }) : 1;

  // 前台应用（点击 → 0.15s 切换，硬切）
  const foreground: "word" | "wechat" | "explorer" | "sticky" | "meeting" | "down" =
    beat === "jump" && local > 0.15 ? "wechat"
    : beat === "explorer" ? "explorer"
    : beat === "sticky" ? "sticky"
    : beat === "meeting" ? "meeting"
    : beat === "download" ? "down"
    : beat === "pet" ? "word"
    : "word";

  // 复制/粘贴时刻
  const pasteAt = at("clip").start + 3.2;
  const pasted = s > pasteAt;

  // 会议室计时、下载进度
  const meetT = beat === "meeting" ? Math.min(42, local * 12) : 0;
  const progress = beat === "download" ? 18 + Math.min(75, local * 26) : 93;

  // 主题
  const dark = beat === "pet" && local > 3.2;

  return (
    <AbsoluteFill style={{ background: dark ? "#0E1116" : "#DCE4F0", overflow: "hidden" }}>
      {/* 壁纸 */}
      <AbsoluteFill style={{ background: dark ? "radial-gradient(2400px 1700px at 22% 8%, #1A2029 0%, #12161D 52%, #0B0E13 100%)" : "radial-gradient(2400px 1700px at 22% 10%, #EFF4FD 0%, #D9E4F4 46%, #C7D5E9 100%)" }} />

      {/* 前台窗口：始终只有主角一个，居中偏右，留出岛的位置 */}
      <div style={{ position: "absolute", inset: 0 }}>
        {foreground === "word" && (
          <WordDoc
            x={210} y={210} w={1500} h={790} dark={dark}
            text={
              <>
                <div style={{ whiteSpace: "pre-wrap", fontSize: 17 }}>
                  {TYPE.slice(0, typed1)}
                  <span style={{ opacity: caret ? 1 : 0, color: "#2E6BFF" }}>|</span>
                  {typed2 > 0 && <span style={{ color: "#1F7A4D" }}>{TYPE_END.slice(0, typed2)}</span>}
                </div>
                {pasted && (
                  <div style={{ marginTop: 12, padding: "8px 12px", background: "rgba(46,107,255,0.10)", borderLeft: "3px solid #2E6BFF", fontSize: 13 }}>
                    已粘贴：下周一定稿，把灵动岛的交互再做顺一点
                  </div>
                )}
              </>
            }
          />
        )}
        {foreground === "wechat" && <WeChatWin x={310} y={190} w={1300} h={820} dark={dark} highlight={0} />}
        {foreground === "explorer" && (
          <Explorer
            x={260} y={200} w={1400} h={800} dark={dark}
            crumb="此电脑 › 文档 › 报告"
            files={[
              { name: "评审纪要.docx", kind: "docx", meta: "刚刚修改", on: true },
              { name: "数据.xlsx", kind: "xlsx", meta: "昨天 18:40" },
              { name: "截图.png", kind: "png", meta: "今天 8:55" },
              { name: "旧版方案.docx", kind: "docx", meta: "11 月 28 日" },
            ]}
          />
        )}
        {foreground === "down" && (
          <Explorer
            x={260} y={200} w={1400} h={800} dark={dark}
            crumb="此电脑 › 下载"
            files={[
              { name: "素材包.zip", kind: "zip", meta: `下载中 ${Math.round(progress)}%`, on: true },
              { name: "片头.mov", kind: "png", meta: "今天 8:31" },
              { name: "配乐.mp3", kind: "png", meta: "今天 8:30" },
            ]}
          />
        )}
        {foreground === "sticky" && (
          <div style={{ position: "absolute", left: 300, top: 170, width: 1300, height: 760, borderRadius: 12, background: dark ? "#1D1F24" : "#FBFAF5", boxShadow: "0 46px 88px rgba(12,20,36,0.28)", padding: "30px 40px", fontFamily: T.font, color: dark ? "#DCE3EE" : "#23282F" }}>
            <div style={{ display: "flex", gap: 10 }}>
              {["今天", "评审", "想法"].map((t, i) => (
                <div key={t} style={{ fontSize: 15, padding: "7px 14px", borderRadius: 999, background: i === 1 ? "#1F2530" : (dark ? "#262A31" : "#EDE9DF"), color: i === 1 ? "#F6F7F9" : (dark ? "#AEB6C4" : "#6A6255") }}>{t}</div>
              ))}
            </div>
            <div style={{ marginTop: 24, fontSize: 24, lineHeight: 1.95 }}>
              <div style={{ fontWeight: 800 }}>评审要点</div>
              <div style={{ marginTop: 8 }}>· 常驻 20 多 MB，不占内存</div>
              <div>· 贴图自动缩放到纸宽</div>
              <div style={{ fontWeight: 700 }}>· 加粗 / 列表随手改</div>
            </div>
            <Img src={staticFile("stills/clip-light.png")} style={{ width: 880, marginTop: 18, borderRadius: 8, boxShadow: "0 10px 24px rgba(0,0,0,0.12)" }} />
          </div>
        )}
        {foreground === "meeting" && (
          <WinFrame x={360} y={210} w={1200} h={760} title="会议 · 后台录音" dark={dark}>
            <div style={{ padding: "40px 46px", fontFamily: T.font, color: dark ? "#DCE3EE" : "#222A36" }}>
              <div style={{ display: "flex", alignItems: "center", gap: 16 }}>
                <div style={{ width: 14, height: 14, borderRadius: 7, background: "#FF5A46" }} />
                <div style={{ fontSize: 28, fontWeight: 700 }}>录音中</div>
                <div style={{ marginLeft: "auto", fontSize: 34, fontVariantNumeric: "tabular-nums" }}>{String(Math.floor(meetT / 60)).padStart(2, "0")}:{String(Math.floor(meetT % 60)).padStart(2, "0")}</div>
              </div>
              <div style={{ display: "flex", alignItems: "flex-end", gap: 5, height: 170, marginTop: 34 }}>
                {Array.from({ length: 46 }).map((_, i) => (
                  <div key={i} style={{ flex: 1, height: 18 + Math.abs(Math.sin(i * 0.6 + meetT * 1.4)) * 120, borderRadius: 3, background: "linear-gradient(180deg,#4C9AFF,#2E6BFF)" }} />
                ))}
              </div>
              <div style={{ marginTop: 26, fontSize: 18, color: dark ? "#96A0B0" : "#5A6478" }}>麦克风 + 系统声音双轨 · 结束后自动归档 MP3</div>
            </div>
          </WinFrame>
        )}
      </div>

      {/* 任务栏 */}
      <div style={{ position: "absolute", left: 0, right: 0, bottom: 0, height: 54, background: dark ? "rgba(18,21,27,0.94)" : "rgba(247,250,254,0.92)", borderTop: dark ? "1px solid rgba(255,255,255,0.06)" : "1px solid rgba(206,217,232,0.9)", display: "flex", alignItems: "center", justifyContent: "center", gap: 16 }}>
        <AppIcon kind="explorer" size={26} />
        <AppIcon kind="word" size={26} />
        <Img src={staticFile("stills/app-chrome.png")} style={{ width: 26, height: 26, borderRadius: 7, opacity: 0.94 }} />
        <Img src={staticFile("stills/app-wechat.png")} style={{ width: 26, height: 26, borderRadius: 7, opacity: 0.94 }} />
        <div style={{ width: 26, height: 26, borderRadius: 7, background: "#2E6BFF" }} />
      </div>

      {/* 岛：屏幕顶部中央，永远是真实形态 */}
      <div style={{ position: "absolute", left: 0, right: 0, top: 30, display: "flex", justifyContent: "center" }}>
        <IslandState kind={island} badge={badge} scale={islandScale * (island === "expanded" ? 0.98 + 0.02 * expandIn : 1)} />
      </div>

      {/* 落版 */}
      {beat === "pet" && local > 4.4 && (
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", background: "radial-gradient(920px 660px at 50% 46%, rgba(22,28,38,0.55) 0%, rgba(8,10,14,0.94) 100%)", opacity: interpolate(local, [4.4, 5.4], [0, 1], { extrapolateRight: "clamp" }) }}>
          <div style={{ fontFamily: T.font, textAlign: "center" }}>
            <div style={{ fontSize: 120, fontWeight: 800, color: "#FAFBFD", letterSpacing: -1 }}>岛记</div>
            <div style={{ marginTop: 16, fontSize: 34, color: "rgba(238,243,250,0.88)", letterSpacing: 6 }}>轻量 · 高效 · 顺滑</div>
            <div style={{ marginTop: 12, fontSize: 23, color: "rgba(226,234,246,0.62)", letterSpacing: 2 }}>常驻 20 多 MB · 所有数据只在本机</div>
          </div>
        </AbsoluteFill>
      )}
    </AbsoluteFill>
  );
};
