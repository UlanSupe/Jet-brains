import React from 'react';
import { AbsoluteFill, Audio, Img, Sequence, interpolate, random, spring, staticFile, useCurrentFrame, useVideoConfig } from 'remotion';
import { C, FPS, Scene, beat, body, display } from './theme';
import { Browser, Chip, Clip, Crop, Flash, Flyer, Focus, Label, Phone, Pop, Screen, Sky, Stinger, Slam, Stream, Words, art, clamp, glass } from './kit';

// Seconds into footage/gameplay.mp4 (and the phone clips recorded against it). Re-check after a re-record.
// A Clip or Phone plays from the start of its enclosing Sequence: give every cut its own Sequence, or it runs ahead.
const AT = { howOpen: 11.3, howStorm: 35.7, howNames: 54, perfect: 25.4, themes: 61.8, final: 81.4, wave: 56.5, solo: 3.5, end: 94, cold: [15.3, 78.3, 60.2, 54.3] };

export type SceneProps = { s: Scene; vo: number; dur: number };

export const Sfx: React.FC<{ name: string; at: number; volume?: number; game?: boolean }> = ({ name, at, volume = 0.6, game }) => (
  <Sequence from={Math.max(0, at)} layout="none">
    <Audio src={staticFile(game ? `audio/game/${name}.wav` : `audio/sfx/${name}.mp3`)} volume={volume} />
  </Sequence>
);

const useSpring = (at: number, config = { damping: 20, stiffness: 100 }) => {
  const f = useCurrentFrame();
  const { fps } = useVideoConfig();
  return spring({ frame: f - at, fps, config });
};

// Row of 15 phones in the queue. `lit` = frame they turn into wind (team icons), undefined = grey and bored.
const Queue: React.FC<{ top: number; appear: number; lit?: number; dimAt?: number }> = ({ top, appear, lit, dimAt }) => {
  const f = useCurrentFrame();
  return (
    <>
      {Array.from({ length: 15 }, (_, i) => {
        const x = 960 + (i - 7) * 104;
        const on = lit !== undefined && f >= lit + i * 3;
        const team = i % 2 ? 'storm' : 'tail';
        const bob = Math.sin(f / 10 + i) * 5;
        const dim = dimAt !== undefined ? interpolate(f, [dimAt, dimAt + 20], [1, 0.45], clamp) : 1;
        return (
          <Pop key={i} at={appear + i * 2} style={{ left: x - 36, top: top + bob }}>
            <Img src={art(on ? `icon_${team}` : 'icon_phone')} style={{ width: 72,
              filter: on ? `drop-shadow(0 0 18px ${team === 'tail' ? C.cyan : C.violet})` : `grayscale(1) brightness(${0.75 * dim})` }} />
          </Pop>
        );
      })}
    </>
  );
};

// ---------------------------------------------------------------- 0 · cold open

// Five punch-in cuts of the best moments, then smash to the hook. No words: the footage is the hook.
export const Cold: React.FC<SceneProps> = ({ dur }) => {
  const f = useCurrentFrame();
  const shots = [
    { at: AT.cold[0], zoom: 1.5, focus: [0.5, 0.35] as [number, number] },
    { at: AT.cold[1], zoom: 1.5, focus: [0.5, 0.35] as [number, number] },
    { at: AT.cold[2], zoom: 1.5, focus: [0.5, 0.35] as [number, number] },
    { at: AT.cold[3], zoom: 1.5, focus: [0.5, 0.35] as [number, number] },
    { at: AT.final + 3, zoom: 1.35, focus: [0.5, 0.4] as [number, number] },
  ];
  const len = Math.floor(dur / shots.length);
  return (
    <AbsoluteFill style={{ background: '#000' }}>
      {shots.map((sh, i) => (
        <Sequence key={i} from={i * len} durationInFrames={i === shots.length - 1 ? dur - i * len : len}>
          <AbsoluteFill style={{ transform: `scale(${1 + 0.08 * Math.max(0, 1 - (f - i * len) / 6)})` }}>
            <Clip at={sh.at} zoom={sh.zoom} focus={sh.focus} drift={0.12} />
          </AbsoluteFill>
          <Flash at={0} strength={0.5} />
          <Sfx name={i % 2 ? 'whoosh' : 'slam'} at={0} volume={0.55} />
        </Sequence>
      ))}
      <AbsoluteFill style={{ background: 'radial-gradient(ellipse at center, transparent 40%, rgba(0,0,0,.65) 100%)' }} />
    </AbsoluteFill>
  );
};

// ---------------------------------------------------------------- 1 · hook

export const Hook: React.FC<SceneProps> = ({ s, vo }) => {
  const f = useCurrentFrame();
  const one = beat(s, vo, 'one');
  const fifteen = beat(s, vo, 'fifteen');
  const staring = beat(s, vo, 'staring');
  return (
    <AbsoluteFill>
      <Sky tone={0.62} rush={interpolate(f, [0, 45], [6, 0.8], clamp)} />
      <Stinger name="clouds" from={0} len={26} fade={14} skip={0.3} rate={1.6} />
      <Slam text="1 PLAYS." at={one} size={180} style={{ left: 0, right: 0, top: 140 }} />
      {f >= one && <Flyer size={150} style={{ left: 885, top: 380 + Math.sin(f / 8) * 12, opacity: interpolate(f - one, [0, 10], [0, 1], clamp) }} />}
      <Slam text="15 WAIT." at={fifteen} size={180} color={C.dim} glow={C.violet} style={{ left: 0, right: 0, top: 560 }} />
      <Queue top={810} appear={fifteen + 6} dimAt={staring} />
      <Sfx name="slam" at={one} volume={0.8} />
      <Sfx name="slam" at={fifteen} volume={0.8} />
    </AbsoluteFill>
  );
};

// ---------------------------------------------------------------- 2 · the turn + logo

export const Turn: React.FC<SceneProps> = ({ s, vo }) => {
  const f = useCurrentFrame();
  const what = beat(s, vo, 'what');
  const logoAt = Math.round((s.lead + vo) * FPS) + 2;
  const out = interpolate(f, [logoAt - 10, logoAt], [1, 0], clamp);
  const p = useSpring(logoAt, { damping: 13, stiffness: 120 });
  const sweep = interpolate(f, [logoAt + 6, logoAt + 30], [-40, 140], clamp);
  return (
    <AbsoluteFill>
      <Sky tone={interpolate(f, [logoAt - 5, logoAt + 10], [0.55, 0.3], clamp)} rush={f > logoAt ? 2.5 : 0.8} />
      <AbsoluteFill style={{ opacity: out, filter: `blur(${(1 - out) * 14}px)` }}>
        <Words text="So we asked:" at={Math.round(s.lead * FPS)} size={60} color={C.dim} font="body" weight={600} style={{ position: 'absolute', top: 210, width: '100%' }} />
        <Words text="what if the line WAS the game?" at={what} size={104} accent={{ WAS: C.gold }} style={{ position: 'absolute', top: 320, width: '100%' }} />
        <Queue top={720} appear={-60} lit={what + 6} />
      </AbsoluteFill>
      {f >= logoAt && (
        <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center' }}>
          {Array.from({ length: 26 }, (_, i) => {
            const a = random(`a${i}`) * Math.PI * 2, d = interpolate(f - logoAt, [0, 40], [0, 300 + random(`d${i}`) * 500], clamp);
            return <Img key={i} src={art('sparkle')} style={{ position: 'absolute', width: 40 + random(`w${i}`) * 50,
              transform: `translate(${Math.cos(a) * d}px, ${Math.sin(a) * d - 40}px)`, opacity: interpolate(f - logoAt, [0, 10, 45], [0, 1, 0], clamp) }} />;
          })}
          <div style={{ position: 'relative', width: 1100, height: 361, marginTop: -60, transform: `scale(${interpolate(p, [0, 1], [1.6, 1])})`,
            filter: `blur(${(1 - Math.min(1, p)) * 12}px)` }}>
            <Img src={art('logo')} style={{ width: '100%' }} />
            <div style={{ position: 'absolute', inset: 0, WebkitMaskImage: `url(${art('logo')})`, WebkitMaskSize: '100% 100%',
              background: `linear-gradient(105deg, transparent ${sweep - 12}%, rgba(255,255,255,.95) ${sweep}%, transparent ${sweep + 12}%)` }} />
          </div>
          <Words text="THE QUEUE IS THE WEATHER" at={logoAt + 16} stagger={4} size={40} spacing={14} color={C.ink} font="body" weight={700}
            style={{ position: 'absolute', top: 700, width: '100%' }} />
        </AbsoluteFill>
      )}
      <Flash at={logoAt} strength={0.6} />
      <Sfx name="riser" at={logoAt - 60} volume={0.55} />
      <Sfx name="impact" at={logoAt} volume={0.9} />
    </AbsoluteFill>
  );
};

// ---------------------------------------------------------------- 3 · how it works

export const How: React.FC<SceneProps> = ({ s, vo }) => {
  const f = useCurrentFrame();
  const split = beat(s, vo, 'everyone');
  const hold = beat(s, vo, 'hold');
  const tail = beat(s, vo, 'tailwind');
  const storm = beat(s, vo, 'storm');
  const names = beat(s, vo, 'every');
  const sp = useSpring(split, { damping: 22, stiffness: 80 });
  const ph = useSpring(split + 6, { damping: 18, stiffness: 90 });
  const w = interpolate(sp, [0, 1], [1560, 1060]);
  const left = interpolate(sp, [0, 1], [180, 110]);
  const top = interpolate(sp, [0, 1], [110, 170]);
  const phoneLeft = 1300, phoneTop = 110;
  return (
    <AbsoluteFill>
      <Sky tone={0.35} />
      <Screen width={w} style={{ left, top }}>
        <Clip at={AT.howOpen} />
        <Sequence from={storm}><Clip at={AT.howStorm} /></Sequence>
        <Sequence from={names}><Clip at={AT.howNames} zoom={1.6} focus={[0.5, 0.5]} /></Sequence>
      </Screen>
      <Pop at={Math.round(s.lead * FPS) + 8} style={{ left: left + 30, top: top + (w * 9) / 16 - 90, opacity: interpolate(f, [split - 10, split], [1, 0], clamp) }}>
        <div style={{ display: 'flex', gap: 16 }}><Chip text="1 player" size={26} /><Chip text="75 seconds" size={26} color={C.gold} /><Chip text="9 skies" size={26} color={C.violet} /></div>
      </Pop>
      {f >= split && (
        <div style={{ position: 'absolute', left: phoneLeft + (1 - ph) * 700, top: phoneTop, transform: `rotate(${(1 - ph) * 8}deg)` }}>
          {f < hold ? <Phone src="phone/join.jpg" width={330} />
            : f < storm ? <Phone at={AT.howOpen} team="tail" width={330} />
            : <>
              <Sequence from={storm} durationInFrames={names - storm} layout="none"><Phone at={AT.howStorm} team="storm" width={330} /></Sequence>
              <Sequence from={names} layout="none"><Phone at={AT.howNames} team="storm" width={330} /></Sequence>
            </>}
        </div>
      )}
      <Pop at={split + 18} style={{ left: 110, top: 836 }}><Chip text="No app" size={28} color={C.ink} /></Pop>
      <Pop at={split + 30} style={{ left: 360, top: 836 }}><Chip text="No login" size={28} color={C.ink} /></Pop>
      <Pop at={hold} style={{ left: 640, top: 836 }}><Chip text="Hold · let go in the green · 5 s to tap a lane" size={28} color={C.gold} /></Pop>
      <Pop at={tail} style={{ left: 110, top: 910 }}><Chip text="Tailwind · lift where it's going" icon="icon_tail" size={28} /></Pop>
      <Pop at={storm} style={{ left: 920, top: 910 }}><Chip text="Storm · clouds where it escapes" icon="icon_storm" size={28} color={C.violet} /></Pop>
      <Pop at={names + 4} style={{ left: 110, top: 984 }}><Chip text="Every drop has a name" size={28} color={C.gold} /></Pop>
      <Stream from={[phoneLeft + 165, phoneTop + 360]} to={[650, 430]} at={tail + 4} until={storm - 6} color={C.cyan} />
      <Stream from={[phoneLeft + 165, phoneTop + 360]} to={[520, 330]} at={storm + 4} until={names - 6} color={C.violet} />
      <Sfx name="whoosh" at={split} volume={0.5} />
      {[split + 18, split + 30, hold, tail, storm, names + 4].map((a, i) => <Sfx key={i} name="pop" at={a} volume={0.45} />)}
      <Sfx name="spawn_tail" at={tail + 20} game volume={0.5} />
      <Sfx name="spawn_storm" at={storm + 20} game volume={0.5} />
    </AbsoluteFill>
  );
};

// ---------------------------------------------------------------- 4 · montage

export const Montage: React.FC<SceneProps> = ({ s, vo, dur }) => {
  const b = (w: string, n = 0) => beat(s, vo, w, n);
  const each = b('each'), nobody = b('nobody'), last = b('last');
  const cut = (from: number, until: number, children: React.ReactNode, i: number) => (
    <Sequence key={i} from={from} durationInFrames={until - from}>
      {children}
      {i > 0 && <Flash at={0} strength={0.35} />}
      {i > 0 && <Sfx name="whoosh" at={0} volume={0.45} />}
    </Sequence>
  );
  const shade = <AbsoluteFill style={{ background: 'linear-gradient(90deg, rgba(3,5,20,.75) 0%, transparent 45%)' }} />;
  return (
    <AbsoluteFill style={{ background: '#000' }}>
      {cut(0, each, <>
        <Clip at={AT.perfect} zoom={1.25} focus={[0.5, 0.35]} drift={0.08} />{shade}
        <Label title="PERFECT" sub="dead centre: a golden thermal · a cloud that hunts" color={C.gold} at={4} />
        <PhoneIn team="tail" at={AT.perfect} />
        <Sfx name="ring_gold" at={8} game volume={0.5} />
      </>, 0)}
      {cut(each, nobody, <>
        <AbsoluteFill style={{ filter: 'blur(14px) brightness(.55)' }}><Clip at={AT.themes} /></AbsoluteFill>
        <Label title="TWO PHONES" sub="dawn & turquoise · night & lightning" color={C.cyan} at={4} />
        <TwoPhones at={AT.themes} />
      </>, 1)}
      {cut(nobody, last, <>
        <Clip src="solo" at={AT.solo} zoom={1.12} focus={[0.8, 0.4]} drift={0.08} />{shade}
        <Label title="SKY SPIRITS" sub="nobody in line? the sky plays the empty side" color={C.violet} at={4} />
        <Sfx name="spawn_tail" at={8} game volume={0.45} />
      </>, 2)}
      {cut(last, dur, <>
        <Clip at={AT.final} zoom={1.15} focus={[0.45, 0.5]} drift={0.08} />{shade}
        <Label title="FINAL 10" sub="every PERFECT zone doubles" color={C.gold} at={4} />
        <PhoneIn team="storm" at={AT.final} />
        <Sfx name="final" at={6} game volume={0.45} />
      </>, 3)}
    </AbsoluteFill>
  );
};

const TwoPhones: React.FC<{ at: number }> = ({ at }) => {
  const a = useSpring(2, { damping: 18, stiffness: 110 });
  const b = useSpring(10, { damping: 18, stiffness: 110 });
  return <>
    <div style={{ position: 'absolute', left: 1020 + (1 - a) * 900, top: 150, transform: `rotate(${(1 - a) * 10 - 4}deg)` }}><Phone at={at} team="tail" width={330} /></div>
    <div style={{ position: 'absolute', left: 1440 + (1 - b) * 700, top: 190, transform: `rotate(${(1 - b) * 10 + 4}deg)` }}><Phone at={at} team="storm" width={330} /></div>
  </>;
};

const PhoneIn: React.FC<{ team: 'tail' | 'storm'; at: number }> = ({ team, at }) => {
  const p = useSpring(2, { damping: 18, stiffness: 110 });
  return <div style={{ position: 'absolute', left: 1500 + (1 - p) * 500, top: 150, transform: `rotate(${(1 - p) * 10 - 3}deg)` }}>
    <Phone at={at} team={team} width={330} />
  </div>;
};

// ---------------------------------------------------------------- 5 · the fun layer

export const Fun: React.FC<SceneProps> = ({ s, vo }) => {
  const f = useCurrentFrame();
  const { fps } = useVideoConfig();
  const beats = [beat(s, vo, 'every'), beat(s, vo, 'golden'), beat(s, vo, 'assist')];
  const pos = beats.reduce((acc, b) => acc + spring({ frame: f - b, fps, config: { damping: 20, stiffness: 90 } }), 0);
  const cards: { title: string; text: string; color: string; visual: React.ReactNode }[] = [
    { title: 'CALL IT', color: C.cyan, text: 'The crowd predicts the altitude. Right call: +20 and a PROPHET shout-out.',
      visual: <Phone src="phone/callit.jpg" width={230} style={{ left: 40, top: 30 }} /> },
    { title: "TODAY'S SKY", color: C.gold, text: 'Every event day rolls its own weather. Three days, three different games.',
      visual: <div style={{ position: 'absolute', left: 30, top: 120, display: 'flex', flexDirection: 'column', gap: 22 }}>
        <Chip text="Golden Hour" icon="ring_gold" size={22} color={C.gold} />
        <Chip text="Storm Season" icon="icon_storm" size={22} color={C.violet} />
        <Chip text="Feather Day" icon="feather" size={22} color={C.cyan} />
      </div> },
    { title: 'GOLDEN FEATHER', color: C.gold, text: 'Hidden in the same spot all day. By lunch, the whole line knows where.',
      visual: <Img src={art('feather')} style={{ position: 'absolute', left: 90, top: 70, width: 160,
        transform: `rotate(${Math.sin(f / 14) * 14}deg) translateY(${Math.sin(f / 10) * 10}px)`, filter: `drop-shadow(0 0 40px ${C.gold})` }} /> },
    { title: 'ASSIST', color: C.pink, text: 'One-button flight: the game steers, you flap. Kids and first-timers welcome.',
      visual: <Crop src="art/wisp-picker.png" region={[640, 330, 640, 400]} width={300} style={{ left: 20, top: 140, borderRadius: 20 }} /> },
  ];
  return (
    <AbsoluteFill>
      <Sky tone={0.3} rush={0.6} />
      <Words text="REASONS TO STAY IN LINE" size={34} spacing={10} font="body" weight={700} color={C.dim} at={4} stagger={3}
        style={{ position: 'absolute', top: 110, width: '100%' }} />
      {cards.map((c, i) => {
        const d = i - pos, ad = Math.min(1, Math.abs(d));
        return (
          <div key={i} style={{ ...glass, position: 'absolute', left: 560 + d * 860, top: 230, width: 800, height: 560,
            transform: `scale(${1 - ad * 0.2}) rotateY(${-d * 12}deg)`, opacity: 1 - ad * 0.55, filter: `blur(${ad * 4}px)`,
            borderColor: `${c.color}55`, boxShadow: `0 40px 120px rgba(0,0,0,.45), 0 0 80px ${c.color}22` }}>
            {c.visual}
            <div style={{ position: 'absolute', left: 350, right: 50, top: 150 }}>
              <div style={{ fontFamily: display, fontWeight: 800, fontSize: 58, color: c.color, letterSpacing: 1, textShadow: `0 0 40px ${c.color}66` }}>{c.title}</div>
              <div style={{ fontFamily: body, fontWeight: 600, fontSize: 32, color: C.ink, marginTop: 24, lineHeight: 1.35 }}>{c.text}</div>
            </div>
          </div>
        );
      })}
      {beats.map((b, i) => <Sfx key={i} name="whoosh" at={b} volume={0.35} />)}
      <Sfx name="feather" at={beats[1] + 8} game volume={0.4} />
    </AbsoluteFill>
  );
};

// ---------------------------------------------------------------- 6 · after the flight

export const Card: React.FC<SceneProps> = ({ s, vo }) => {
  const f = useCurrentFrame();
  const land = beat(s, vo, 'straight');
  const board = beat(s, vo, 'skill');
  const p = useSpring(land - 12, { damping: 16, stiffness: 90 });
  return (
    <AbsoluteFill>
      <Sky tone={0.45} />
      <div style={{ position: 'absolute', left: 110, top: 170, perspective: 1600 }}>
        <Screen width={1060} style={{ position: 'relative', transform: 'rotateY(10deg)' }}>
          <Img src={staticFile('art/results-big.jpg')} style={{ width: '100%' }} />
        </Screen>
      </div>
      <Stream from={[690, 420]} to={[1480, 520]} at={land - 34} until={land - 6} color={C.gold} count={14} />
      <div style={{ position: 'absolute', left: 1310, top: 120 + (1 - p) * 1000, transform: `rotate(${(1 - p) * -12}deg)` }}>
        {f < board ? <Phone src="phone/card.png" width={360} /> : <Sequence from={board} layout="none"><Phone at={AT.end} team="tail" width={360} /></Sequence>}
      </div>
      {f < board && <Pop at={land + 10} style={{ left: 1290, top: 940 }}><Chip text="Your flight card" size={26} color={C.gold} /></Pop>}
      <Pop at={board} style={{ left: 1290, top: 940 }}><Chip text="Timing · read · hits" size={26} color={C.cyan} /></Pop>
      <Flash at={board} strength={0.25} />
      <Sfx name="whoosh" at={land - 12} volume={0.45} />
      <Sfx name="record" at={land + 4} game volume={0.35} />
      <Sfx name="pop" at={board} volume={0.5} />
      {f < 0 && null}
    </AbsoluteFill>
  );
};

// ---------------------------------------------------------------- 7 · for the events team

export const Events: React.FC<SceneProps> = ({ s, vo }) => {
  const f = useCurrentFrame();
  const b = (w: string) => beat(s, vo, w);
  const kpi = b('flights'), chart = b('engagement'), staff = b('staff'), pin = b('pin');
  const S = 1500 / 1320; // source px -> screen px
  const scroll = interpolate(f, [chart - 14, chart, staff - 6, staff + 26], [100, 400, 400, 1500], { ...clamp, easing: (t: number) => t * t * (3 - 2 * t) });
  const box = (x: number, y: number, w: number, h: number) => ({ x: (x - 300) * S, y: (y - scroll) * S, w: w * S, h: h * S });
  return (
    <AbsoluteFill>
      <Sky tone={0.4} rush={0.5} />
      <Browser width={1500} height={880} url="updraft relay  /dashboard" style={{ left: 210, top: 100 }}>
        <Img src={staticFile('phone/dashboard-full.png')} style={{ position: 'absolute', left: -300 * S, top: -scroll * S, width: 1920 * S }} />
        <Sequence from={kpi} durationInFrames={chart - kpi} layout="none"><Focus {...box(349, 134, 1222, 318)} at={0} label="LIVE KPIs" /></Sequence>
        <Sequence from={chart} durationInFrames={staff - chart} layout="none"><Focus {...box(349, 472, 1222, 615)} at={0} label="ONE-DAY REPORT" color={C.cyan} /></Sequence>
        <Sequence from={staff + 28} durationInFrames={pin - staff - 28} layout="none"><Focus {...box(349, 1931, 1222, 275)} at={0} label="BOOTH CONTROLS" color={C.gold} /></Sequence>
        <Sequence from={pin} layout="none"><Focus {...box(590, 2008, 196, 43)} at={0} label="STAFF PIN" color={C.pink} /></Sequence>
      </Browser>
      {[kpi, chart, staff + 28, pin].map((a, i) => <Sfx key={i} name="pop" at={a} volume={0.45} />)}
      <Sfx name="whoosh" at={staff - 6} volume={0.35} />
    </AbsoluteFill>
  );
};

// ---------------------------------------------------------------- 7b · beyond the booth

export const Beyond: React.FC<SceneProps> = ({ s, vo }) => {
  const f = useCurrentFrame();
  const b = (w: string) => beat(s, vo, w);
  const home = b('home'), wave = b('cloud9'), gold = b('golden'), flash = b('flash');
  const out = interpolate(f, [wave - 8, wave], [1, 0], clamp);
  return (
    <AbsoluteFill>
      <Sky tone={0.4} rush={0.6} />
      <AbsoluteFill style={{ opacity: out }}>
        <Browser width={1500} height={896} url="the broadcast · stream overlay as an OBS browser source" style={{ left: 210, top: 70 }}>
          {/* the broadcast under the overlay: an ElevenLabs-generated arena shot (no real event footage) */}
          <AbsoluteFill style={{ filter: 'brightness(.75) saturate(1.1)' }}><Stinger name="stage" from={0} len={wave} fade={1} rate={Math.min(1, 170 / Math.max(1, wave))} /></AbsoluteFill>
          <Img src={staticFile('phone/overlay.png')} style={{ position: 'absolute', inset: 0, width: '100%' }} />
        </Browser>
        <Pop at={home} style={{ left: 260, top: 990 }}><Chip text="Fans at home play the same flight" size={28} color={C.cyan} /></Pop>
      </AbsoluteFill>
      {f >= wave - 8 && (
        <AbsoluteFill style={{ opacity: 1 - out }}>
          <Sequence from={wave - 8}><Clip at={AT.wave} zoom={1.12} focus={[0.5, 0.45]} drift={0.06} /></Sequence>
          <AbsoluteFill style={{ background: 'linear-gradient(90deg, rgba(3,5,20,.75) 0%, transparent 45%)' }} />
          <Label title="CLOUD9 WAVE" sub="the stage's big moment, on every screen at once" color={C.gold} at={wave + 4} />
          <Sequence from={wave - 8}><PhoneIn team="tail" at={AT.wave} /></Sequence>
        </AbsoluteFill>
      )}
      <Stinger name="gold" from={wave - 14} len={30} fade={10} blend="screen" />
      <Flash at={gold} strength={0.45} />
      <Flash at={flash} strength={0.3} />
      <Sfx name="pop" at={home} volume={0.45} />
      <Sfx name="whoosh" at={wave - 8} volume={0.45} />
      <Sfx name="ring_gold" at={gold} game volume={0.55} />
    </AbsoluteFill>
  );
};

// ---------------------------------------------------------------- 8 · how it's built

export const Built: React.FC<SceneProps> = ({ s, vo }) => {
  const f = useCurrentFrame();
  const b = (w: string, n = 0) => beat(s, vo, w, n);
  const noStore = b('no'), junie = b('built'), tests = b('tests'), ci = b('ci'), report = b('report'), air = b('air'), touch = b('touchscreen');
  const lift = useSpring(junie - 6, { damping: 22, stiffness: 90 });
  const nodes = [
    { x: 110, title: 'Phones', line: 'no app · plain web page', icon: 'icon_phone', color: C.cyan },
    { x: 730, title: 'Relay', line: 'ASP.NET Core · .NET 10', icon: 'icon_tail', color: C.gold },
    { x: 1350, title: 'Booth game', line: 'Unity 6 · URP 2D', icon: 'flyer_1', color: C.violet },
  ];
  const work = [
    { at: tests, title: 'Integration tests', line: 'Junie · relay.Tests', color: C.cyan },
    { at: ci, title: 'CI + Qodana', line: 'Junie · ci.yml', color: C.gold },
    { at: report, title: 'One-day report', line: 'Junie · /api/report', color: C.pink },
    { at: air, title: 'Clip + 5 languages', line: 'Air · card.html', color: C.violet },
    { at: touch, title: 'Touchscreen test', line: 'Playwright · e2e/', color: C.cyan },
  ];
  return (
    <AbsoluteFill>
      <Sky tone={0.5} rush={0.4} />
      <AbsoluteFill style={{ transform: `translateY(${-lift * 170}px) scale(${1 - lift * 0.14})` }}>
        <Words text="HOW IT'S BUILT" size={62} spacing={10} at={4} style={{ position: 'absolute', top: 150, width: '100%' }} />
        <svg width={1920} height={1080} style={{ position: 'absolute' }}>
          {[[570, 730], [1190, 1350]].map(([x1, x2], i) => (
            <line key={i} x1={x1} y1={475} x2={x2} y2={475} stroke={C.cyan} strokeWidth={4} strokeDasharray="14 12" strokeDashoffset={-f * 3}
              opacity={interpolate(f, [30 + i * 15, 45 + i * 15], [0, 0.9], clamp)} />
          ))}
        </svg>
        {nodes.map((n, i) => (
          <Pop key={n.title} at={14 + i * 14} style={{ left: n.x, top: 380 }}>
            <div style={{ ...glass, width: 460, height: 190, padding: 30, borderColor: `${n.color}55`, display: 'flex', gap: 24, alignItems: 'center' }}>
              <Img src={art(n.icon)} style={{ width: 86, filter: `drop-shadow(0 0 20px ${n.color})` }} />
              <div>
                <div style={{ fontFamily: display, fontWeight: 800, fontSize: 40, color: C.ink }}>{n.title}</div>
                <div style={{ fontFamily: body, fontWeight: 600, fontSize: 22, color: n.color, marginTop: 8, whiteSpace: 'nowrap' }}>{n.line}</div>
              </div>
            </div>
          </Pop>
        ))}
        <Pop at={noStore} style={{ left: 0, right: 0, top: 640, display: 'flex', justifyContent: 'center', gap: 20 }}>
          <Chip text="No app store" size={26} color={C.ink} /><Chip text="No cloud bill" size={26} color={C.ink} /><Chip text="100 phones · 0 taps lost" size={26} color={C.gold} />
        </Pop>
      </AbsoluteFill>
      {f >= junie - 6 && (
        <>
          <Words text="JETBRAINS RIDER · JUNIE · JETBRAINS AIR" size={34} spacing={6} font="body" weight={700} color={C.dim} at={junie}
            style={{ position: 'absolute', top: 600, width: '100%' }} />
          <div style={{ position: 'absolute', top: 680, left: 0, right: 0, display: 'flex', justifyContent: 'center', gap: 22 }}>
            {work.map(w => (
              <div key={w.title} style={{ opacity: interpolate(f, [w.at, w.at + 8], [0, 1], clamp),
                transform: `translateY(${interpolate(f, [w.at, w.at + 12], [40, 0], clamp)}px)` }}>
                <div style={{ ...glass, width: 330, padding: '26px 26px', borderColor: `${w.color}66`, boxShadow: `0 30px 90px rgba(0,0,0,.4), 0 0 60px ${w.color}22` }}>
                  <div style={{ fontFamily: display, fontWeight: 800, fontSize: 30, color: C.ink, whiteSpace: 'nowrap' }}>{w.title}</div>
                  <div style={{ fontFamily: 'Consolas, monospace', fontSize: 22, color: w.color, marginTop: 12 }}>{w.line}</div>
                </div>
              </div>
            ))}
          </div>
        </>
      )}
      {nodes.map((_, i) => <Sfx key={i} name="pop" at={14 + i * 14} volume={0.4} />)}
      <Sfx name="whoosh" at={junie - 6} volume={0.35} />
      {work.map(w => <Sfx key={w.title} name="pop" at={w.at} volume={0.45} />)}
    </AbsoluteFill>
  );
};

// ---------------------------------------------------------------- 9 · outro

export const PLAY_URL = 'updraft-relay.onrender.com/judge';

export const Outro: React.FC<SceneProps> = ({ s, vo, dur }) => {
  const f = useCurrentFrame();
  const logo = Math.round(s.lead * FPS);
  const nobody = beat(s, vo, 'nobody');
  const every = beat(s, vo, 'everybody');
  const p = useSpring(logo, { damping: 13, stiffness: 120 });
  const flyY = interpolate(f, [0, logo], [1150, 120], { ...clamp, easing: (t: number) => 1 - (1 - t) ** 3 });
  const rings = [860, 650, 440];
  return (
    <AbsoluteFill>
      <Sky tone={interpolate(f, [0, dur], [0.8, 0.55])} rush={1.4} />
      <Stinger name="portal" from={0} len={24} fade={12} rate={1.4} blend="screen" />
      <AbsoluteFill style={{ background: `radial-gradient(ellipse at 50% 120%, ${C.gold}55, transparent 60%)`, opacity: interpolate(f, [0, 60], [0, 1], clamp) }} />
      {rings.map((y, i) => {
        const passed = flyY < y;
        const k = passed ? interpolate(f - (logo * (1150 - y)) / 1030, [0, 12], [0, 1], clamp) : 0;
        return <Img key={i} src={art('ring_gold')} style={{ position: 'absolute', left: 960 - 110, top: y - 110, width: 220,
          transform: `scale(${1 + k * 1.2})`, opacity: 1 - k }} />;
      })}
      {f < logo + 10 && <Flyer size={150} style={{ left: 885, top: flyY - 75 }} />}
      {f >= logo && (
        <div style={{ position: 'absolute', left: 410, top: 230, width: 1100, transform: `scale(${interpolate(p, [0, 1], [1.5, 1])})`,
          opacity: Math.min(1, p * 2), filter: `blur(${(1 - Math.min(1, p)) * 10}px)` }}>
          <Img src={art('logo')} style={{ width: '100%' }} />
        </div>
      )}
      <Words text="Nobody waits." at={nobody} size={84} style={{ position: 'absolute', top: 600, width: '100%' }} />
      <Words text="Everybody plays." at={every} size={84} accent={{ plays: C.gold }} style={{ position: 'absolute', top: 700, width: '100%' }} />
      <Words text="Cloud9 × JetBrains · Sky's the Limit 2026 · Category 3" at={every + 24} stagger={1} size={26} font="body" weight={600} color={C.dim}
        style={{ position: 'absolute', top: 930, width: '100%' }} />
      <Words text="Voice, sound effects and music (Eleven Music) made with elevenlabs.io" at={every + 28} stagger={1} size={20} font="body" weight={500} color={C.dim}
        style={{ position: 'absolute', top: 985, width: '100%' }} />
      {PLAY_URL && <Pop at={every + 30} style={{ left: 0, right: 0, top: 840, display: 'flex', justifyContent: 'center' }}><Chip text={`Try it now · ${PLAY_URL}`} size={26} color={C.gold} /></Pop>}
      <AbsoluteFill style={{ background: '#000', opacity: interpolate(f, [dur - 24, dur], [0, 1], clamp) }} />
      {rings.map((y, i) => <Sfx key={i} name="ring" game at={Math.round((logo * (1150 - y)) / 1030)} volume={0.4} />)}
      <Sfx name="impact" at={logo} volume={0.8} />
    </AbsoluteFill>
  );
};
