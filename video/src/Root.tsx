import { Composition, staticFile } from 'remotion';
import { getAudioDurationInSeconds } from '@remotion/media-utils';
import { Demo, DemoProps } from './Demo';
import { FPS, SCENES, T, sceneFrames } from './theme';

export const RemotionRoot = () => (
  <Composition
    id="Demo"
    component={Demo}
    width={1920}
    height={1080}
    fps={FPS}
    durationInFrames={FPS * 120}
    defaultProps={{ vo: SCENES.map(() => 0) } as DemoProps}
    // Scene lengths follow the voice-over files, so re-recording a line re-times the whole edit.
    calculateMetadata={async () => {
      const vo = await Promise.all(SCENES.map(s => (s.vo ? getAudioDurationInSeconds(staticFile(`audio/vo/${s.vo}.mp3`)) : 0)));
      const total = SCENES.reduce((sum, s, i) => sum + sceneFrames(s, vo[i]), 0) - T * (SCENES.length - 1);
      return { durationInFrames: total, props: { vo } };
    }}
  />
);
