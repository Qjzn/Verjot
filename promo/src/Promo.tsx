import { AbsoluteFill, Audio, Sequence, staticFile } from "remotion";
import { Wordmark, Drop, Morph, Paper, Pulse, Progress, ThemeWipe, Wall, End } from "./shots";

/** Nine shots, 30 s at 120 BPM: every technique is the hero of exactly one shot. */
const SHOTS = [
  { comp: Wordmark, from: 0, dur: 60 },
  { comp: Drop, from: 60, dur: 90 },
  { comp: Morph, from: 150, dur: 120 },
  { comp: Paper, from: 270, dur: 90 },
  { comp: Pulse, from: 360, dur: 90 },
  { comp: Progress, from: 450, dur: 90 },
  { comp: ThemeWipe, from: 540, dur: 90 },
  { comp: Wall, from: 630, dur: 90 },
  { comp: End, from: 720, dur: 180 },
];

export const Promo: React.FC = () => (
  <AbsoluteFill style={{ background: "#0B0E14" }}>
    {SHOTS.map(({ comp: Comp, from, dur }) => (
      <Sequence key={from} from={from} durationInFrames={dur}>
        <Comp />
      </Sequence>
    ))}
    <Audio src={staticFile("audio/soundtrack.wav")} />
  </AbsoluteFill>
);
