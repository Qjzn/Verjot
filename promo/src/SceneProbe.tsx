import { AbsoluteFill, Img, interpolate, staticFile, useCurrentFrame } from "remotion";
import { Grain, T } from "./theme";

/**
 * Anti-slide test frame. The rules this frame obeys:
 *  · no chapter numbers, no kickers, no "title + subtitle" stack
 *  · text lives in 3-D space and is partly occluded by the product
 *  · the product sits on a surface: reflection, long soft shadow, perspective
 *  · three depth layers: blurred room light, product, out-of-focus foreground
 *  · a camera that moves (slow dolly + orbit), never a static slide
 */
export const SceneProbe: React.FC = () => {
  const f = useCurrentFrame();

  // camera: dolly in and orbit a few degrees over the shot
  const dolly = interpolate(f, [0, 180], [1.0, 1.07]);
  const orbit = interpolate(f, [0, 180], [-13, -9]);
  const tilt = interpolate(f, [0, 180], [7, 4.5]);
  const drift = interpolate(f, [0, 180], [0, -26]);

  // typography enters character by character, each with its own depth
  const chars = ["通", "知"];
  return (
    <AbsoluteFill style={{ background: "#111319", overflow: "hidden" }}>
      {/* layer 1 · the room: warm light from the upper right, cold bounce on the left */}
      <AbsoluteFill
        style={{
          background:
            "radial-gradient(1200px 780px at 78% 6%, rgba(255,196,138,0.30) 0%, rgba(255,196,138,0) 58%)," +
            "radial-gradient(900px 620px at 12% 88%, rgba(86,132,255,0.22) 0%, rgba(86,132,255,0) 62%)," +
            "linear-gradient(168deg, #191C24 0%, #0D0F14 62%, #08090C 100%)",
        }}
      />
      {/* a soft window streak, heavily out of focus */}
      <div
        style={{
          position: "absolute",
          top: -180,
          right: -120,
          width: 760,
          height: 1500,
          transform: `rotate(${18 + orbit * 0.3}deg)`,
          background: "linear-gradient(90deg, rgba(255,226,190,0) 0%, rgba(255,226,190,0.16) 42%, rgba(255,226,190,0) 100%)",
          filter: "blur(46px)",
        }}
      />

      {/* layer 2 · the product, on a reflecting surface */}
      <div
        style={{
          position: "absolute",
          right: 150 + drift,
          top: "50%",
          transformStyle: "preserve-3d",
          transform: `perspective(1650px) rotateY(${orbit}deg) rotateX(${tilt}deg) scale(${dolly * 1.0}) translateY(-50%)`,
        }}
      >
        {/* bloom under the panel */}
        <div
          style={{
            position: "absolute",
            inset: "-14% -10%",
            background: "radial-gradient(closest-side, rgba(120,168,255,0.34), rgba(120,168,255,0))",
            filter: "blur(34px)",
          }}
        />
        <Img
          src={staticFile("stills/notify.png")}
          style={{ width: 880, height: "auto", display: "block", filter: "drop-shadow(0 44px 60px rgba(0,0,0,0.55))" }}
        />
        {/* the reflection: the same frame, flipped, faded by a mask */}
        <Img
          src={staticFile("stills/notify.png")}
          style={{
            width: 880,
            height: "auto",
            display: "block",
            marginTop: 6,
            transform: "scaleY(-1)",
            opacity: 0.3,
            filter: "blur(9px) saturate(0.65)",
            maskImage: "linear-gradient(180deg, rgba(0,0,0,0.95) 0%, rgba(0,0,0,0) 58%)",
            WebkitMaskImage: "linear-gradient(180deg, rgba(0,0,0,0.95) 0%, rgba(0,0,0,0) 58%)",
          }}
        />
      </div>

      {/* the desk plane: a barely-there sheen where the panel meets the surface */}
      <div
        style={{
          position: "absolute",
          left: 0,
          right: 0,
          bottom: 0,
          height: 330,
          background: "linear-gradient(180deg, rgba(120,168,255,0) 0%, rgba(120,168,255,0.05) 46%, rgba(0,0,0,0.42) 100%)",
        }}
      />

      {/* layer 3 · type in the same 3-D space, the product crossing in front of it */}
      <div style={{ position: "absolute", left: 132, top: "48%", transform: "translateY(-50%)", transformStyle: "preserve-3d", perspective: 1400 }}>
        <div style={{ display: "flex", fontFamily: T.font, fontWeight: 800, fontSize: 246, lineHeight: 0.94, color: "#F7F8FA", letterSpacing: -10 }}>
          {chars.map((c, i) => {
            const s = interpolate(f, [8 + i * 7, 40 + i * 7], [0, 1], { extrapolateLeft: "clamp", extrapolateRight: "clamp" });
            const ease = 1 - Math.pow(1 - s, 3);
            return (
              <span
                key={c}
                style={{
                  display: "inline-block",
                  opacity: ease,
                  transform: `translateY(${(1 - ease) * 46}px) translateZ(${i === 1 ? 70 : 0}px) rotateY(${(1 - ease) * -18}deg)`,
                  textShadow: "0 24px 60px rgba(0,0,0,0.55)",
                }}
              >
                {c}
              </span>
            );
          })}
        </div>
        <div
          style={{
            marginTop: 26,
            fontFamily: T.font,
            fontSize: 27,
            letterSpacing: 8,
            color: "rgba(226,232,242,0.62)",
            opacity: interpolate(f, [40, 72], [0, 1], { extrapolateRight: "clamp" }),
            transform: `translateX(${interpolate(f, [40, 72], [-18, 0], { extrapolateRight: "clamp" })}px)`,
          }}
        >
          一眼就够 · 未读 4
        </div>
      </div>

      {/* layer 4 · foreground bokeh: two soft highlights out of focus */}
      <div style={{ position: "absolute", left: -90, bottom: -140, width: 460, height: 460, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(255,208,160,0.28), rgba(255,208,160,0))", filter: "blur(30px)" }} />
      <div style={{ position: "absolute", right: 320, top: -120, width: 300, height: 300, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(120,168,255,0.22), rgba(120,168,255,0))", filter: "blur(26px)" }} />

      <div style={{ position: "absolute", left: -140, bottom: 40, width: 520, height: 260, borderRadius: "50%", background: "radial-gradient(closest-side, rgba(255,182,120,0.30), rgba(255,182,120,0))", filter: "blur(52px)" }} />

      {/* vignette + grain: the last 5 % that separates a render from a slide */}
      <AbsoluteFill style={{ background: "radial-gradient(120% 100% at 50% 46%, rgba(0,0,0,0) 42%, rgba(0,0,0,0.55) 100%)" }} />
      <Grain opacity={0.07} />
    </AbsoluteFill>
  );
};
