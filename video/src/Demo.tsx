import React from 'react';
import { AbsoluteFill, Audio, Sequence, interpolate, staticFile, useCurrentFrame, useVideoConfig } from 'remotion';
import { TransitionSeries, linearTiming } from '@remotion/transitions';
import { C, FPS, SCENES, T, body, sceneFrames, wordTimes, Scene } from './theme';
import { Finish, clamp } from './kit';
import { skyWipe, whip, zoomThrough } from './transitions';
import { Beyond, Built, Card, Cold, Events, Fun, Hook, How, Montage, Outro, SceneProps, Turn } from './scenes';

export type DemoProps = { vo: number[] };

const COMPONENTS: Record<string, React.FC<SceneProps>> = { cold: Cold, hook: Hook, turn: Turn, how: How, montage: Montage, fun: Fun, card: Card, events: Events, beyond: Beyond, built: Built, outro: Outro };
// Transition into scene i+1, and the sound that sells it.
const INTO = [
  { p: zoomThrough(), sfx: 'impact' },
  { p: zoomThrough(), sfx: 'zoom' }, { p: skyWipe(), sfx: 'whoosh' }, { p: zoomThrough(), sfx: 'zoom' }, { p: whip(1), sfx: 'whoosh' },
  { p: whip(-1), sfx: 'whoosh' }, { p: skyWipe(), sfx: 'whoosh' }, { p: whip(1), sfx: 'whoosh' }, { p: zoomThrough(), sfx: 'zoom' }, { p: skyWipe(), sfx: 'whoosh' },
];
const NO_CAPTIONS = new Set(['turn', 'outro']); // their words are already on screen

export const Demo: React.FC<DemoProps> = ({ vo }) => {
  const items: React.ReactNode[] = [];
  SCENES.forEach((s, i) => {
    const dur = sceneFrames(s, vo[i]);
    const Comp = COMPONENTS[s.id];
    items.push(
      <TransitionSeries.Sequence key={s.id} durationInFrames={dur}>
        <Comp s={s} vo={vo[i]} dur={dur} />
        {s.vo && <Sequence from={Math.round(s.lead * FPS)} layout="none"><Audio src={staticFile(`audio/vo/${s.vo}.mp3`)} /></Sequence>}
        {i > 0 && <Audio src={staticFile(`audio/sfx/${INTO[i - 1].sfx}.mp3`)} volume={0.5} />}
        {s.text && !NO_CAPTIONS.has(s.id) && <Captions s={s} vo={vo[i]} />}
      </TransitionSeries.Sequence>,
    );
    if (i < SCENES.length - 1)
      items.push(<TransitionSeries.Transition key={`t${i}`} presentation={INTO[i].p as never} timing={linearTiming({ durationInFrames: T })} />);
  });
  return (
    <AbsoluteFill style={{ background: C.navy }}>
      <TransitionSeries>{items}</TransitionSeries>
      <Music vo={vo} />
      <Finish />
    </AbsoluteFill>
  );
};

// Music ducks under every voice-over line and swells in the gaps.
const Music: React.FC<{ vo: number[] }> = ({ vo }) => {
  const { durationInFrames } = useVideoConfig();
  const windows: [number, number][] = [];
  let start = 0;
  SCENES.forEach((s, i) => {
    if (s.vo) windows.push([start + s.lead * FPS, start + (s.lead + vo[i]) * FPS]);
    start += sceneFrames(s, vo[i]) - T;
  });
  const volume = (f: number) => {
    const duck = Math.max(0, ...windows.map(([a, b]) => interpolate(f, [a - 8, a, b, b + 14], [0, 1, 1, 0], clamp)));
    const fade = interpolate(f, [0, 12, durationInFrames - 50, durationInFrames], [0, 1, 1, 0], clamp);
    return interpolate(duck, [0, 1], [0.5, 0.13]) * fade;
  };
  return <Audio src={staticFile('audio/music.mp3')} volume={volume} />;
};

// Lower-third captions, a few words at a time, the current word lit. For judges watching on mute.
const Captions: React.FC<{ s: Scene; vo: number }> = ({ s, vo }) => {
  const f = useCurrentFrame();
  const t = f / FPS - s.lead;
  const words = wordTimes(s.text ?? '', vo).filter(w => w.w !== '—');
  const chunks: (typeof words)[] = [];
  words.forEach(w => {
    const last = chunks[chunks.length - 1];
    if (!last || last.length >= 7 || /[.,:?!…]$/.test(last[last.length - 1].w)) chunks.push([w]);
    else last.push(w);
  });
  // A lone trailing word reads badly on its own line: fold it into the chunk before.
  for (let i = chunks.length - 1; i > 0; i--) if (chunks[i].length === 1) { chunks[i - 1].push(...chunks[i]); chunks.splice(i, 1); }
  const chunk = chunks.find(c => t >= c[0].t - 0.05 && t <= c[c.length - 1].end + 0.2);
  if (!chunk) return null;
  return (
    <div style={{ position: 'absolute', bottom: 44, left: 0, right: 0, display: 'flex', justifyContent: 'center', pointerEvents: 'none' }}>
      <div style={{ fontFamily: body, fontWeight: 600, fontSize: 34, color: C.ink, padding: '10px 26px', borderRadius: 16,
        background: 'rgba(4,6,22,.55)', backdropFilter: 'blur(8px)' }}>
        {chunk.map((w, i) => (
          <span key={i} style={{ color: t >= w.t && t < w.end + 0.05 ? C.cyan : C.ink, marginRight: '0.3em' }}>{w.w.replace(/[—]/g, '')}</span>
        ))}
      </div>
    </div>
  );
};
