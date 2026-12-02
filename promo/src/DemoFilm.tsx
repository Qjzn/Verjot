import { AbsoluteFill, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import { T } from "./theme";
import spec from "../motion.json";

/**
 * 岛记 · 产品演示
 *
 * 时间、缓动、素材、文案全部来自 promo/motion.json —— 它就是 MOTION.md 的可执行部分。
 * 改时长只改那个文件，画面与音轨（tools/promo/motion_audio.py）会一起跟着变。
 */
const S = (n: string) => staticFile(`stills/${n}.png`);

type Shot = (typeof spec.shots)[number];
const SHOTS = spec.shots as Shot[];

const START: number[] = [];
const TOTAL_BODY = SHOTS.reduce((a, s, i) => { START[i] = a; return a + s.hold; }, 0);
export const DEMO_TOTAL = TOTAL_BODY + spec.brandHold;

export const DemoFilm: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const s = frame / fps;

  let idx = SHOTS.findIndex((sh, i) => s >= START[i] && s < START[i] + sh.hold);
  const inBrand = idx === -1;
  if (inBrand) idx = SHOTS.length - 1;
  const shot = SHOTS[idx];
  const local = s - START[idx];

  const enter = spring({
    frame: frame - Math.floor(START[idx] * fps),
    fps,
    config: { damping: spec.easing.enterDamping, stiffness: spec.easing.enterStiffness, mass: spec.easing.enterMass },
  });
  const fade = spec.easing.exitFade;
  const leave = interpolate(local, [shot.hold - fade, shot.hold], [1, 0], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const opacity = Math.min(1, enter * 1.2) * leave;
  const scale = 0.985 + 0.015 * enter;

  const brand = interpolate(s, [TOTAL_BODY, TOTAL_BODY + 1.4], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
  const t = Math.min(1, s / DEMO_TOTAL);

  return (
    <AbsoluteFill style={{ background: "#080A0E", overflow: "hidden" }}>
      <AbsoluteFill style={{ background: "linear-gradient(168deg, #171B22 0%, #0D1015 48%, #070809 100%)" }} />
      <AbsoluteFill style={{ background: `radial-gradient(1100px 760px at ${72 + 4 * Math.sin(t * 6)}% ${6 + 3 * Math.cos(t * 5)}%, rgba(88,128,255,0.17) 0%, rgba(88,128,255,0) 62%)` }} />
      <AbsoluteFill style={{ background: "radial-gradient(900px 700px at 6% 104%, rgba(255,150,90,0.12) 0%, rgba(255,150,90,0) 58%)" }} />

      {!inBrand && (
        <AbsoluteFill style={{ opacity, transform: `scale(${scale})` }}>
          <div style={{ position: "absolute", left: 0, right: 0, top: 128, display: "flex", justifyContent: "center", filter: "drop-shadow(0 28px 64px rgba(0,0,0,0.6))" }}>
            <Img src={S(shot.asset)} style={{ width: shot.w, height: "auto", display: "block" }} />
          </div>
          <div style={{ position: "absolute", left: 120, bottom: 132, maxWidth: 940 }}>
            <div style={{ fontFamily: T.font, fontSize: 15, letterSpacing: 6, color: "rgba(150,175,215,0.7)" }}>
              {String(idx + 1).padStart(2, "0")} / {String(SHOTS.length).padStart(2, "0")}
            </div>
            <div style={{ fontFamily: T.font, fontSize: 46, fontWeight: 800, color: "#F6F9FD", marginTop: 10 }}>{shot.title}</div>
            <div style={{ fontFamily: T.font, fontSize: 24, color: "rgba(226,234,246,0.62)", marginTop: 10 }}>{shot.sub}</div>
          </div>
        </AbsoluteFill>
      )}

      {brand > 0 && (
        <AbsoluteFill style={{ alignItems: "center", justifyContent: "center", opacity: brand }}>
          <div style={{ fontFamily: T.font, textAlign: "center" }}>
            <div style={{ fontSize: 116, fontWeight: 800, color: "#FAFBFD", letterSpacing: -1 }}>岛记</div>
            <div style={{ marginTop: 16, fontSize: 32, color: "rgba(238,243,250,0.86)", letterSpacing: 6 }}>轻量 · 高效 · 顺滑</div>
            <div style={{ marginTop: 12, fontSize: 21, color: "rgba(226,234,246,0.58)", letterSpacing: 2 }}>所有数据只在本机 · 三组快捷键</div>
          </div>
        </AbsoluteFill>
      )}

      <AbsoluteFill style={{ background: "radial-gradient(130% 110% at 50% 44%, rgba(0,0,0,0) 56%, rgba(0,0,0,0.55) 100%)" }} />
    </AbsoluteFill>
  );
};
