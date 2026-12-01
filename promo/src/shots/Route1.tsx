import { AbsoluteFill, Easing, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { T } from "../theme";

/**
 * 拍 1–3（0–25 s）：一条连续路线，一次不切。
 *
 * 世界 4800×2700：评审纪要（左）→ 群聊（中）→ 企业微信会话（右）。
 * 镜头沿对角线移动；岛固定在屏幕顶部（它属于屏幕，不属于桌面）。
 * 打字是前景线索，岛收消息是顶部线索——两条同时进行，才看得出"不打断"。
 */
const TYPE = "产品评审 · 12 月 2 日\n一、岛体再轻一点，常驻 70MB 以内\n二、剪贴板里的图片要能直接粘回去\n三、会议录完自动归档，文件名带日期\n四、通知用应用自己的 logo，不用自绘占位";
const TYPE_START = 0.6;      // 秒
const TYPE_CPS = 14;         // 每秒出字数（和打字音效节奏一致）

const MSGS = [
  { app: "企业微信", who: "张伟", text: "产品评审改到 15:30，会议室 3F-东", at: "现在" },
  { app: "企业微信", who: "李工", text: "@你 接口文档我看完了，有两条注释要补", at: "刚刚" },
  { app: "企业微信", who: "王敏", text: "评审材料我上传到群文件了", at: "1 分钟" },
];

export const Route1: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const sec = frame / fps;

  // ── 镜头：一条路径，从纪要拉到群聊再到会话；全程连续，无切点
  const camP = Easing.bezier(0.42, 0, 0.28, 1)(interpolate(sec, [0, 25], [0, 1], { extrapolateRight: "clamp" }));
  // camera target = the window being worked in, in world coordinates
  const camX = interpolate(camP, [0, 0.55, 1], [960, 2400, 3740]);
  const camY = interpolate(camP, [0, 0.55, 1], [760, 830, 810]);
  const camScale = interpolate(camP, [0, 0.55, 1], [1.02, 0.92, 1.0]);

  // ── 打字：字一个个出现
  const typed = Math.min(TYPE.length, Math.floor(Math.max(0, sec - TYPE_START) * TYPE_CPS));
  const caretOn = Math.floor(frame / 16) % 2 === 0;

  // ── 岛：三条消息依次落下，未读累加
  const msg1 = spring({ frame: frame - 2.0 * fps, fps, config: { damping: 16, stiffness: 120, mass: 0.9 } });
  const msg2 = spring({ frame: frame - 9.5 * fps, fps, config: { damping: 16, stiffness: 120, mass: 0.9 } });
  const msg3 = spring({ frame: frame - 13.0 * fps, fps, config: { damping: 16, stiffness: 120, mass: 0.9 } });
  const unread = (msg1 > 0.2 ? 1 : 0) + (msg2 > 0.2 ? 1 : 0) + (msg3 > 0.2 ? 1 : 0);

  // ── 拍 3：点一下，岛展开成消息列表
  const pressAt = 18.4;
  const press = interpolate(sec, [pressAt, pressAt + 0.12, pressAt + 0.35], [0, 1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const open = spring({ frame: frame - (pressAt + 0.15) * fps, fps, config: { damping: 20, stiffness: 95, mass: 1 } });
  const panelH = 96 + 250 * open;

  // 光标路径：从文档 → 岛上 → 悬停
  const cursorPath = interpolate(sec, [17.6, 18.4], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp", easing: Easing.bezier(0.3, 0, 0.2, 1) });
  const cx = 640 + (960 - 640) * cursorPath;
  const cy = 520 + (86 - 520) * cursorPath;

  return (
    <AbsoluteFill style={{ background: "#DDE5F0", overflow: "hidden" }}>
      {/* ── 世界层：桌面 + 三个窗口，随镜头移动 */}
      <div style={{ position: "absolute", left: 0, top: 0, width: 4800, height: 2700, transform: `translate(${960 - camX * camScale}px, ${540 - camY * camScale}px) scale(${camScale})`, transformOrigin: "0 0" }}>
        {/* 壁纸 */}
        <div style={{ position: "absolute", inset: 0, background: "radial-gradient(2200px 1500px at 22% 14%, #EDF3FC 0%, #D9E4F4 46%, #C8D6EA 100%)" }} />
        <div style={{ position: "absolute", left: 2400, top: -300, width: 1800, height: 1800, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(120,170,255,0.30), rgba(120,170,255,0))", filter: "blur(90px)" }} />

        {/* 窗口 1：评审纪要（用户正在写） */}
        <div style={{ position: "absolute", left: 300, top: 300, width: 1320, height: 900, borderRadius: 16, background: "#FFFFFF", boxShadow: "0 50px 90px rgba(24,40,72,0.22)", overflow: "hidden" }}>
          <div style={{ height: 50, background: "#F7F9FC", borderBottom: "1px solid #E6EBF3", display: "flex", alignItems: "center", gap: 8, padding: "0 16px" }}>
            <div style={{ width: 12, height: 12, borderRadius: 6, background: "#FF5F57" }} />
            <div style={{ width: 12, height: 12, borderRadius: 6, background: "#FEBC2E" }} />
            <div style={{ width: 12, height: 12, borderRadius: 6, background: "#28C840" }} />
            <div style={{ marginLeft: 16, fontFamily: T.font, fontSize: 16, color: "#5A6478" }}>评审纪要.md — Typora</div>
          </div>
          <div style={{ padding: "40px 52px", fontFamily: T.font, fontSize: 27, lineHeight: 1.95, color: "#25303F", whiteSpace: "pre-wrap" }}>
            {TYPE.slice(0, typed)}
            <span style={{ opacity: caretOn ? 1 : 0, color: "#2E6BFF" }}>|</span>
          </div>
        </div>

        {/* 窗口 2：项目群（右侧，随镜头进入视野） */}
        <div style={{ position: "absolute", left: 1900, top: 420, width: 1000, height: 820, borderRadius: 16, background: "#FFFFFF", boxShadow: "0 46px 84px rgba(24,40,72,0.20)", overflow: "hidden" }}>
          <div style={{ height: 48, background: "#F5F8FC", borderBottom: "1px solid #E7ECF4", display: "flex", alignItems: "center", padding: "0 18px", fontFamily: T.font, fontSize: 16, color: "#5A6478" }}>项目群 · 8 人</div>
          {MSGS.map((m, i) => (
            <div key={i} style={{ display: "flex", gap: 14, padding: "22px 20px", alignItems: "flex-start" }}>
              <div style={{ width: 40, height: 40, borderRadius: 20, background: ["#C9D8F5", "#F3D5C0", "#D5E8D4"][i] }} />
              <div style={{ flex: 1, fontFamily: T.font }}>
                <div style={{ fontSize: 14, color: "#8A93A5" }}>{m.who}</div>
                <div style={{ fontSize: 20, color: "#2A3442", marginTop: 6, lineHeight: 1.55 }}>{m.text}</div>
              </div>
            </div>
          ))}
        </div>

        {/* 窗口 3：企业微信会话（最右） */}
        <div style={{ position: "absolute", left: 3180, top: 360, width: 1120, height: 900, borderRadius: 16, background: "#FFFFFF", boxShadow: "0 46px 84px rgba(24,40,72,0.20)", overflow: "hidden" }}>
          <div style={{ height: 54, background: "#F2F5FA", borderBottom: "1px solid #E4EAF2", display: "flex", alignItems: "center", gap: 12, padding: "0 18px" }}>
            <Img src={staticFile("stills/app-wecom.png")} style={{ width: 28, height: 28, borderRadius: 8 }} />
            <div style={{ fontFamily: T.font, fontSize: 16, color: "#3A4658" }}>企业微信 · 张伟</div>
          </div>
          <div style={{ padding: "26px 22px", fontFamily: T.font }}>
            {[0, 1, 2].map((i) => (
              <div key={i} style={{ display: "flex", gap: 12, marginBottom: 20 }}>
                <div style={{ width: 36, height: 36, borderRadius: 18, background: "#C9D8F5" }} />
                <div style={{ background: i === 2 ? "#E8F0FE" : "#F4F6FA", borderRadius: 12, padding: "14px 16px", fontSize: 19, color: "#2A3442", maxWidth: 720 }}>
                  {i === 0 ? "产品评审改到 15:30，会议室 3F-东" : i === 1 ? "材料我已经传到群文件了" : "好的，我 15:20 到，先对一下接口那两条注释"}
                </div>
              </div>
            ))}
          </div>
        </div>
      </div>

      {/* ── 屏幕层：任务栏（固定在屏幕底部） */}
      <div style={{ position: "absolute", left: 0, right: 0, bottom: 0, height: 56, background: "rgba(247,250,254,0.9)", borderTop: "1px solid rgba(208,219,234,0.9)", display: "flex", alignItems: "center", justifyContent: "center", gap: 16 }}>
        {[0, 1, 2, 3].map((i) => <div key={i} style={{ width: 32, height: 32, borderRadius: 9, background: "#C9D4E4" }} />)}
        <div style={{ width: 32, height: 32, borderRadius: 9, background: "#2E6BFF" }} />
      </div>

      {/* ── 岛：固定在屏幕顶部，窗口从它下面滑过 */}
      <div style={{ position: "absolute", left: "50%", top: 34, transform: `translateX(-50%) scale(${1 - 0.03 * press})`, width: 520, display: "flex", flexDirection: "column", alignItems: "center" }}>
        <div style={{ position: "relative", filter: "drop-shadow(0 20px 32px rgba(10,16,28,0.34))" }}>
          <Img src={staticFile("stills/pill.png")} style={{ width: 500, height: "auto", display: "block" }} />
          <div style={{ position: "absolute", left: "48.89%", top: "23.53%", width: "18.01%", height: "32.13%", display: "flex", alignItems: "center", justifyContent: "center", fontFamily: T.num, fontSize: 16, fontWeight: 600, color: "#EDF1F8" }}>23:58</div>
          {unread > 0 && (
            <div style={{ position: "absolute", right: -6, top: -6, minWidth: 26, height: 26, borderRadius: 13, background: "#FF453A", color: "#fff", fontFamily: T.num, fontSize: 15, fontWeight: 700, display: "flex", alignItems: "center", justifyContent: "center", padding: "0 6px", boxShadow: "0 6px 14px rgba(255,69,58,0.45)" }}>
              {unread}
            </div>
          )}
        </div>

        {/* 三条消息：前两条叠成摘要，第三条之后再展开成列表 */}
        <div style={{ width: 520, height: panelH, marginTop: 10, borderRadius: 22, background: "rgba(18,20,26,0.97)", boxShadow: "0 22px 44px rgba(10,16,28,0.34)", border: "1px solid rgba(255,255,255,0.10)", overflow: "hidden", fontFamily: T.font, opacity: Math.max(msg1, open) }}>
          {/* 摘要态：只在未展开时出现 */}
          <div style={{ padding: "14px 18px", display: "flex", gap: 12, alignItems: "center", opacity: 1 - open }}>
            <Img src={staticFile("stills/app-wecom.png")} style={{ width: 34, height: 34, borderRadius: 9 }} />
            <div style={{ flex: 1, minWidth: 0 }}>
              <div style={{ fontSize: 13, color: "rgba(236,242,251,0.60)" }}>企业微信 · {unread > 1 ? `${unread} 条新消息` : "现在"}</div>
              <div style={{ fontSize: 18, fontWeight: 700, color: "#F7FAFD", marginTop: 2, whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis" }}>{MSGS[Math.min(unread, 3) - 1]?.text ?? MSGS[0].text}</div>
            </div>
          </div>
          {/* 展开态：三条列表 */}
          <div style={{ padding: "12px 10px", opacity: open }}>
            {MSGS.map((m, i) => (
              <div key={i} style={{ display: "flex", gap: 12, alignItems: "center", padding: "12px 12px", borderRadius: 14, background: i === 1 ? "rgba(255,255,255,0.06)" : "transparent" }}>
                <Img src={staticFile("stills/app-wecom.png")} style={{ width: 30, height: 30, borderRadius: 8 }} />
                <div style={{ flex: 1 }}>
                  <div style={{ fontSize: 15, color: "#F2F6FC", fontWeight: 600 }}>{m.who} <span style={{ color: "rgba(230,236,246,0.45)", fontWeight: 400 }}>· {m.at}</span></div>
                  <div style={{ fontSize: 15, color: "rgba(232,238,248,0.72)", marginTop: 3, whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis" }}>{m.text}</div>
                </div>
              </div>
            ))}
          </div>
        </div>
      </div>

      {/* ── 光标 */}
      {sec > 17.5 && (
        <div style={{ position: "absolute", left: cx, top: cy, filter: "drop-shadow(0 8px 16px rgba(10,16,28,0.35))" }}>
          <svg width="34" height="44" viewBox="0 0 34 44">
            <path d="M2 2 L2 32 L10 24 L16 38 L23 35 L17 21 L28 20 Z" fill="#FFFFFF" stroke="#2A3442" strokeWidth="2" strokeLinejoin="round" />
          </svg>
        </div>
      )}
    </AbsoluteFill>
  );
};
