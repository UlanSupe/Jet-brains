import React from 'react';
import { AbsoluteFill, Easing, interpolate } from 'remotion';
import type { TransitionPresentation, TransitionPresentationComponentProps } from '@remotion/transitions';

type P = Record<string, unknown>;

// A light leak that flares across the frame mid-transition (screen blend, so it only ever brightens).
const Leak: React.FC<{ p: number; hue?: 'warm' | 'cool' }> = ({ p, hue = 'warm' }) => {
  const k = Math.sin(Math.PI * p);
  const x = -20 + p * 140;
  const [a, b] = hue === 'warm' ? ['255,190,90', '255,90,170'] : ['94,225,255', '199,125,255'];
  return <AbsoluteFill style={{ pointerEvents: 'none', mixBlendMode: 'screen', opacity: k * 0.85,
    background: `radial-gradient(ellipse 45% 70% at ${x}% 40%, rgba(${a},.9), transparent 70%), radial-gradient(ellipse 35% 55% at ${x - 25}% 75%, rgba(${b},.7), transparent 70%)` }} />;
};
const ease = Easing.bezier(0.7, 0, 0.2, 1);

// Punch through the screen: the old scene rushes at the camera and blurs away, the new one settles in, with a light flash.
const ZoomComp: React.FC<TransitionPresentationComponentProps<P>> = ({ children, presentationDirection, presentationProgress }) => {
  const p = ease(presentationProgress);
  const out = presentationDirection === 'exiting';
  const style: React.CSSProperties = out
    ? { transform: `scale(${1 + p * 1.6})`, filter: `blur(${p * 22}px)`, opacity: 1 - interpolate(p, [0.5, 1], [0, 1], { extrapolateLeft: 'clamp' }) }
    : { transform: `scale(${0.7 + p * 0.3})`, filter: `blur(${(1 - p) * 16}px)`, opacity: interpolate(p, [0, 0.4], [0, 1], { extrapolateRight: 'clamp' }) };
  return (
    <AbsoluteFill style={style}>
      {children}
      {!out && <AbsoluteFill style={{ background: '#fff', opacity: Math.sin(Math.PI * p) * 0.28, pointerEvents: 'none' }} />}
      {!out && <Leak p={p} />}
    </AbsoluteFill>
  );
};

// Whip pan: both scenes slide with a horizontal smear.
const WhipComp: React.FC<TransitionPresentationComponentProps<{ dir: number }>> = ({ children, presentationDirection, presentationProgress, passedProps }) => {
  const p = ease(presentationProgress);
  const d = passedProps.dir;
  const x = presentationDirection === 'exiting' ? -p * 100 * d : (1 - p) * 100 * d;
  const smear = Math.sin(Math.PI * p) * 26;
  return (
    <AbsoluteFill>
      <AbsoluteFill style={{ transform: `translateX(${x}%) skewX(${-d * smear * 0.3}deg)`, filter: `blur(${smear}px)` }}>{children}</AbsoluteFill>
      {presentationDirection === 'entering' && <Leak p={p} hue="cool" />}
    </AbsoluteFill>
  );
};

// Sky wipe: the new scene rises from below behind a soft, cloud-shaped edge.
const SkyComp: React.FC<TransitionPresentationComponentProps<P>> = ({ children, presentationDirection, presentationProgress }) => {
  const p = ease(presentationProgress);
  if (presentationDirection === 'exiting')
    return <AbsoluteFill style={{ transform: `scale(${1 - p * 0.06}) translateY(${-p * 6}%)`, filter: `brightness(${1 - p * 0.5})` }}>{children}</AbsoluteFill>;
  const edge = 118 - p * 140; // % from top where the cloud edge sits
  const pts = Array.from({ length: 41 }, (_, i) => {
    const x = i * 2.5;
    const y = edge + Math.sin(i * 0.9) * 3.2 + Math.sin(i * 0.37 + 1) * 4.5;
    return `${x}% ${y}%`;
  });
  return (
    <AbsoluteFill>
      <AbsoluteFill style={{ clipPath: `polygon(0% 100%, ${pts.join(', ')}, 100% 100%)` }}>{children}</AbsoluteFill>
      <Leak p={p} />
    </AbsoluteFill>
  );
};

export const zoomThrough = (): TransitionPresentation<P> => ({ component: ZoomComp, props: {} });
export const whip = (dir = 1): TransitionPresentation<{ dir: number }> => ({ component: WhipComp, props: { dir } });
export const skyWipe = (): TransitionPresentation<P> => ({ component: SkyComp, props: {} });
