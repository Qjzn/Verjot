import { AbsoluteFill, Easing, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { T } from "../theme";

/**
 * 幕 1 · 0–15s：桌面上的岛，会呼吸，也不打扰。
 *
 * 风格契约：无编号、无标题堆叠、三层景深、产品在桌面上（透视+倒影+长影+辉光）、
 * 文字进 3D 且被产品遮挡、一次连续运镜、颗粒+暗角收尾。
 */
const Voice: React.FC<{ text: string; from: number; size?: number; occlude?: boolean }> = ({ text, from, size = 250, occlude }) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  return (
    <div style={{ display: "flex", fontFamily: T.font, fontWeight: 800, fontSize: size, letterSpacing: -12, lineHeight: 0.92, color: "#F6F7F9", textShadow: "0 30px 70px rgba(0,0,0,0.55)" }}>
      {[...text].map((c, i) => {
        const s = spring({ frame: frame - from - i * 4, fps, config: { damping: 13, stiffness: 120, mass: 0.7 } });
        if (s <= 0) return null;
        return (
          <span
            key={i}
            style={{
              display: "inline-block",
              opacity: Math.min(1, s * 1.5),
              transform: `translateY(${(1 - s) * 54}px) translateZ(${occlude && i === text.length - 1 ? 90 : 0}px) rotateY(${(1 - s) * -16}deg)`,
            }}
          >
            {c}
          </span>
        );
      })}
    </div>
  );
};


/** A notification card drawn in code: the real app logo stays sharp at any size. */
const Notice: React.FC<{ logo: string; app: string; title: string; body: string; accent: string; progress?: number }> = ({ logo, app, title, body, accent, progress }) => (
  <div style={{ width: 560, padding: "20px 24px 18px", borderRadius: 26, background: "rgba(26,29,36,0.92)", border: "1px solid rgba(255,255,255,0.07)", boxShadow: "0 30px 60px rgba(0,0,0,0.55)", fontFamily: T.font }}>
    <div style={{ display: "flex", gap: 16, alignItems: "center" }}>
      <Img src={staticFile(`stills/${logo}.png`)} style={{ width: 52, height: 52, borderRadius: 13 }} />
      <div style={{ minWidth: 0 }}>
        <div style={{ fontSize: 15, color: "rgba(226,232,242,0.55)", letterSpacing: 1 }}>{app}</div>
        <div style={{ fontSize: 23, fontWeight: 700, color: "#F2F4F8", marginTop: 3, whiteSpace: "nowrap" }}>{title}</div>
        <div style={{ fontSize: 17, color: "rgba(226,232,242,0.62)", marginTop: 5, whiteSpace: "nowrap" }}>{body}</div>
      </div>
    </div>
    {progress !== undefined && (
      <div style={{ marginTop: 14, height: 3, borderRadius: 3, background: "rgba(255,255,255,0.10)" }}>
        <div style={{ width: `${progress * 100}%`, height: "100%", borderRadius: 3, background: accent }} />
      </div>
    )}
  </div>
);

export const Act1: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();

  // ── one continuous camera move for the whole act: slow dolly in, a few degrees of orbit,
  //    then a lateral drift as the copy changes — never a cut.
  const dolly = interpolate(frame, [0, 450], [1.0, 1.09], { easing: Easing.bezier(0.4, 0, 0.2, 1) });
  const orbit = interpolate(frame, [0, 450], [-11, -6]);
  const tilt = interpolate(frame, [0, 450], [6.5, 3.5]);
  const panX = interpolate(frame, [210, 330], [0, -58], { easing: Easing.bezier(0.4, 0, 0.2, 1) });

  // ── the island drops in and lands
  const drop = spring({ frame: frame - 10, fps, config: { damping: 12, stiffness: 95, mass: 1.05 }, durationInFrames: 40 });
  const settle = spring({ frame: frame - 44, fps, config: { damping: 18, stiffness: 60, mass: 1 } }); // tiny residual wobble

  // ── a notice arrives, then a second one
  const notice1 = spring({ frame: frame - 70, fps, config: { damping: 15, stiffness: 90, mass: 0.9 } });
  const notice2 = spring({ frame: frame - 96, fps, config: { damping: 15, stiffness: 90, mass: 0.9 } });

  // ── the cursor sweeps past: the island steps aside (yield) and comes back
  const sweep = interpolate(frame, [240, 300], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp", easing: Easing.bezier(0.3, 0, 0.7, 1) });
  const yieldDown = interpolate(frame, [252, 268], [1, 0.3], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const yieldUp = interpolate(frame, [286, 314], [0.3, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const islandOpacity = frame < 252 ? 1 : frame < 268 ? yieldDown : frame < 286 ? 0.3 : yieldUp;
  const yieldBlur = frame >= 252 && frame <= 300 ? interpolate(frame, [252, 268, 286, 310], [0, 1.6, 1.6, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }) : 0;

  // ── the Caps Lock pill lights up
  const caps = spring({ frame: frame - 340, fps, config: { damping: 14, stiffness: 140, mass: 0.6 } });
  const capsOut = interpolate(frame, [410, 440], [1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });

  // cursor position: enters low right, passes over the island, leaves low left
  const cx = interpolate(frame, [236, 320], [1480, 520], { extrapolateLeft: "clamp", extrapolateRight: "clamp", easing: Easing.bezier(0.35, 0, 0.65, 1) });
  const cy = interpolate(frame, [236, 320], [700, 470], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const cursorAlpha = interpolate(frame, [232, 248, 306, 330], [0, 1, 1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });

  const fadeIn = interpolate(frame, [0, 22], [0, 1], { extrapolateRight: "clamp" });

  return (
    <AbsoluteFill style={{ background: "#0E1015", overflow: "hidden" }}>
      {/* ── layer 1 · the room */}
      <AbsoluteFill
        style={{
          background:
            "radial-gradient(1180px 760px at 76% 2%, rgba(255,198,140,0.30) 0%, rgba(255,198,140,0) 56%)," +
            "radial-gradient(900px 640px at 8% 92%, rgba(84,130,255,0.20) 0%, rgba(84,130,255,0) 60%)," +
            "linear-gradient(170deg, #171A22 0%, #0C0E13 60%, #07080B 100%)",
        }}
      />
      <div style={{ position: "absolute", top: -220, right: -140, width: 780, height: 1600, transform: `rotate(${17 + orbit * 0.4}deg)`, background: "linear-gradient(90deg, rgba(255,228,192,0) 0%, rgba(255,228,192,0.14) 44%, rgba(255,228,192,0) 100%)", filter: "blur(48px)", opacity: fadeIn }} />

      {/* the desk: a dark plane the island rests on */}
      <div style={{ position: "absolute", left: 0, right: 0, bottom: 0, height: 420, background: "linear-gradient(180deg, rgba(255,198,140,0) 0%, rgba(255,198,140,0.035) 40%, rgba(0,0,0,0.5) 100%)" }} />

      {/* ── layer 2 · the island on the desk */}
      <div
        style={{
          position: "absolute",
          right: 118 - panX * 0.6,
          top: 336 - (1 - drop) * 210 + Math.sin(frame / 26) * 1.2 * settle,
          opacity: islandOpacity * fadeIn,
          filter: `blur(${yieldBlur}px)`,
          transformStyle: "preserve-3d",
          transform: `perspective(1700px) rotateY(${orbit}deg) rotateX(${tilt}deg) scale(${dolly})`,
        }}
      >
        <div style={{ position: "absolute", inset: "-22% -12%", background: "radial-gradient(closest-side, rgba(120,168,255,0.30), rgba(120,168,255,0))", filter: "blur(38px)" }} />
        <div style={{ position: "absolute", left: "6%", right: "6%", top: "88%", height: 46, background: "radial-gradient(closest-side, rgba(0,0,0,0.62), rgba(0,0,0,0))", filter: "blur(14px)" }} />
        <div style={{ position: "relative", width: 820 }}>
          <Img src={staticFile("stills/pill.png")} style={{ width: 820, height: "auto", display: "block", filter: "drop-shadow(0 46px 54px rgba(0,0,0,0.62))" }} />
          <div
            style={{
              position: "absolute",
              left: "48.89%",
              top: "23.53%",
              width: "18.01%",
              height: "32.13%",
              display: "flex",
              alignItems: "center",
              justifyContent: "center",
              fontFamily: T.num,
              fontSize: 23,
              fontWeight: 600,
              color: "#E9EDF4",
              letterSpacing: 0.5,
            }}
          >
            23:58
          </div>
        </div>
        <Img
          src={staticFile("stills/pill.png")}
          style={{
            width: 820,
            height: "auto",
            display: "block",
            marginTop: 10,
            transform: "scaleY(-1)",
            opacity: 0.34,
            filter: "blur(9px) saturate(0.6)",
            maskImage: "linear-gradient(180deg, rgba(0,0,0,0.9) 0%, rgba(0,0,0,0) 62%)",
            WebkitMaskImage: "linear-gradient(180deg, rgba(0,0,0,0.9) 0%, rgba(0,0,0,0) 62%)",
          }}
        />

        {/* the notices slide out from under the island */}
        <div style={{ position: "absolute", left: 24, top: 248, opacity: notice1, transform: `translate(${(1 - notice1) * 46}px, ${(1 - notice1) * 18}px) rotate(${(1 - notice1) * -4}deg)`, filter: "drop-shadow(0 26px 44px rgba(0,0,0,0.55))" }}>
          <Notice logo="app-wecom" app="企业微信" title="产品评审改到 15:30" body="张伟：会议室 3F-东，材料已上传" accent="#4C9AFF" progress={0.62} />
        </div>
        <div style={{ position: "absolute", left: 96, top: 470, opacity: notice2 * 0.9, transform: `translate(${(1 - notice2) * 40}px, ${(1 - notice2) * 16}px) rotate(${(1 - notice2) * -3}deg)`, filter: "drop-shadow(0 22px 40px rgba(0,0,0,0.5))" }}>
          <Notice logo="app-wechat" app="微信" title="项目群 · 3 条新消息" body="李工 @你 看一下接口文档" accent="#3ECF6B" />
        </div>

        {/* the Caps Lock pill blooms beside it */}
        {caps > 0.01 && (
          <div style={{ position: "absolute", left: 96, top: 596, opacity: caps * capsOut, transform: `translateX(${(1 - caps) * -34}px) scale(${0.9 + 0.1 * caps})`, filter: "drop-shadow(0 20px 36px rgba(0,0,0,0.5))" }}>
            <Img src={staticFile("stills/caps.png")} style={{ width: 470, height: "auto" }} />
          </div>
        )}
      </div>

      {/* ── layer 3 · the copy, in the same 3-D space, crossed by the island */}
      <div style={{ position: "absolute", left: 150 + panX, top: "47%", transform: "translateY(-50%)", transformStyle: "preserve-3d", perspective: 1500 }}>
        {frame < 300 ? <Voice text="会呼吸" from={26} size={226} /> : null}
        {frame >= 264 && frame < 420 ? <div style={{ position: "absolute", top: 0, left: 0 }}><Voice text="不打扰" from={266} size={226} /></div> : null}

      </div>

      {/* ── the cursor that makes the island step aside */}
      {cursorAlpha > 0.01 && (
        <div style={{ position: "absolute", left: cx, top: cy, opacity: cursorAlpha, filter: "drop-shadow(0 8px 14px rgba(0,0,0,0.5))" }}>
          <svg width="42" height="54" viewBox="0 0 34 44">
            <path d="M2 2 L2 32 L10 24 L16 38 L23 35 L17 21 L28 20 Z" fill="#FFFFFF" stroke="#0E1015" strokeWidth="2" strokeLinejoin="round" />
          </svg>
        </div>
      )}

      <div style={{ position: "absolute", left: 152, bottom: 116, fontFamily: T.font, fontSize: 25, letterSpacing: 6, color: "rgba(230,235,244,0.55)", opacity: interpolate(frame, [300, 340], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" }) }}>
        它知道你在赶路，也知道你按了 Caps Lock
      </div>

      {/* ── layer 4 · foreground bokeh + the finish */}
      <div style={{ position: "absolute", left: -120, bottom: 30, width: 520, height: 300, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(255,186,124,0.26), rgba(255,186,124,0))", filter: "blur(56px)" }} />
      <div style={{ position: "absolute", right: 260, top: -110, width: 320, height: 320, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(120,168,255,0.20), rgba(120,168,255,0))", filter: "blur(30px)" }} />
      <AbsoluteFill style={{ background: "radial-gradient(118% 98% at 50% 46%, rgba(0,0,0,0) 40%, rgba(0,0,0,0.6) 100%)" }} />
      <AbsoluteFill
        style={{
          opacity: 0.07,
          backgroundImage:
            "url(\"data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='120' height='120'><filter id='n'><feTurbulence type='fractalNoise' baseFrequency='0.9' numOctaves='2'/></filter><rect width='120' height='120' filter='url(%23n)' opacity='0.6'/></svg>\")",
          backgroundSize: "180px 180px",
        }}
      />
    </AbsoluteFill>
  );
};
