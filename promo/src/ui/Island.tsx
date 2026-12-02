import { AbsoluteFill, Easing, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { T } from "../theme";

/**
 * 岛 · 唯一表面（v5）
 *
 * 所有内容都在同一个圆角容器里：胶囊 → 通知 → 三条列表 → 剪贴板 → 进度 → 会议。
 * 容器宽高用弹簧变化，内容用 mask 揭开；永远没有第二块浮在上面。
 */
export type IslandMode = "idle" | "notice" | "list" | "clip" | "progress" | "meeting" | "brand";

export type IslandProps = {
  mode: IslandMode;
  /** 0–1，进入该模式的进度（外层用 spring 给） */
  t?: number;
  unread?: number;
  notice?: { icon: string; app: string; title: string; body: string; when: string };
  progress?: number;
  meeting?: number;
  clipText?: string;
};

const SIZE: Record<IslandMode, { w: number; h: number }> = {
  idle: { w: 460, h: 118 },
  notice: { w: 520, h: 196 },
  list: { w: 520, h: 344 },
  clip: { w: 520, h: 150 },
  progress: { w: 520, h: 150 },
  meeting: { w: 520, h: 150 },
  brand: { w: 520, h: 300 },
};

export const Island: React.FC<IslandProps> = ({ mode, t = 1, unread = 0, notice, progress = 0, meeting = 0, clipText = "" }) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();

  // 呼吸：2 秒一个周期，1.5% 的缩放——"活着"的最小信号
  const breath = 1 + 0.015 * Math.sin((frame / fps) * Math.PI);
  // 收到消息时一次轻颤
  const arrive = t < 1 ? Math.sin(t * Math.PI * 3) * (1 - t) * 0.012 : 0;

  const target = SIZE[mode];
  const w = target.w;
  const h = target.h;

  return (
    <div style={{ width: w, height: h, borderRadius: 34, background: "linear-gradient(178deg, rgba(14,15,19,0.975) 0%, rgba(8,9,12,0.99) 100%)", boxShadow: "0 26px 54px rgba(6,10,20,0.42), inset 0 1px 0 rgba(255,255,255,0.16)", border: "1px solid rgba(255,255,255,0.07)", overflow: "hidden", transform: `scale(${breath + arrive})`, transformOrigin: "50% 0%", fontFamily: T.font, position: "relative" }}>
      {/* 玻璃上缘的一道反光：从胶囊到展开都贴住顶边 */}
      <div style={{ position: "absolute", left: "10%", right: "26%", top: 7, height: 9, borderRadius: 9, background: "linear-gradient(90deg, rgba(255,255,255,0) 0%, rgba(255,255,255,0.9) 26%, rgba(255,255,255,1) 58%, rgba(255,255,255,0) 100%)", filter: "blur(2.5px)", opacity: 0.85 }} />

      {/* ── idle：眼睛 + 时间 */}
      <div style={{ position: "absolute", inset: 0, opacity: mode === "idle" ? 1 : 0, display: "flex", alignItems: "center", padding: "0 34px" }}>
        <Img src={staticFile("stills/pill.png")} style={{ height: 46, width: "auto", opacity: 0.9 }} />
        <div style={{ marginLeft: "auto", fontFamily: T.num, fontSize: 20, fontWeight: 600, color: "#EDF1F8" }}>23:58</div>
      </div>

      {/* ── notice：一条消息，全在岛内 */}
      {mode === "notice" && notice && (
        <div style={{ padding: "16px 22px 18px" }}>
          <div style={{ display: "flex", alignItems: "center", gap: 14 }}>
            <Img src={staticFile(`stills/${notice.icon}.png`)} style={{ width: 42, height: 42, borderRadius: 11 }} />
            <div style={{ flex: 1, minWidth: 0 }}>
              <div style={{ fontSize: 13, color: "rgba(232,238,248,0.55)", letterSpacing: 0.5 }}>{notice.app} · {notice.when}</div>
              <div style={{ fontSize: 19, fontWeight: 700, color: "#F8FAFD", marginTop: 2, whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis", lineHeight: 1.3 }}>{notice.title}</div>
            </div>
          </div>
          <div style={{ marginTop: 8, fontSize: 14.5, color: "rgba(228,235,246,0.70)", whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis", lineHeight: 1.4 }}>{notice.body}</div>
        </div>
      )}

      {/* ── list：三条，全在岛内 */}
      {mode === "list" && (
        <div style={{ padding: "12px 12px" }}>
          <div style={{ fontSize: 12, color: "rgba(232,238,248,0.5)", padding: "2px 10px 8px", letterSpacing: 1 }}>企业微信 · 3 条新消息</div>
          {[
            { icon: "app-wecom", who: "张伟", text: "产品评审改到 15:30，会议室 3F-东", at: "现在", on: true },
            { icon: "app-wecom", who: "李工", text: "@你 接口文档我看完了，有两条注释要补", at: "刚刚", on: false },
            { icon: "app-wecom", who: "王敏", text: "评审材料我上传到群文件了", at: "1 分钟", on: false },
          ].map((m, i) => (
            <div key={i} style={{ display: "flex", alignItems: "center", gap: 12, padding: "10px 10px", borderRadius: 14, background: m.on ? "rgba(255,255,255,0.075)" : "transparent" }}>
              <Img src={staticFile(`stills/${m.icon}.png`)} style={{ width: 28, height: 28, borderRadius: 7 }} />
              <div style={{ flex: 1, minWidth: 0 }}>
                <div style={{ fontSize: 14, color: "#F2F6FC", fontWeight: 600 }}>{m.who}<span style={{ color: "rgba(232,238,248,0.42)", fontWeight: 400 }}> · {m.at}</span></div>
                <div style={{ fontSize: 14, color: "rgba(232,238,248,0.7)", marginTop: 2, whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis" }}>{m.text}</div>
              </div>
            </div>
          ))}
        </div>
      )}

      {/* ── clip：一条剪贴记录，也在岛内 */}
      {mode === "clip" && (
        <div style={{ padding: "18px 22px", display: "flex", gap: 14, alignItems: "center" }}>
          <div style={{ width: 40, height: 40, borderRadius: 11, background: "rgba(46,107,255,0.16)", display: "flex", alignItems: "center", justifyContent: "center", color: "#9CC0FF", fontSize: 17 }}>文</div>
          <div style={{ minWidth: 0 }}>
            <div style={{ fontSize: 13, color: "rgba(232,238,248,0.55)" }}>刚复制 · 文本</div>
            <div style={{ fontSize: 17, fontWeight: 600, color: "#F7FAFD", marginTop: 3, whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis", maxWidth: 380 }}>{clipText}</div>
          </div>
        </div>
      )}

      {/* ── progress */}
      {mode === "progress" && (
        <div style={{ padding: "18px 22px", display: "flex", gap: 14, alignItems: "center" }}>
          <Img src={staticFile("stills/app-chrome.png")} style={{ width: 40, height: 40, borderRadius: 11 }} />
          <div style={{ flex: 1 }}>
            <div style={{ fontSize: 13, color: "rgba(232,238,248,0.55)" }}>Chrome · 素材包.zip</div>
            <div style={{ marginTop: 8, height: 6, borderRadius: 3, background: "rgba(255,255,255,0.12)" }}>
              <div style={{ width: `${progress}%`, height: "100%", borderRadius: 3, background: "linear-gradient(90deg,#2E6BFF,#9CC0FF)" }} />
            </div>
          </div>
          <div style={{ fontFamily: T.num, fontSize: 17, color: "#F2F6FC" }}>{Math.round(progress)}%</div>
        </div>
      )}

      {/* ── meeting */}
      {mode === "meeting" && (
        <div style={{ padding: "18px 22px", display: "flex", gap: 12, alignItems: "center" }}>
          <div style={{ width: 11, height: 11, borderRadius: 6, background: "#FF5A46" }} />
          <div style={{ fontFamily: T.num, fontSize: 19, color: "#F2F6FC" }}>{String(Math.floor(meeting / 60)).padStart(2, "0")}:{String(Math.floor(meeting % 60)).padStart(2, "0")}</div>
          <div style={{ flex: 1, display: "flex", gap: 3, alignItems: "flex-end", height: 24 }}>
            {Array.from({ length: 22 }).map((_, i) => (
              <div key={i} style={{ flex: 1, height: 5 + Math.abs(Math.sin(i * 0.9 + meeting * 2)) * 17, background: "#4C9AFF", borderRadius: 2, opacity: 0.85 }} />
            ))}
          </div>
        </div>
      )}

      {unread > 0 && mode !== "brand" && (
        <div style={{ position: "absolute", right: -8, top: -8, minWidth: 25, height: 26, borderRadius: 13, background: "#FF453A", color: "#fff", fontFamily: T.num, fontSize: 15, fontWeight: 700, display: "flex", alignItems: "center", justifyContent: "center", padding: "0 7px", boxShadow: "0 6px 16px rgba(255,69,58,0.45)" }}>{unread}</div>
      )}
    </div>
  );
};
