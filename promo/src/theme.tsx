import { AbsoluteFill, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig, Easing } from "remotion";

/** Design tokens, grown from the app's own palette: paper, ink, one accent, one warm counterpoint. */
export const T = {
  paper: "#F6F4EF",
  paperDeep: "#EDEAE2",
  ink: "#14181F",
  inkSoft: "#5A6270",
  accent: "#2E6BFF",
  warm: "#FF7A45",
  dark: "#0E1118",
  font: `"Microsoft YaHei UI", "Segoe UI Variable Display", "Segoe UI", sans-serif`,
  num: `"Segoe UI Variable Display", "Segoe UI", sans-serif`,
};

export const BEAT = 15; // 120 BPM at 30 fps

/** A still from the app, drawn at its native half size (the PNGs are 2×). */
export const Still: React.FC<{ name: string; width?: number; style?: React.CSSProperties }> = ({ name, width, style }) => (
  <Img src={staticFile(`stills/${name}.png`)} style={{ width, height: "auto", ...style }} />
);

/** Beat-pulse envelope: 1 on the beat, decaying to 0. */
export const usePulse = (decay = 0.55) => {
  const frame = useCurrentFrame();
  const phase = (frame % BEAT) / BEAT;
  return Math.exp(-phase * 6) * (1 - decay * phase);
};

export const useEnter = (delay = 0, damping = 14, stiffness = 120) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  return spring({ frame: frame - delay, fps, config: { damping, stiffness, mass: 0.7 } });
};

/** A light gloss that sweeps across once. */
export const Gloss: React.FC<{ start: number; dur?: number; angle?: number; opacity?: number }> = ({ start, dur = 30, angle = 108, opacity = 0.55 }) => {
  const frame = useCurrentFrame();
  const p = interpolate(frame, [start, start + dur], [-0.4, 1.4], { extrapolateLeft: "clamp", extrapolateRight: "clamp", easing: Easing.bezier(0.3, 0, 0.2, 1) });
  return (
    <AbsoluteFill style={{ pointerEvents: "none" }}>
      <div
        style={{
          position: "absolute",
          inset: 0,
          transform: `translateX(${p * 100}%) rotate(${angle}deg)`,
          width: "45%",
          background: `linear-gradient(90deg, rgba(255,255,255,0) 0%, rgba(255,255,255,${opacity}) 45%, rgba(255,255,255,0) 100%)`,
          filter: "blur(18px)",
          mixBlendMode: "screen",
        }}
      />
    </AbsoluteFill>
  );
};

/** Paper grain: fixed seed, so every render is identical. */
export const Grain: React.FC<{ opacity?: number }> = ({ opacity = 0.05 }) => (
  <AbsoluteFill
    style={{
      pointerEvents: "none",
      opacity,
      backgroundImage:
        "url(\"data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='120' height='120'><filter id='n'><feTurbulence type='fractalNoise' baseFrequency='0.9' numOctaves='2'/></filter><rect width='120' height='120' filter='url(%23n)' opacity='0.6'/></svg>\")",
      backgroundSize: "180px 180px",
    }}
  />
);

export const Dots: React.FC<{ color?: string; gap?: number; size?: number }> = ({ color = "rgba(20,24,31,0.07)", gap = 46, size = 2 }) => (
  <AbsoluteFill
    style={{
      backgroundImage: `radial-gradient(${color} ${size}px, transparent ${size}px)`,
      backgroundSize: `${gap}px ${gap}px`,
      backgroundPosition: "12px 12px",
    }}
  />
);

/** Left-aligned text run, measured by the browser — cheap and exact. */
export const Ft: React.FC<{ text: string; size: number; weight?: number; color?: string; style?: React.CSSProperties }> = ({ text, size, weight = 800, color = "#14181F", style }) => (
  <div style={{ fontFamily: T.font, fontSize: size, fontWeight: weight, color, ...style }}>{text}</div>
);
