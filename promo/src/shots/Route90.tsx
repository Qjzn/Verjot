import { AbsoluteFill, Easing, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { T } from "../theme";

/**
 * 岛记 90 秒 · 一条路线，不切镜头
 *
 * 世界 8200×2700 上排着六个窗口，镜头沿路线走，岛固定在屏幕顶部。
 * 十拍：① 打字收消息 ② 未读累加 ③ 点开列表 ④ 跳到会话 ⑤ 复制粘贴
 *      ⑥ 速记贴图 ⑦ 会议录音 ⑧ 下载进度 ⑨ 主题切换 ⑩ 落版（常驻 20 多 MB）
 */
const W = { editor: 960, chat: 2400, wecom: 3740, sticky: 4750, meeting: 5950, browser: 7250 };

const TYPE1 = "产品评审 · 12 月 2 日\n一、岛体再轻一点，常驻 20 多 MB\n二、剪贴板里的图片要能直接粘回去\n三、会议录完自动归档，文件名带日期\n四、通知用应用自己的 logo";
const TYPE2 = "\n\n结论：交互再顺一点，图片直接可粘贴。";

const MSGS = [
  { who: "张伟", text: "产品评审改到 15:30，会议室 3F-东", at: "现在" },
  { who: "李工", text: "@你 接口文档我看完了，有两条注释要补", at: "刚刚" },
  { who: "王敏", text: "评审材料我上传到群文件了", at: "1 分钟" },
];

const win = (f: number, a: number, b: number) => f >= a && f < b;

/** 相机：沿一条路线走，返回屏幕坐标与缩放；segments 之间用平滑曲线连接 */
const useCamera = (sec: number) => {
  const keys: Array<[number, number, number, number]> = [
    // [time, worldX, worldY, scale]
    [0, W.editor + 170, 780, 0.90],
    [8, W.editor + 230, 785, 0.90],
    [16, W.chat - 420, 805, 0.90],
    [25, W.chat, 830, 0.92],
    [33, W.wecom - 160, 820, 0.95],
    [36.5, W.wecom, 810, 1.0],
    [40, W.editor + 170, 780, 0.90],
    [50, W.sticky, 850, 0.93],
    [59, W.meeting, 790, 0.95],
    [68, W.browser, 760, 0.93],
    [77, 3400, 800, 0.42],
    [90, 3600, 780, 0.40],
  ];
  let i = 0;
  while (i < keys.length - 2 && sec >= keys[i + 1][0]) i++;
  const [t0, x0, y0, s0] = keys[i];
  const [t1, x1, y1, s1] = keys[i + 1];
  const p = Math.max(0, Math.min(1, (sec - t0) / Math.max(0.001, t1 - t0)));
  const e = p * p * (3 - 2 * p);
  return {
    x: x0 + (x1 - x0) * e,
    y: y0 + (y1 - y0) * e,
    scale: s0 + (s1 - s0) * e,
    fast: sec > 33 && sec < 37,   // the "switch back" move is quicker
  };
};

const Win: React.FC<{ x: number; y: number; w: number; h: number; title: string; icon?: string; children?: React.ReactNode; dim?: number }> = ({ x, y, w, h, title, icon, children, dim = 0 }) => (
  <div style={{ position: "absolute", left: x, top: y, width: w, height: h, borderRadius: 16, background: "#FFFFFF", boxShadow: "0 50px 92px rgba(24,40,72,0.22)", overflow: "hidden", filter: dim ? `brightness(${1 - dim})` : undefined }}>
    <div style={{ height: 50, background: "#F7F9FC", borderBottom: "1px solid #E7ECF4", display: "flex", alignItems: "center", gap: 9, padding: "0 16px" }}>
      <div style={{ width: 12, height: 12, borderRadius: 6, background: "#FF5F57" }} />
      <div style={{ width: 12, height: 12, borderRadius: 6, background: "#FEBC2E" }} />
      <div style={{ width: 12, height: 12, borderRadius: 6, background: "#28C840" }} />
      {icon && <Img src={staticFile(`stills/${icon}.png`)} style={{ width: 24, height: 24, borderRadius: 7, marginLeft: 10 }} />}
      <div style={{ marginLeft: icon ? 6 : 16, fontFamily: T.font, fontSize: 15, color: "#5A6478" }}>{title}</div>
    </div>
    {children}
  </div>
);

export const Route90: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const sec = frame / fps;
  const cam = useCamera(sec);

  // ── 打字
  const typed1 = Math.min(TYPE1.length, Math.floor(Math.max(0, sec - 0.6) * 13));
  const typed2 = Math.min(TYPE2.length, Math.floor(Math.max(0, sec - 37.6) * 16));
  const caret = Math.floor(frame / 16) % 2 === 0;

  // ── 岛的状态
  const m1 = spring({ frame: frame - 2.0 * fps, fps, config: { damping: 16, stiffness: 120, mass: 0.9 } });
  const m2 = spring({ frame: frame - 9.5 * fps, fps, config: { damping: 16, stiffness: 120, mass: 0.9 } });
  const m3 = spring({ frame: frame - 13.0 * fps, fps, config: { damping: 16, stiffness: 120, mass: 0.9 } });
  const unread = (m1 > 0.2 ? 1 : 0) + (m2 > 0.2 ? 1 : 0) + (m3 > 0.2 ? 1 : 0);

  const pressAt = 18.4;
  const press = interpolate(sec, [pressAt, pressAt + 0.1, pressAt + 0.3], [0, 1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const open = spring({ frame: frame - (pressAt + 0.12) * fps, fps, config: { damping: 21, stiffness: 92, mass: 1 } });
  const closeAt = 26.2;
  const closed = interpolate(sec, [closeAt, closeAt + 0.5], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const listOpen = open * (1 - closed);

  // 剪贴板一行（35s）与进度/会议/轻量
  const clipIn = spring({ frame: frame - 35.0 * fps, fps, config: { damping: 17, stiffness: 120, mass: 0.9 } });
  const pasteDone = interpolate(sec, [38.0, 38.4], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const progress = interpolate(sec, [60.5, 68.0], [18, 93], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const meetT = interpolate(sec, [51.5, 59.5], [0, 42], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const themeP = interpolate(sec, [72.5, 75.5], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const dot = interpolate(sec, [78.5, 80.5], [1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const brand = interpolate(sec, [80.5, 83.5], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });

  const dark = themeP > 0.5;

  return (
    <AbsoluteFill style={{ background: dark ? "#0F1218" : "#DDE5F0", overflow: "hidden" }}>
      {/* 世界 */}
      <div style={{ position: "absolute", left: 0, top: 0, width: 8200, height: 2700, transform: `translate(${960 - cam.x * cam.scale}px, ${540 - cam.y * cam.scale}px) scale(${cam.scale})`, transformOrigin: "0 0" }}>
        <div style={{ position: "absolute", inset: 0, background: dark ? "radial-gradient(2600px 1800px at 20% 10%, #1D2432 0%, #131822 52%, #0C0F15 100%)" : "radial-gradient(2600px 1800px at 22% 12%, #EFF4FD 0%, #DAE5F5 46%, #C9D7EB 100%)" }} />

        {/* ① 评审纪要 */}
        <Win x={300} y={300} w={1320} h={900} title="评审纪要.md — Typora">
          <div style={{ padding: "40px 52px", fontFamily: T.font, fontSize: 27, lineHeight: 1.95, color: dark ? "#DDE4EF" : "#25303F", whiteSpace: "pre-wrap" }}>
            {TYPE1.slice(0, typed1)}
            <span style={{ opacity: caret ? 1 : 0, color: "#2E6BFF" }}>|</span>
            {typed2 > 0 && <span style={{ color: "#1F7A4D" }}>{TYPE2.slice(0, typed2)}</span>}
          </div>
          {/* 粘贴回来的瞬间：一段高亮 */}
          {pasteDone > 0 && (
            <div style={{ position: "absolute", left: 46, bottom: 120, padding: "8px 14px", borderRadius: 8, background: pasteDone > 0.99 ? "rgba(46,107,255,0.12)" : "rgba(46,107,255,0.35)", fontFamily: T.font, fontSize: 21, color: "#1B3A6B", opacity: pasteDone }}>
              已粘贴：下周一定稿：把灵动岛的交互再做顺一点
            </div>
          )}
        </Win>

        {/* ② 项目群 */}
        <Win x={1900} y={420} w={1000} h={820} title="项目群 · 8 人" dim={win(sec, 25, 33) ? 0.02 : 0}>
          {MSGS.map((m, i) => (
            <div key={i} style={{ display: "flex", gap: 14, padding: "22px 20px", alignItems: "flex-start" }}>
              <div style={{ width: 40, height: 40, borderRadius: 20, background: ["#C9D8F5", "#F3D5C0", "#D5E8D4"][i] }} />
              <div style={{ flex: 1, fontFamily: T.font }}>
                <div style={{ fontSize: 14, color: "#8A93A5" }}>{m.who}</div>
                <div style={{ fontSize: 20, color: "#2A3442", marginTop: 6, lineHeight: 1.55 }}>{m.text}</div>
              </div>
            </div>
          ))}
        </Win>

        {/* ③ 企业微信会话 */}
        <Win x={3180} y={360} w={1120} h={900} title="企业微信 · 张伟" icon="app-wecom">
          <div style={{ padding: "26px 22px", fontFamily: T.font }}>
            {["产品评审改到 15:30，会议室 3F-东", "材料我已经传到群文件了", "好的，我 15:20 到，先对一下接口那两条注释"].map((t, i) => {
              const hl = i === 0 && interpolate(sec, [28, 29.2, 32, 33], [0, 1, 1, 0.3], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }) > 0.4;
              return (
                <div key={i} style={{ display: "flex", gap: 12, marginBottom: 20 }}>
                  <div style={{ width: 36, height: 36, borderRadius: 18, background: "#C9D8F5" }} />
                  <div style={{ background: hl ? "#DCEAFE" : "#F4F6FA", boxShadow: hl ? "0 0 0 2px #2E6BFF inset" : "none", borderRadius: 12, padding: "14px 16px", fontSize: 19, color: "#2A3442", maxWidth: 760 }}>{t}</div>
                </div>
              );
            })}
          </div>
        </Win>

        {/* ④ 速记纸 */}
        <div style={{ position: "absolute", left: 4280, top: 240, width: 940, height: 1180, borderRadius: 14, background: "#FBFAF5", boxShadow: "0 54px 96px rgba(24,40,72,0.26)", transform: `rotate(${interpolate(sec, [42, 45], [-4, -1.5], { extrapolateLeft: "clamp", extrapolateRight: "clamp" })}deg)`, fontFamily: T.font, overflow: "hidden" }}>
          <div style={{ padding: "26px 30px 0", display: "flex", gap: 8 }}>
            {["今天", "评审", "想法"].map((t, i) => (
              <div key={t} style={{ fontSize: 15, padding: "6px 12px", borderRadius: 999, background: i === 1 ? "#1F2530" : "#EDE9DF", color: i === 1 ? "#F6F7F9" : "#6A6255" }}>{t}</div>
            ))}
          </div>
          <div style={{ padding: "26px 34px", fontSize: 26, lineHeight: 1.9, color: "#23282F" }}>
            <div style={{ fontWeight: 800 }}>评审要点</div>
            <div style={{ marginTop: 10 }}>1. 常驻 20 多 MB，不占内存</div>
            <div>2. 贴图自动缩放到纸宽</div>
            <div>3. 加粗 / 列表随手改</div>
            <Img src={staticFile("stills/clip-light.png")} style={{ width: 640, marginTop: 18, borderRadius: 10, boxShadow: "0 10px 24px rgba(0,0,0,0.12)" }} />
            <div style={{ marginTop: 16, fontSize: 20, color: "#6A6255" }}>图片自动适应纸宽，不撑破版面</div>
          </div>
        </div>

        {/* ⑤ 会议面板 */}
        <Win x={5400} y={400} w={1100} h={760} title="会议 · 后台录音">
          <div style={{ padding: "40px 44px", fontFamily: T.font }}>
            <div style={{ display: "flex", alignItems: "center", gap: 18 }}>
              <div style={{ width: 16, height: 16, borderRadius: 8, background: "#FF5A46" }} />
              <div style={{ fontSize: 34, fontWeight: 700, color: "#222A36" }}>录音中</div>
              <div style={{ marginLeft: "auto", fontSize: 40, color: "#222A36", fontVariantNumeric: "tabular-nums" }}>
                {String(Math.floor(meetT / 60)).padStart(2, "0")}:{String(Math.floor(meetT % 60)).padStart(2, "0")}
              </div>
            </div>
            <div style={{ display: "flex", alignItems: "flex-end", gap: 6, height: 180, marginTop: 40 }}>
              {Array.from({ length: 46 }).map((_, i) => {
                const h = 20 + Math.abs(Math.sin((i * 0.7) + meetT)) * 120;
                return <div key={i} style={{ flex: 1, height: h, borderRadius: 4, background: "linear-gradient(180deg,#4C9AFF,#2E6BFF)" }} />;
              })}
            </div>
            <div style={{ marginTop: 28, fontSize: 22, color: "#5A6478" }}>麦克风 + 系统声音双轨 · 结束后自动归档 MP3</div>
          </div>
        </Win>

        {/* ⑥ 浏览器下载 */}
        <Win x={6600} y={300} w={1300} h={900} title="Chrome — 素材下载" icon="app-chrome">
          <div style={{ padding: "40px 46px", fontFamily: T.font }}>
            <div style={{ height: 26, borderRadius: 13, background: "#EDF1F7", overflow: "hidden" }}>
              <div style={{ width: `${progress}%`, height: "100%", background: "linear-gradient(90deg,#2E6BFF,#4C9AFF)" }} />
            </div>
            <div style={{ marginTop: 18, fontSize: 26, color: "#222A36" }}>素材包.zip · {Math.round(progress)}%</div>
            <div style={{ marginTop: 26, fontSize: 19, color: "#6A7385" }}>进度同时显示在岛上，你不用切窗口</div>
          </div>
        </Win>
      </div>

      {/* 屏幕层：任务栏 */}
      <div style={{ position: "absolute", left: 0, right: 0, bottom: 0, height: 56, background: dark ? "rgba(18,22,30,0.92)" : "rgba(247,250,254,0.9)", borderTop: dark ? "1px solid rgba(255,255,255,0.06)" : "1px solid rgba(208,219,234,0.9)", display: "flex", alignItems: "center", justifyContent: "center", gap: 16 }}>
        {[0, 1, 2, 3].map((i) => <div key={i} style={{ width: 32, height: 32, borderRadius: 9, background: dark ? "#2A3242" : "#C9D4E4" }} />)}
        <div style={{ width: 32, height: 32, borderRadius: 9, background: "#2E6BFF" }} />
      </div>

      {/* 岛：固定在屏幕顶部 */}
      {brand < 1 && (
        <div style={{ position: "absolute", left: "50%", top: 34, transform: `translateX(-50%) scale(${(1 - 0.03 * press) * (0.35 + 0.65 * dot)})`, width: 520, display: "flex", flexDirection: "column", alignItems: "center", opacity: brand >= 1 ? 0 : 1 }}>
          <div style={{ position: "relative", filter: "drop-shadow(0 20px 32px rgba(10,16,28,0.34))" }}>
            <Img src={staticFile("stills/pill.png")} style={{ width: 500, height: "auto", display: "block" }} />
            <div style={{ position: "absolute", left: "48.89%", top: "23.53%", width: "18.01%", height: "32.13%", display: "flex", alignItems: "center", justifyContent: "center", fontFamily: T.num, fontSize: 16, fontWeight: 600, color: "#EDF1F8" }}>23:58</div>
            {unread > 0 && sec < 26 && (
              <div style={{ position: "absolute", right: -6, top: -6, minWidth: 26, height: 26, borderRadius: 13, background: "#FF453A", color: "#fff", fontFamily: T.num, fontSize: 15, fontWeight: 700, display: "flex", alignItems: "center", justifyContent: "center", padding: "0 6px" }}>{unread}</div>
            )}
          </div>

          {/* 消息 / 剪贴板 / 进度 / 会议：一个小胶囊抽屉 */}
          <div style={{ width: 520, marginTop: 10, borderRadius: 22, background: "rgba(18,20,26,0.97)", border: "1px solid rgba(255,255,255,0.10)", boxShadow: "0 22px 44px rgba(10,16,28,0.34)", overflow: "hidden", fontFamily: T.font, height: listOpen > 0.02 ? 96 + 244 * listOpen : sec < 26 ? 96 : 92, opacity: sec < 26 ? Math.max(m1, 0.0) : 1 }}>
            {/* 通知摘要（0–26s） */}
            {sec < 26 && (
              <div style={{ padding: "13px 18px", display: "flex", gap: 12, alignItems: "center", opacity: 1 - listOpen }}>
                <Img src={staticFile("stills/app-wecom.png")} style={{ width: 34, height: 34, borderRadius: 9 }} />
                <div style={{ flex: 1, minWidth: 0 }}>
                  <div style={{ fontSize: 13, color: "rgba(236,242,251,0.60)" }}>企业微信 · {unread > 1 ? `${unread} 条新消息` : "现在"}</div>
                  <div style={{ fontSize: 18, fontWeight: 700, color: "#F7FAFD", marginTop: 2, whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis" }}>{MSGS[Math.max(0, Math.min(unread, 3) - 1)].text}</div>
                </div>
              </div>
            )}
            {/* 展开列表（18.5–26s） */}
            {listOpen > 0.02 && (
              <div style={{ padding: "8px 10px", opacity: listOpen }}>
                {MSGS.map((m, i) => (
                  <div key={i} style={{ display: "flex", gap: 12, alignItems: "center", padding: "11px 12px", borderRadius: 14, background: i === 0 ? "rgba(255,255,255,0.07)" : "transparent" }}>
                    <Img src={staticFile("stills/app-wecom.png")} style={{ width: 28, height: 28, borderRadius: 8 }} />
                    <div style={{ flex: 1 }}>
                      <div style={{ fontSize: 14, color: "#F2F6FC", fontWeight: 600 }}>{m.who} <span style={{ color: "rgba(230,236,246,0.45)", fontWeight: 400 }}>· {m.at}</span></div>
                      <div style={{ fontSize: 14, color: "rgba(232,238,248,0.72)", marginTop: 2, whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis" }}>{m.text}</div>
                    </div>
                  </div>
                ))}
              </div>
            )}
            {/* 剪贴板记录（34–42s） */}
            {win(sec, 34, 42.5) && (
              <div style={{ padding: "14px 18px", display: "flex", gap: 12, alignItems: "center", opacity: clipIn }}>
                <div style={{ width: 34, height: 34, borderRadius: 9, background: "rgba(46,107,255,0.18)", display: "flex", alignItems: "center", justifyContent: "center", fontSize: 16, color: "#8FB6FF" }}>文</div>
                <div style={{ flex: 1, minWidth: 0 }}>
                  <div style={{ fontSize: 13, color: "rgba(236,242,251,0.60)" }}>刚复制 · 文本</div>
                  <div style={{ fontSize: 17, fontWeight: 600, color: "#F7FAFD", marginTop: 2, whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis" }}>下周一定稿：把灵动岛的交互再做顺一点</div>
                </div>
              </div>
            )}
            {/* 会议（50–60s） */}
            {win(sec, 50, 60) && (
              <div style={{ padding: "14px 18px", display: "flex", gap: 12, alignItems: "center" }}>
                <div style={{ width: 12, height: 12, borderRadius: 6, background: "#FF5A46" }} />
                <div style={{ fontFamily: T.num, fontSize: 20, color: "#F2F6FC" }}>{String(Math.floor(meetT / 60)).padStart(2, "0")}:{String(Math.floor(meetT % 60)).padStart(2, "0")}</div>
                <div style={{ flex: 1, display: "flex", gap: 3, alignItems: "flex-end", height: 26 }}>
                  {Array.from({ length: 24 }).map((_, i) => (
                    <div key={i} style={{ flex: 1, height: 6 + Math.abs(Math.sin(i * 0.9 + meetT * 2)) * 18, background: "#4C9AFF", borderRadius: 2, opacity: 0.85 }} />
                  ))}
                </div>
              </div>
            )}
            {/* 进度（60–69s） */}
            {win(sec, 60, 69.5) && (
              <div style={{ padding: "13px 18px", display: "flex", gap: 12, alignItems: "center" }}>
                <Img src={staticFile("stills/app-chrome.png")} style={{ width: 32, height: 32, borderRadius: 9 }} />
                <div style={{ flex: 1 }}>
                  <div style={{ fontSize: 14, color: "rgba(236,242,251,0.62)" }}>Chrome · 素材包.zip</div>
                  <div style={{ marginTop: 7, height: 6, borderRadius: 3, background: "rgba(255,255,255,0.12)" }}>
                    <div style={{ width: `${progress}%`, height: "100%", borderRadius: 3, background: "linear-gradient(90deg,#2E6BFF,#8FB6FF)" }} />
                  </div>
                </div>
                <div style={{ fontFamily: T.num, fontSize: 18, color: "#F2F6FC" }}>{Math.round(progress)}%</div>
              </div>
            )}
          </div>
        </div>
      )}

      {/* 落版 */}
      {brand > 0 && (
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", background: "radial-gradient(900px 640px at 50% 46%, rgba(26,32,44,0.55) 0%, rgba(10,12,17,0.92) 100%)", opacity: brand }}>
          <div style={{ display: "flex", flexDirection: "column", alignItems: "center", fontFamily: T.font, transform: `scale(${0.94 + 0.06 * brand})` }}>
            <div style={{ fontSize: 132, fontWeight: 800, color: "#FAFBFD", letterSpacing: -2 }}>岛记</div>
            <div style={{ marginTop: 22, fontSize: 40, color: "rgba(236,242,251,0.86)", letterSpacing: 6 }}>轻量 · 高效 · 顺滑</div>
            <div style={{ marginTop: 16, fontSize: 26, color: "rgba(226,234,246,0.62)", letterSpacing: 2 }}>常驻 20 多 MB · 所有数据只在本机</div>
          </div>
        </AbsoluteFill>
      )}

      {/* 光标 */}
      {sec > 17.5 && sec < 19.6 && (
        <div style={{ position: "absolute", left: 640 + 320 * interpolate(sec, [17.6, 18.4], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }), top: 520 - 434 * interpolate(sec, [17.6, 18.4], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }), filter: "drop-shadow(0 8px 16px rgba(10,16,28,0.35))" }}>
          <svg width="34" height="44" viewBox="0 0 34 44">
            <path d="M2 2 L2 32 L10 24 L16 38 L23 35 L17 21 L28 20 Z" fill="#FFFFFF" stroke="#2A3442" strokeWidth="2" strokeLinejoin="round" />
          </svg>
        </div>
      )}
    </AbsoluteFill>
  );
};
