import { AbsoluteFill, Easing, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { T } from "../theme";
import { Island, IslandMode } from "../ui/Island";
import { WordDoc, WeChatWin, Explorer, WinFrame, AppIcon } from "../ui/Win";

/**
 * 岛记 78 秒（v5）
 *  · 所有通知/剪贴板/进度/会议都显示在岛内（唯一表面），不再有第二块浮层
 *  · 三种真实的 Windows 11 窗口：Word / 微信 / 资源管理器
 *  · 一条连续镜头路线，动作落定后 0.3 秒就走
 */
const TYPE1 = "产品评审 · 12 月 2 日\n\n一、岛体再轻一点，常驻 20 多 MB\n二、剪贴板里的图片要能直接粘回去\n三、会议录完自动归档，文件名带日期\n四、通知直接用应用自己的 logo";
const TYPE2 = "\n\n结论：交互再顺一点，图片直接可粘贴。";

const cam = (sec: number) => {
  const keys: Array<[number, number, number, number]> = [
    [0, 980, 780, 0.92],
    [7, 1040, 790, 0.90],
    [13, 1130, 795, 0.88],
    [20, 2400, 800, 0.90],
    [27, 1000, 785, 0.90],
    [35, 3350, 780, 0.92],
    [43, 4300, 850, 0.90],
    [51, 5350, 790, 0.92],
    [59, 6400, 760, 0.90],
    [67, 3200, 790, 0.46],
    [78, 3400, 780, 0.44],
  ];
  let i = 0;
  while (i < keys.length - 2 && sec >= keys[i + 1][0]) i++;
  const [t0, x0, y0, s0] = keys[i];
  const [t1, x1, y1, s1] = keys[i + 1];
  const p = Math.max(0, Math.min(1, (sec - t0) / Math.max(0.001, t1 - t0)));
  const e = Easing.bezier(0.5, 0, 0.2, 1)(p);
  return { x: x0 + (x1 - x0) * e, y: y0 + (y1 - y0) * e, scale: s0 + (s1 - s0) * e };
};

export const Route90: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const sec = frame / fps;
  const c = cam(sec);

  const typed1 = Math.min(TYPE1.length, Math.floor(Math.max(0, sec - 0.5) * 13));
  const typed2 = Math.min(TYPE2.length, Math.floor(Math.max(0, sec - 32.2) * 17));
  const caret = Math.floor(frame / 16) % 2 === 0;

  // 岛的状态机
  let mode: IslandMode = "idle";
  if (sec >= 2.2 && sec < 14.2) mode = "notice";
  else if (sec >= 14.2 && sec < 20.6) mode = "list";
  else if (sec >= 28.6 && sec < 35.0) mode = "clip";
  else if (sec >= 51.2 && sec < 59.2) mode = "meeting";
  else if (sec >= 59.2 && sec < 67.0) mode = "progress";

  const unread = sec >= 13.0 ? 3 : sec >= 9.4 ? 2 : sec >= 2.2 ? 1 : 0;
  const arrival = sec >= 13.0 ? spring({ frame: frame - 13.0 * fps, fps, config: { damping: 12, stiffness: 160, mass: 0.65 } })
    : sec >= 9.4 ? spring({ frame: frame - 9.4 * fps, fps, config: { damping: 12, stiffness: 160, mass: 0.65 } })
    : sec >= 2.2 ? spring({ frame: frame - 2.2 * fps, fps, config: { damping: 12, stiffness: 160, mass: 0.65 } }) : 1;

  const noticeIdx = unread >= 3 ? 2 : unread >= 2 ? 1 : 0;
  const NOTICES = [
    { icon: "app-wecom", app: "企业微信", title: "产品评审改到 15:30", body: "张伟：会议室 3F-东", when: "现在" },
    { icon: "app-wecom", app: "企业微信", title: "李工 @你", body: "接口文档我看完了，有两条注释要补", when: "刚刚" },
    { icon: "app-wecom", app: "企业微信", title: "3 条新消息", body: "王敏：评审材料我上传到群文件了", when: "1 分钟" },
  ];

  const progress = interpolate(sec, [59.5, 66.5], [18, 93], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const meetT = interpolate(sec, [51.4, 59.0], [0, 42], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });

  const themeP = interpolate(sec, [67.5, 70.5], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const dark = themeP > 0.5;
  const brand = interpolate(sec, [72.0, 75.0], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });

  return (
    <AbsoluteFill style={{ background: dark ? "#0E1116" : "#DCE4F0", overflow: "hidden" }}>
      <div style={{ position: "absolute", left: 0, top: 0, width: 7200, height: 2600, transform: `translate(${960 - c.x * c.scale}px, ${540 - c.y * c.scale}px) scale(${c.scale})`, transformOrigin: "0 0" }}>
        <div style={{ position: "absolute", inset: 0, background: dark ? "radial-gradient(2400px 1700px at 22% 8%, #1A2029 0%, #12161D 52%, #0B0E13 100%)" : "radial-gradient(2400px 1700px at 22% 10%, #EFF4FD 0%, #D9E4F4 46%, #C7D5E9 100%)" }} />

        <WordDoc
          x={300} y={300} w={1300} h={880} dark={dark}
          text={
            <>
              <div style={{ fontSize: 28, fontWeight: 700, marginBottom: 12 }}>产品评审 · 12 月 2 日</div>
              <div style={{ whiteSpace: "pre-wrap", fontSize: 16 }}>
                {TYPE1.slice(0, typed1)}
                <span style={{ opacity: caret ? 1 : 0, color: "#2E6BFF" }}>|</span>
                {typed2 > 0 && <span style={{ color: "#1F7A4D" }}>{TYPE2.slice(0, typed2)}</span>}
              </div>
              {sec > 32.4 && (
                <div style={{ marginTop: 16, padding: "9px 12px", background: "rgba(46,107,255,0.10)", borderLeft: "3px solid #2E6BFF", fontSize: 14 }}>
                  已粘贴：下周一定稿，把灵动岛的交互再做顺一点
                </div>
              )}
            </>
          }
        />

        <WeChatWin x={1850} y={380} w={1100} h={860} dark={dark} highlight={sec >= 20.6 && sec < 27 ? 0 : -1} />

        <Explorer
          x={2950} y={360} w={1150} h={860} dark={dark}
          crumb="此电脑 › 文档 › 报告"
          files={[
            { name: "评审纪要.docx", kind: "docx", meta: "今天 9:12", on: sec >= 35 && sec < 43 },
            { name: "数据.xlsx", kind: "xlsx", meta: "昨天 18:40" },
            { name: "截图.png", kind: "png", meta: "今天 8:55" },
            { name: "旧版方案.docx", kind: "docx", meta: "11 月 28 日" },
          ]}
        />

        {/* 速记纸 */}
        <div style={{ position: "absolute", left: 3950, top: 240, width: 900, height: 1160, borderRadius: 12, background: dark ? "#1D1F24" : "#FBFAF5", boxShadow: "0 46px 88px rgba(12,20,36,0.28)", padding: "28px 32px", fontFamily: T.font, color: dark ? "#DCE3EE" : "#23282F" }}>
          <div style={{ display: "flex", gap: 8 }}>
            {["今天", "评审", "想法"].map((t, i) => (
              <div key={t} style={{ fontSize: 14, padding: "6px 12px", borderRadius: 999, background: i === 1 ? (dark ? "#2E323A" : "#1F2530") : (dark ? "#262A31" : "#EDE9DF"), color: i === 1 ? "#F6F7F9" : (dark ? "#AEB6C4" : "#6A6255") }}>{t}</div>
            ))}
          </div>
          <div style={{ marginTop: 22, fontSize: 22, lineHeight: 1.9 }}>
            <div style={{ fontWeight: 800 }}>评审要点</div>
            <div style={{ marginTop: 8 }}>· 常驻 20 多 MB，不占内存</div>
            <div>· 贴图自动缩放到纸宽</div>
            <div style={{ fontWeight: 700 }}>· 加粗 / 列表随手改</div>
            <Img src={staticFile("stills/clip-light.png")} style={{ width: 700, marginTop: 16, borderRadius: 8, opacity: 0.95 }} />
          </div>
        </div>

        {/* 会议窗口 */}
        <WinFrame x={4900} y={400} w={1000} h={760} title="会议 · 后台录音" dark={dark}>
          <div style={{ padding: "36px 40px", fontFamily: T.font, color: dark ? "#DCE3EE" : "#222A36" }}>
            <div style={{ display: "flex", alignItems: "center", gap: 16 }}>
              <div style={{ width: 14, height: 14, borderRadius: 7, background: "#FF5A46" }} />
              <div style={{ fontSize: 28, fontWeight: 700 }}>录音中</div>
              <div style={{ marginLeft: "auto", fontSize: 34, fontVariantNumeric: "tabular-nums" }}>
                {String(Math.floor(meetT / 60)).padStart(2, "0")}:{String(Math.floor(meetT % 60)).padStart(2, "0")}
              </div>
            </div>
            <div style={{ display: "flex", alignItems: "flex-end", gap: 5, height: 160, marginTop: 32 }}>
              {Array.from({ length: 44 }).map((_, i) => (
                <div key={i} style={{ flex: 1, height: 18 + Math.abs(Math.sin(i * 0.6 + meetT * 1.4)) * 118, borderRadius: 3, background: "linear-gradient(180deg,#4C9AFF,#2E6BFF)" }} />
              ))}
            </div>
            <div style={{ marginTop: 24, fontSize: 18, color: dark ? "#96A0B0" : "#5A6478" }}>麦克风 + 系统声音双轨 · 结束后自动归档 MP3</div>
          </div>
        </WinFrame>

        {/* 下载：资源管理器 */}
        <Explorer
          x={5900} y={320} w={1200} h={860} dark={dark}
          crumb="此电脑 › 下载"
          files={[
            { name: "素材包.zip", kind: "zip", meta: `下载中 ${Math.round(progress)}%`, on: true },
            { name: "片头.mov", kind: "png", meta: "今天 8:31" },
            { name: "配乐.mp3", kind: "png", meta: "今天 8:30" },
          ]}
        />
      </div>

      {/* 任务栏 */}
      <div style={{ position: "absolute", left: 0, right: 0, bottom: 0, height: 54, background: dark ? "rgba(18,21,27,0.94)" : "rgba(247,250,254,0.92)", borderTop: dark ? "1px solid rgba(255,255,255,0.06)" : "1px solid rgba(206,217,232,0.9)", display: "flex", alignItems: "center", justifyContent: "center", gap: 14 }}>
        <AppIcon kind="explorer" size={26} />
        <AppIcon kind="word" size={26} />
        <Img src={staticFile("stills/app-chrome.png")} style={{ width: 26, height: 26, borderRadius: 7, opacity: 0.94 }} />
        <Img src={staticFile("stills/app-wechat.png")} style={{ width: 26, height: 26, borderRadius: 7, opacity: 0.94 }} />
        <div style={{ width: 26, height: 26, borderRadius: 7, background: "#2E6BFF" }} />
      </div>

      {/* 岛：屏幕顶部，唯一表面 */}
      {brand < 1 && (
        <div style={{ position: "absolute", left: 0, right: 0, top: 34, display: "flex", justifyContent: "center" }}>
          <Island
            mode={mode}
            t={arrival}
            unread={mode === "notice" || mode === "list" ? unread : 0}
            notice={NOTICES[noticeIdx]}
            progress={progress}
            meeting={meetT}
            clipText="下周一定稿：把灵动岛的交互再做顺一点"
          />
        </div>
      )}

      {/* 落版 */}
      {brand > 0 && (
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", background: "radial-gradient(920px 660px at 50% 46%, rgba(22,28,38,0.60) 0%, rgba(8,10,14,0.94) 100%)", opacity: brand }}>
          <div style={{ fontFamily: T.font, textAlign: "center" }}>
            <div style={{ fontSize: 124, fontWeight: 800, color: "#FAFBFD", letterSpacing: -1 }}>岛记</div>
            <div style={{ marginTop: 18, fontSize: 36, color: "rgba(238,243,250,0.88)", letterSpacing: 6 }}>轻量 · 高效 · 顺滑</div>
            <div style={{ marginTop: 14, fontSize: 24, color: "rgba(226,234,246,0.60)", letterSpacing: 2 }}>常驻 20 多 MB · 所有数据只在本机</div>
          </div>
        </AbsoluteFill>
      )}
    </AbsoluteFill>
  );
};
