import React from 'react';
import {
  AbsoluteFill, Img, OffthreadVideo, Sequence, interpolate, interpolateColors, random, spring, staticFile, useCurrentFrame, useVideoConfig,
} from 'remotion';
import { C, body, display } from './theme';

const clamp = { extrapolateLeft: 'clamp', extrapolateRight: 'clamp' } as const;
export const art = (name: string) => staticFile(`art/${name}.png`);

// ---------------------------------------------------------------- backgrounds

// The game's sky: gradient by altitude (0 = Mistfield blue, 1 = night above Cloud Nine), parallax clouds falling
// past the camera (= we're rising), stars that fade in with altitude.
export const Sky: React.FC<{ tone?: number; rush?: number; clouds?: number }> = ({ tone = 0.3, rush = 1, clouds = 12 }) => {
  const f = useCurrentFrame();
  const top = interpolateColors(tone, [0, 0.5, 1], ['#16245e', '#120f45', '#04061a']);
  const bot = interpolateColors(tone, [0, 0.5, 1], ['#5d86d6', '#5a3c9e', '#2a1960']);
  return (
    <AbsoluteFill style={{ background: `linear-gradient(180deg, ${top} 0%, ${bot} 100%)`, overflow: 'hidden' }}>
      {Array.from({ length: 70 }, (_, i) => {
        const x = random(`sx${i}`) * 100, y = random(`sy${i}`) * 100, s = 1 + random(`ss${i}`) * 2.5;
        const tw = 0.5 + 0.5 * Math.sin(f / 9 + i);
        return <div key={`s${i}`} style={{ position: 'absolute', left: `${x}%`, top: `${y}%`, width: s, height: s, borderRadius: s,
          background: '#fff', opacity: Math.max(0, tone - 0.25) * tw }} />;
      })}
      {Array.from({ length: clouds }, (_, i) => {
        const k = 0.25 + 0.75 * random(`k${i}`);
        const x = random(`x${i}`) * 120 - 20;
        const y = ((random(`y${i}`) * 140 + f * rush * k * 0.32) % 140) - 30;
        const w = 420 + k * 760;
        return <Img key={i} src={art(`puff_${i % 3}`)} style={{ position: 'absolute', left: `${x}%`, top: `${y}%`, width: w,
          opacity: 0.1 + 0.28 * k, filter: `blur(${(1 - k) * 6}px)`, transform: `translateX(-50%) scaleX(${i % 2 ? -1 : 1})` }} />;
      })}
    </AbsoluteFill>
  );
};

// Film finish: vignette + moving grain. Sits on top of everything.
export const Finish: React.FC = () => {
  const f = useCurrentFrame();
  return (
    <AbsoluteFill style={{ pointerEvents: 'none' }}>
      <AbsoluteFill style={{ background: 'radial-gradient(ellipse at center, transparent 55%, rgba(2,3,14,.55) 100%)' }} />
      <svg width="100%" height="100%" style={{ position: 'absolute', opacity: 0.07, mixBlendMode: 'overlay' }}>
        <filter id="grain"><feTurbulence type="fractalNoise" baseFrequency="0.85" numOctaves="2" seed={f % 12} /></filter>
        <rect width="100%" height="100%" filter="url(#grain)" />
      </svg>
    </AbsoluteFill>
  );
};

// ---------------------------------------------------------------- characters & props

export const Flyer: React.FC<{ size?: number; style?: React.CSSProperties; hue?: number }> = ({ size = 180, style, hue = 0 }) => {
  const f = useCurrentFrame();
  const fr = [0, 1, 2, 1][Math.floor(f / 4) % 4];
  return (
    <div style={{ position: 'absolute', width: size, height: size, ...style }}>
      <Img src={art('soft')} style={{ position: 'absolute', inset: -size * 0.4, width: size * 1.8, opacity: 0.55, filter: 'hue-rotate(160deg)' }} />
      <Img src={art(`flyer_${fr}`)} style={{ position: 'absolute', width: '100%', filter: `drop-shadow(0 0 ${size / 6}px ${C.cyan}) hue-rotate(${hue}deg)` }} />
    </div>
  );
};

// ---------------------------------------------------------------- type

// Word-by-word kinetic reveal: each word rises out of a blur.
export const Words: React.FC<{
  text: string; at?: number; stagger?: number; size?: number; color?: string; accent?: Record<string, string>;
  font?: 'display' | 'body'; weight?: number; style?: React.CSSProperties; spacing?: number;
}> = ({ text, at = 0, stagger = 3, size = 72, color = C.ink, accent = {}, font = 'display', weight = 800, style, spacing = 0 }) => {
  const f = useCurrentFrame();
  const { fps } = useVideoConfig();
  return (
    <div style={{ fontFamily: font === 'display' ? display : body, fontSize: size, fontWeight: weight, color, lineHeight: 1.08,
      letterSpacing: spacing, textAlign: 'center', ...style }}>
      {text.split(' ').map((w, i) => {
        const p = spring({ frame: f - at - i * stagger, fps, config: { damping: 200 }, durationInFrames: 16 });
        const key = w.replace(/[^\w]/g, '');
        return <span key={i} style={{ display: 'inline-block', marginRight: '0.28em', opacity: p, color: accent[key] ?? color,
          transform: `translateY(${(1 - p) * 0.5}em)`, filter: `blur(${(1 - p) * 10}px)`,
          textShadow: accent[key] ? `0 0 40px ${accent[key]}88` : '0 6px 30px rgba(0,0,0,.35)' }}>{w}</span>;
      })}
    </div>
  );
};

// RGB split that snaps back: the 'hit' on impacts.
const chroma = (f: number) => Math.max(0, 16 * (1 - f / 10));

// Slow handheld-camera float for framed screens, so nothing on screen is ever perfectly still.
const useDrift = (seed: number) => {
  const f = useCurrentFrame();
  return `perspective(2400px) rotateY(${Math.sin(f / 70 + seed) * 2.2}deg) rotateX(${Math.cos(f / 85 + seed) * 1.4}deg)`;
};

// A word that hits the screen: overshoot scale, a short shake and a shockwave ring.
export const Slam: React.FC<{ text: string; at: number; size?: number; color?: string; glow?: string; style?: React.CSSProperties }> =
  ({ text, at, size = 220, color = C.ink, glow = C.cyan, style }) => {
    const f = useCurrentFrame() - at;
    const { fps } = useVideoConfig();
    if (f < 0) return null;
    const p = spring({ frame: f, fps, config: { damping: 11, stiffness: 170, mass: 0.8 } });
    const shake = f > 2 && f < 12 ? Math.sin(f * 2.6) * 8 * (1 - (f - 2) / 10) : 0;
    const ring = interpolate(f, [2, 22], [0, 1], clamp);
    return (
      <div style={{ position: 'absolute', display: 'flex', alignItems: 'center', justifyContent: 'center', ...style }}>
        <div style={{ position: 'absolute', width: 300, height: 300, borderRadius: '50%', border: `4px solid ${glow}`,
          transform: `scale(${0.4 + ring * 3})`, opacity: (1 - ring) * 0.6 }} />
        <div style={{ fontFamily: display, fontWeight: 800, fontSize: size, color, letterSpacing: -4, whiteSpace: 'nowrap',
          transform: `translateX(${shake}px) scale(${interpolate(p, [0, 1], [2.4, 1])})`, opacity: interpolate(f, [0, 3], [0, 1], clamp),
          textShadow: `${chroma(f)}px 0 rgba(255,40,110,.75), ${-chroma(f)}px 0 rgba(40,220,255,.75), 0 0 60px ${glow}aa, 0 12px 40px rgba(0,0,0,.45)` }}>{text}</div>
      </div>
    );
  };

// ---------------------------------------------------------------- surfaces

export const glass: React.CSSProperties = {
  background: 'linear-gradient(160deg, rgba(255,255,255,.12), rgba(255,255,255,.04))',
  border: '1px solid rgba(255,255,255,.18)', borderRadius: 32, backdropFilter: 'blur(22px)',
  boxShadow: '0 30px 90px rgba(0,0,0,.4), inset 0 1px 0 rgba(255,255,255,.18)',
};

export const Chip: React.FC<{ text: string; color?: string; icon?: string; size?: number; style?: React.CSSProperties }> =
  ({ text, color = C.cyan, icon, size = 28, style }) => (
    <div style={{ ...glass, borderRadius: 999, display: 'inline-flex', alignItems: 'center', gap: size * 0.4,
      padding: `${size * 0.45}px ${size * 0.9}px`, fontFamily: display, fontWeight: 800, fontSize: size, letterSpacing: size * 0.12,
      color, textTransform: 'uppercase', borderColor: `${color}66`, boxShadow: `0 0 40px ${color}33`, ...style }}>
      {icon && <Img src={art(icon)} style={{ width: size * 1.3 }} />}{text}
    </div>
  );

// Pops in with a spring at `at`.
export const Pop: React.FC<{ at: number; children: React.ReactNode; style?: React.CSSProperties; from?: number }> =
  ({ at, children, style, from = 0.6 }) => {
    const f = useCurrentFrame();
    const { fps } = useVideoConfig();
    const p = spring({ frame: f - at, fps, config: { damping: 12, stiffness: 160 } });
    return <div style={{ position: 'absolute', opacity: interpolate(f - at, [0, 4], [0, 1], clamp),
      transform: `scale(${interpolate(p, [0, 1], [from, 1])})`, ...style }}>{children}</div>;
  };

// A phone. `src` is a still; `at` instead plays that phone's recorded screen from that second of the booth footage
// (footage/phone-<team>.mp4 is captured frame for frame against gameplay.mp4, so the two stay in sync).
export const Phone: React.FC<{ src?: string; at?: number; team?: 'tail' | 'storm'; rate?: number; width?: number; style?: React.CSSProperties; children?: React.ReactNode }> =
  ({ src, at, team = 'storm', rate = 1, width = 380, style, children }) => (
    <div style={{ position: 'absolute', width, height: width * 2.165, borderRadius: width * 0.15, background: '#04050d',
      padding: width * 0.032, boxShadow: `0 50px 140px rgba(0,0,0,.6), 0 0 0 2px rgba(255,255,255,.14), 0 0 90px ${C.cyan}2a`, ...style }}>
      <div style={{ position: 'relative', width: '100%', height: '100%', borderRadius: width * 0.12, overflow: 'hidden' }}>
        {at !== undefined
          ? <OffthreadVideo src={staticFile(`footage/phone-${team}.mp4`)} trimBefore={Math.round(at * 30)} playbackRate={rate} muted
              style={{ width: '100%', height: '100%', objectFit: 'cover', objectPosition: 'top' }} />
          : <Img src={staticFile(src ?? '')} style={{ width: '100%', height: '100%', objectFit: 'cover', objectPosition: 'top' }} />}
        {children}
      </div>
      <div style={{ position: 'absolute', top: width * 0.06, left: '50%', width: width * 0.28, height: width * 0.075,
        transform: 'translateX(-50%)', borderRadius: 99, background: '#000' }} />
    </div>
  );

// The booth screen: a framed 16:9 panel.
export const Screen: React.FC<{ width?: number; style?: React.CSSProperties; children: React.ReactNode }> =
  ({ width = 1280, style, children }) => {
    const drift = useDrift(1);
    return (
      <div style={{ position: 'absolute', width, height: (width * 9) / 16, borderRadius: 26, overflow: 'hidden',
        boxShadow: `0 60px 160px rgba(0,0,0,.6), 0 0 0 2px rgba(255,255,255,.14), 0 0 120px ${C.violet}33`, ...style,
        transform: `${style?.transform ?? ''} ${drift}` }}>
        {children}
      </div>
    );
  };

export const Browser: React.FC<{ width: number; height: number; url: string; style?: React.CSSProperties; children: React.ReactNode }> =
  ({ width, height, url, style, children }) => (
    <div style={{ position: 'absolute', width, height, borderRadius: 22, overflow: 'hidden', background: '#0b1030',
      boxShadow: '0 60px 160px rgba(0,0,0,.6), 0 0 0 2px rgba(255,255,255,.14)', ...style, transform: `${style?.transform ?? ''} ${useDrift(2)}` }}>
      <div style={{ height: 52, display: 'flex', alignItems: 'center', gap: 10, padding: '0 20px', background: '#11173d' }}>
        {['#ff6b6b', '#ffd15a', '#5be08a'].map(c => <div key={c} style={{ width: 14, height: 14, borderRadius: 7, background: c }} />)}
        <div style={{ marginLeft: 20, flex: 1, height: 30, borderRadius: 15, background: 'rgba(255,255,255,.07)', color: C.dim,
          fontFamily: body, fontSize: 17, display: 'flex', alignItems: 'center', paddingLeft: 18 }}>{url}</div>
      </div>
      <div style={{ position: 'relative', height: height - 52, overflow: 'hidden' }}>{children}</div>
    </div>
  );

// Gameplay footage (recorded with `UPDRAFT.exe -record`): `at` = second in gameplay.mp4, optional zoom on a point.
export const Clip: React.FC<{ at: number; zoom?: number; focus?: [number, number]; rate?: number; drift?: number; src?: string }> =
  ({ at, zoom = 1, focus = [0.5, 0.5], rate = 1, drift = 0.04, src = 'gameplay' }) => {
    const f = useCurrentFrame();
    const { fps, durationInFrames } = useVideoConfig();
    const z = zoom * (1 + drift * (f / Math.max(1, durationInFrames)));
    return (
      <AbsoluteFill style={{ overflow: 'hidden', background: '#000' }}>
        <OffthreadVideo src={staticFile(`footage/${src}.mp4`)} trimBefore={Math.round(at * fps)} playbackRate={rate} muted
          style={{ width: '100%', height: '100%', transform: `scale(${z})`, transformOrigin: `${focus[0] * 100}% ${focus[1] * 100}%` }} />
      </AbsoluteFill>
    );
  };

// ElevenLabs-generated clip (public/footage/el-*.mp4, LTX-2 Fast) laid over a cut: shown from frame `from` for `len`
// frames, fading out (and in, unless it opens the scene) over `fade`. `blend` 'screen' lets the scene show through.
export const Stinger: React.FC<{ name: string; from: number; len: number; fade?: number; skip?: number; rate?: number;
  blend?: React.CSSProperties['mixBlendMode']; opacity?: number }> =
  ({ name, from, len, fade = 8, skip = 0, rate = 1, blend, opacity = 1 }) => {
    const f = useCurrentFrame();
    if (f < from || f >= from + len) return null;
    const fd = Math.min(fade, len / 2 - 0.5), t = f - from;
    const o = opacity * (from > 0 ? interpolate(t, [0, fd, len - fd, len], [0, 1, 1, 0], clamp)
      : interpolate(t, [len - fade, len], [1, 0], clamp)); // opens the scene: no fade-in, fade out over `fade`
    return (
      <Sequence from={from} durationInFrames={len} layout="none">
        <AbsoluteFill style={{ opacity: o, mixBlendMode: blend }}>
          <OffthreadVideo src={staticFile(`footage/el-${name}.mp4`)} trimBefore={Math.round(skip * 30)} playbackRate={rate} muted
            style={{ width: '100%', height: '100%', objectFit: 'cover' }} />
        </AbsoluteFill>
      </Sequence>
    );
  };

// A crop of a big still (e.g. the dashboard capture): shows region [x, y, w, h] of the source scaled to `width`.
export const Crop: React.FC<{ src: string; region: [number, number, number, number]; width: number; style?: React.CSSProperties }> =
  ({ src, region: [x, y, w, h], width, style }) => {
    const s = width / w;
    return (
      <div style={{ position: 'absolute', width, height: h * s, overflow: 'hidden', ...style }}>
        <Img src={staticFile(src)} style={{ position: 'absolute', left: -x * s, top: -y * s, transform: `scale(${s})`, transformOrigin: '0 0' }} />
      </div>
    );
  };

// Animated corner-bracket highlight over a region (in the parent's pixel space).
export const Focus: React.FC<{ x: number; y: number; w: number; h: number; at: number; color?: string; label?: string }> =
  ({ x, y, w, h, at, color = C.gold, label }) => {
    const f = useCurrentFrame() - at;
    if (f < 0) return null;
    const p = interpolate(f, [0, 10], [0, 1], clamp);
    const pad = 16 * (1 - p) + 6;
    const arm = 34;
    const corner = (l: boolean, t: boolean): React.CSSProperties => ({
      position: 'absolute', width: arm, height: arm, [l ? 'left' : 'right']: -pad, [t ? 'top' : 'bottom']: -pad,
      borderColor: color, borderStyle: 'solid', borderWidth: 0,
      [`border${t ? 'Top' : 'Bottom'}Width`]: 5, [`border${l ? 'Left' : 'Right'}Width`]: 5,
      [`border${t ? 'Top' : 'Bottom'}${l ? 'Left' : 'Right'}Radius`]: 14,
    });
    return (
      <div style={{ position: 'absolute', left: x, top: y, width: w, height: h, opacity: p,
        boxShadow: `0 0 0 9999px rgba(3,5,20,${0.45 * p})`, borderRadius: 16 }}>
        <div style={corner(true, true)} /><div style={corner(false, true)} /><div style={corner(true, false)} /><div style={corner(false, false)} />
        {label && <div style={{ position: 'absolute', top: -pad - 58, left: -pad, fontFamily: display, fontWeight: 800, fontSize: 26,
          letterSpacing: 3, color, textShadow: '0 4px 20px rgba(0,0,0,.6)' }}>{label}</div>}
      </div>
    );
  };

// A stream of glowing particles from A to B along an arc (phone -> sky).
export const Stream: React.FC<{ from: [number, number]; to: [number, number]; at: number; until: number; color: string; count?: number }> =
  ({ from, to, at, until, color, count = 22 }) => {
    const f = useCurrentFrame();
    if (f < at || f > until + 30) return null;
    const travel = 26;
    return (
      <AbsoluteFill style={{ pointerEvents: 'none' }}>
        {Array.from({ length: count }, (_, i) => {
          const born = at + i * ((until - at) / count);
          const p = (f - born) / travel;
          if (p < 0 || p > 1) return null;
          const e = 1 - (1 - p) * (1 - p);
          const cx = (from[0] + to[0]) / 2, cy = Math.min(from[1], to[1]) - 260;
          const x = (1 - e) * (1 - e) * from[0] + 2 * (1 - e) * e * cx + e * e * to[0];
          const y = (1 - e) * (1 - e) * from[1] + 2 * (1 - e) * e * cy + e * e * to[1];
          const s = 10 + random(`st${i}`) * 14;
          return <div key={i} style={{ position: 'absolute', left: x, top: y, width: s, height: s, borderRadius: s,
            background: color, boxShadow: `0 0 ${s * 2}px ${color}`, opacity: 1 - p * 0.6, transform: 'translate(-50%,-50%)' }} />;
        })}
      </AbsoluteFill>
    );
  };

// Big montage label: a bar wipes in, then the title. Bottom-left lower third.
export const Label: React.FC<{ title: string; sub?: string; color?: string; at?: number; style?: React.CSSProperties }> =
  ({ title, sub, color = C.cyan, at = 0, style }) => {
    const f = useCurrentFrame() - at;
    const { fps } = useVideoConfig();
    const p = spring({ frame: f, fps, config: { damping: 18, stiffness: 140 } });
    return (
      <div style={{ position: 'absolute', left: 110, bottom: 150, ...style }}>
        <div style={{ width: 14, height: interpolate(p, [0, 1], [0, 150]), background: color, borderRadius: 7, position: 'absolute', left: -38,
          boxShadow: `0 0 30px ${color}` }} />
        <div style={{ clipPath: `inset(0 ${(1 - p) * 100}% 0 0)` }}>
          <div style={{ fontFamily: display, fontWeight: 800, fontSize: 104, color: C.ink, letterSpacing: -2, lineHeight: 1,
            textShadow: `0 0 50px ${color}88, 0 10px 40px rgba(0,0,0,.6)` }}>{title}</div>
          {sub && <div style={{ fontFamily: body, fontWeight: 600, fontSize: 34, color, marginTop: 14, letterSpacing: 1 }}>{sub}</div>}
        </div>
      </div>
    );
  };

// A quick white flash for hard cuts.
export const Flash: React.FC<{ at: number; strength?: number }> = ({ at, strength = 0.55 }) => {
  const f = useCurrentFrame() - at;
  if (f < 0 || f > 8) return null;
  return <AbsoluteFill style={{ background: '#fff', opacity: strength * (1 - f / 8), pointerEvents: 'none' }} />;
};

export { clamp };
