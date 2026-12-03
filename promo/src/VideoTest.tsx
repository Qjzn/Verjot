import { AbsoluteFill, OffthreadVideo, staticFile } from "remotion";
export const VideoTest: React.FC = () => (
  <AbsoluteFill style={{ background: "#000" }}>
    <OffthreadVideo src={staticFile("tour.mp4")} style={{ width: 1920, height: 1080 }} />
  </AbsoluteFill>
);
