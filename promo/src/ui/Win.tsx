import { AbsoluteFill, Img, staticFile } from "remotion";
import { T } from "../theme";


/** 没有现成图标的应用：用代码画（Word 蓝底白 W、资源管理器文件夹） */
export const AppIcon: React.FC<{ kind: "word" | "explorer"; size: number }> = ({ kind, size }) => {
  if (kind === "explorer") {
    return (
      <div style={{ width: size, height: size, borderRadius: size * 0.18, background: "#F2C14E", display: "flex", alignItems: "center", justifyContent: "center" }}>
        <div style={{ width: size * 0.62, height: size * 0.46, borderRadius: size * 0.06, background: "#E9A93B", position: "relative" }}>
          <div style={{ position: "absolute", left: 0, top: -size * 0.10, width: size * 0.30, height: size * 0.14, borderRadius: size * 0.05, background: "#E9A93B" }} />
        </div>
      </div>
    );
  }
  return (
    <div style={{ width: size, height: size, borderRadius: size * 0.18, background: "#2B579A", display: "flex", alignItems: "center", justifyContent: "center", color: "#fff", fontSize: size * 0.56, fontWeight: 800, fontFamily: T.font }}>W</div>
  );
};

/** Windows 11 的窗口外框：40px 标题栏 + 三个系统按钮 + 系统圆角与阴影 */
export const WinFrame: React.FC<{
  x: number; y: number; w: number; h: number;
  title: string; icon?: string; children?: React.ReactNode; dark?: boolean; focus?: boolean;
}> = ({ x, y, w, h, title, icon, children, dark, focus = true }) => (
  <div
    style={{
      position: "absolute", left: x, top: y, width: w, height: h,
      borderRadius: 8, overflow: "hidden",
      background: dark ? "#202124" : "#FFFFFF",
      boxShadow: focus ? "0 26px 64px rgba(12,20,36,0.26), 0 2px 6px rgba(12,20,36,0.10)" : "0 14px 34px rgba(12,20,36,0.14)",
      border: dark ? "1px solid rgba(255,255,255,0.08)" : "1px solid rgba(210,218,232,0.9)",
      fontFamily: T.font,
    }}
  >
    <div style={{ height: 40, display: "flex", alignItems: "center", background: dark ? "#2A2C31" : "#F3F3F3", borderBottom: dark ? "1px solid rgba(255,255,255,0.06)" : "1px solid #E5E7EB" }}>
      {icon && (icon === "app-word" ? <div style={{ marginLeft: 12 }}><AppIcon kind="word" size={16} /></div> : icon === "app-explorer" ? <div style={{ marginLeft: 12 }}><AppIcon kind="explorer" size={16} /></div> : <Img src={staticFile(`stills/${icon}.png`)} style={{ width: 16, height: 16, marginLeft: 12, borderRadius: 3 }} />)}
      <div style={{ marginLeft: 10, fontSize: 13, color: dark ? "#D6DBE6" : "#3A4354" }}>{title}</div>
      <div style={{ marginLeft: "auto", display: "flex", alignItems: "center", height: "100%" }}>
        {["–", "▢", "✕"].map((g, i) => (
          <div key={g} style={{ width: 46, height: 40, display: "flex", alignItems: "center", justifyContent: "center", fontSize: i === 2 ? 13 : 15, color: dark ? "#C8CEDA" : "#4A5464", background: i === 2 ? "transparent" : "transparent" }}>{g}</div>
        ))}
      </div>
    </div>
    <div style={{ position: "relative", height: h - 40, overflow: "hidden" }}>{children}</div>
  </div>
);

/** Word：功能区 + 页面（有页边距、行距、标尺感） */
export const WordDoc: React.FC<{ x: number; y: number; w: number; h: number; text: React.ReactNode; dark?: boolean }> = ({ x, y, w, h, text, dark }) => (
  <WinFrame x={x} y={y} w={w} h={h} title="评审纪要.docx — Word" icon="app-word" dark={dark}>
    {/* 功能区 */}
    <div style={{ height: 74, background: dark ? "#26282D" : "#FBFBFB", borderBottom: dark ? "1px solid rgba(255,255,255,0.06)" : "1px solid #E9EBEF", padding: "0 14px" }}>
      <div style={{ display: "flex", gap: 18, fontSize: 12.5, color: dark ? "#AEB6C4" : "#5A6478", paddingTop: 7 }}>
        {["文件", "开始", "插入", "布局", "引用", "审阅"].map((t, i) => (
          <div key={t} style={{ color: i === 1 ? "#2E6BFF" : undefined, borderBottom: i === 1 ? "2px solid #2E6BFF" : "2px solid transparent", paddingBottom: 5 }}>{t}</div>
        ))}
      </div>
      <div style={{ display: "flex", gap: 8, marginTop: 9 }}>
        {["B", "I", "U", "S"].map((g) => (
          <div key={g} style={{ width: 26, height: 24, borderRadius: 4, background: dark ? "#33363C" : "#F1F3F7", color: dark ? "#D6DBE6" : "#4A5464", fontSize: 12, display: "flex", alignItems: "center", justifyContent: "center", fontWeight: g === "B" ? 800 : 500 }}>{g}</div>
        ))}
        <div style={{ width: 1, height: 24, background: dark ? "#3A3E45" : "#E2E6EE", margin: "0 4px" }} />
        {["≡", "1.", "⤶"].map((g) => (
          <div key={g} style={{ width: 26, height: 24, borderRadius: 4, background: dark ? "#33363C" : "#F1F3F7", color: dark ? "#D6DBE6" : "#4A5464", fontSize: 12, display: "flex", alignItems: "center", justifyContent: "center" }}>{g}</div>
        ))}
      </div>
    </div>
    {/* 页面 */}
    <div style={{ position: "absolute", inset: "74px 0 0 0", background: dark ? "#17181C" : "#EEEFF3", display: "flex", justifyContent: "center", paddingTop: 18 }}>
      <div style={{ width: w - 190, minHeight: h - 130, background: dark ? "#1E2025" : "#FFFFFF", boxShadow: "0 10px 26px rgba(20,30,50,0.12)", padding: "34px 46px", color: dark ? "#DCE3EE" : "#1F2733", fontSize: 17, lineHeight: 1.95 }}>
        {text}
      </div>
    </div>
  </WinFrame>
);

/** 资源管理器：地址栏 + 导航窗格 + 文件网格（彩色图标） */
export const Explorer: React.FC<{ x: number; y: number; w: number; h: number; crumb: string; files: Array<{ name: string; kind: "docx" | "xlsx" | "zip" | "png" | "folder"; meta: string; on?: boolean }>; dark?: boolean }> = ({ x, y, w, h, crumb, files, dark }) => {
  const color: Record<string, string> = { docx: "#2B579A", xlsx: "#217346", zip: "#C0952F", png: "#7A5AF8", folder: "#E9B949" };
  return (
    <WinFrame x={x} y={y} w={w} h={h} title="报告 — 资源管理器" icon="app-explorer" dark={dark}>
      <div style={{ height: 46, display: "flex", alignItems: "center", gap: 8, padding: "0 12px", background: dark ? "#202124" : "#FAFAFA", borderBottom: dark ? "1px solid rgba(255,255,255,0.06)" : "1px solid #E9EBEF" }}>
        <div style={{ fontSize: 14, color: dark ? "#9AA3B2" : "#6A7385" }}>‹</div>
        <div style={{ flex: 1, height: 28, borderRadius: 4, background: dark ? "#2A2D33" : "#FFFFFF", border: dark ? "1px solid rgba(255,255,255,0.08)" : "1px solid #DFE3EA", display: "flex", alignItems: "center", padding: "0 10px", fontSize: 13, color: dark ? "#C7CEDb" : "#4A5464" }}>{crumb}</div>
        <div style={{ width: 110, height: 28, borderRadius: 4, background: dark ? "#2A2D33" : "#FFFFFF", border: dark ? "1px solid rgba(255,255,255,0.08)" : "1px solid #DFE3EA", display: "flex", alignItems: "center", padding: "0 10px", fontSize: 12, color: dark ? "#8E97A6" : "#8A93A5" }}>搜索</div>
      </div>
      <div style={{ display: "flex", height: h - 86 }}>
        <div style={{ width: 210, borderRight: dark ? "1px solid rgba(255,255,255,0.06)" : "1px solid #E9EBEF", padding: "10px 8px", fontSize: 12.5, color: dark ? "#AEB6C4" : "#5A6478" }}>
          {["快速访问", "桌面", "下载", "文档", "图片", "此电脑"].map((t, i) => (
            <div key={t} style={{ padding: "7px 10px", borderRadius: 4, background: i === 3 ? (dark ? "#2F3238" : "#EAF1FE") : "transparent", color: i === 3 ? (dark ? "#DCE3EE" : "#1B4C9E") : undefined }}>{t}</div>
          ))}
        </div>
        <div style={{ flex: 1, padding: 16, display: "grid", gridTemplateColumns: "repeat(auto-fill, minmax(130px, 1fr))", gap: 10, alignContent: "start" }}>
          {files.map((f) => (
            <div key={f.name} style={{ padding: 10, borderRadius: 6, background: f.on ? (dark ? "rgba(46,107,255,0.22)" : "rgba(46,107,255,0.10)") : "transparent", border: f.on ? "1px solid rgba(46,107,255,0.55)" : "1px solid transparent" }}>
              <div style={{ width: 34, height: 42, borderRadius: 4, background: color[f.kind], opacity: 0.92, marginBottom: 8, display: "flex", alignItems: "flex-end", justifyContent: "center", color: "#fff", fontSize: 9, paddingBottom: 3, fontWeight: 700 }}>{f.kind.toUpperCase()}</div>
              <div style={{ fontSize: 12.5, color: dark ? "#DCE3EE" : "#2A3442", whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis" }}>{f.name}</div>
              <div style={{ fontSize: 11, color: dark ? "#8E97A6" : "#8A93A5", marginTop: 3 }}>{f.meta}</div>
            </div>
          ))}
        </div>
      </div>
    </WinFrame>
  );
};

/** 微信：会话列表 + 气泡 + 输入框 */
export const WeChatWin: React.FC<{ x: number; y: number; w: number; h: number; highlight?: number; dark?: boolean }> = ({ x, y, w, h, highlight = -1, dark }) => {
  const people = [
    { n: "张伟", t: "产品评审改到 15:30，会议室 3F-东", at: "现在", c: "#C9D8F5" },
    { n: "李工", t: "@你 接口文档我看完了…", at: "刚刚", c: "#F3D5C0" },
    { n: "王敏", t: "评审材料我上传到群文件了", at: "1 分钟", c: "#D5E8D4" },
  ];
  return (
    <WinFrame x={x} y={y} w={w} h={h} title="微信" icon="app-wechat" dark={dark}>
      <div style={{ display: "flex", height: h - 40 }}>
        <div style={{ width: 250, borderRight: dark ? "1px solid rgba(255,255,255,0.06)" : "1px solid #E9EBEF", padding: 8 }}>
          {people.map((p, i) => (
            <div key={p.n} style={{ display: "flex", gap: 9, alignItems: "center", padding: "9px 8px", borderRadius: 6, background: highlight === i ? (dark ? "#2F3238" : "#E9EEF7") : "transparent" }}>
              <div style={{ width: 30, height: 30, borderRadius: 6, background: p.c }} />
              <div style={{ minWidth: 0 }}>
                <div style={{ fontSize: 12.5, color: dark ? "#DCE3EE" : "#2A3442" }}>{p.n}</div>
                <div style={{ fontSize: 11, color: dark ? "#8E97A6" : "#8A93A5", whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis", maxWidth: 150 }}>{p.t}</div>
              </div>
            </div>
          ))}
        </div>
        <div style={{ flex: 1, display: "flex", flexDirection: "column", background: dark ? "#1B1D22" : "#F7F8FA" }}>
          <div style={{ flex: 1, padding: 18 }}>
            {[["张伟", "产品评审改到 15:30，会议室 3F-东", false], ["我", "收到，材料我先看一遍", true], ["张伟", "好的，我 15:20 到", false]].map((b, i) => (
              <div key={i} style={{ display: "flex", justifyContent: b[2] ? "flex-end" : "flex-start", marginBottom: 14 }}>
                <div style={{ maxWidth: "70%", padding: "10px 13px", borderRadius: 8, fontSize: 13.5, lineHeight: 1.6, background: b[2] ? "#95EC69" : (dark ? "#2A2D33" : "#FFFFFF"), color: b[2] ? "#1A2210" : (dark ? "#DCE3EE" : "#2A3442"), boxShadow: "0 1px 2px rgba(20,30,50,0.08)" }}>{b[1] as string}</div>
              </div>
            ))}
          </div>
          <div style={{ height: 86, borderTop: dark ? "1px solid rgba(255,255,255,0.06)" : "1px solid #E9EBEF", padding: 10 }}>
            <div style={{ height: 30, borderRadius: 4, background: dark ? "#26282D" : "#FFFFFF", border: dark ? "1px solid rgba(255,255,255,0.08)" : "1px solid #E4E8EF" }} />
            <div style={{ display: "flex", gap: 10, marginTop: 8, fontSize: 12, color: dark ? "#8E97A6" : "#8A93A5" }}>{"😊   ✂   📎"}</div>
          </div>
        </div>
      </div>
    </WinFrame>
  );
};
