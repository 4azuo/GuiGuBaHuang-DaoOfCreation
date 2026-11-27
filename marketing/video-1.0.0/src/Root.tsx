import { Composition } from "remotion";
import { DaoOfCreationVideo } from "./Video";
import { DURATION, FPS } from "./timeline";

export const Root: React.FC = () => (
  // the video of Dao of Creation 1.0 (Steam Workshop / Ko-fi / YouTube), on the whole song
  <Composition id="DaoOfCreationPromo" component={DaoOfCreationVideo} durationInFrames={DURATION} fps={FPS} width={1920} height={1080} />
);
