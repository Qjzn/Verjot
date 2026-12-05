import { Composition } from "remotion";
import { Promo } from "./Promo";
import { StyleProbe } from "./StyleProbe";
import { SceneProbe } from "./SceneProbe";
import { Act1 } from "./shots/Act1";
import { Route1 } from "./shots/Route1";
import { Route90 } from "./shots/Route90";
import { Film, TOTAL } from "./Film";
import { DarkDemo, TOTAL as DARK_TOTAL } from "./DarkDemo";
import { Island90 } from "./Island90";
import { Film90 } from "./Film90";
import { DemoFilm, DEMO_TOTAL } from "./DemoFilm";
import { VideoTest } from "./VideoTest";
import { TourFilm, TOUR_TOTAL } from "./TourFilm";
import { Fix1 } from "./Fix1";
import { Desktop1 } from "./Desktop1";
import { Verjot20, TOTAL_20 } from "./Verjot20";

export const RemotionRoot: React.FC = () => (
  <>
    <Composition id="Verjot20" component={Verjot20} durationInFrames={TOTAL_20} fps={30} width={1920} height={1080} />
    <Composition id="Promo" component={Promo} durationInFrames={900} fps={30} width={1920} height={1080} />
    <Composition id="StyleA" component={StyleProbe} durationInFrames={60} fps={30} width={1920} height={1080} defaultProps={{ variant: "a" }} />
    <Composition id="StyleB" component={StyleProbe} durationInFrames={60} fps={30} width={1920} height={1080} defaultProps={{ variant: "b" }} />
    <Composition id="StyleC" component={StyleProbe} durationInFrames={60} fps={30} width={1920} height={1080} defaultProps={{ variant: "c" }} />
    <Composition id="Desktop1" component={Desktop1} durationInFrames={120} fps={30} width={1920} height={1080} />
    <Composition id="Fix1" component={Fix1} durationInFrames={120} fps={30} width={1920} height={1080} />
    <Composition id="VideoTest" component={VideoTest} durationInFrames={300} fps={30} width={1920} height={1080} />
    <Composition id="TourFilm" component={TourFilm} durationInFrames={Math.round(TOUR_TOTAL*30)} fps={30} width={1920} height={1080} />
    <Composition id="DemoFilm" component={DemoFilm} durationInFrames={1524} fps={30} width={1920} height={1080} />
    <Composition id="Film90" component={Film90} durationInFrames={2340} fps={30} width={1920} height={1080} />
    <Composition id="Island90" component={Island90} durationInFrames={2700} fps={30} width={1920} height={1080} />
    <Composition id="DarkDemo" component={DarkDemo} durationInFrames={Math.round(DARK_TOTAL*30)} fps={30} width={1920} height={1080} />
    <Composition id="Film" component={Film} durationInFrames={Math.round(TOTAL*30)} fps={30} width={1920} height={1080} />
    <Composition id="Route90" component={Route90} durationInFrames={2340} fps={30} width={1920} height={1080} />
    <Composition id="Route1" component={Route1} durationInFrames={750} fps={30} width={1920} height={1080} />
    <Composition id="Act1" component={Act1} durationInFrames={300} fps={30} width={1920} height={1080} />
    <Composition id="Scene1" component={SceneProbe} durationInFrames={180} fps={30} width={1920} height={1080} />
    <Composition id="StyleD" component={StyleProbe} durationInFrames={60} fps={30} width={1920} height={1080} defaultProps={{ variant: "d" }} />
  </>
);
