import { loadFont as loadSora } from '@remotion/google-fonts/Sora';
import { loadFont as loadInter } from '@remotion/google-fonts/Inter';

export const display = loadSora('normal', { weights: ['600', '800'], subsets: ['latin'] }).fontFamily;
export const body = loadInter('normal', { weights: ['400', '600', '700'], subsets: ['latin'] }).fontFamily;

// The game's own palette (Tuning.cs / style.css).
export const C = {
  navy: '#070b24',
  ink: '#eef3ff',
  dim: '#9aa6d6',
  cyan: '#5ee1ff',
  violet: '#c77dff',
  gold: '#ffd15a',
  pink: '#ff7ab8',
};

export const FPS = 30;
export const T = 16; // transition length in frames

// One entry per scene. Duration = lead + voice-over + pad (+ the transition overlap), so the voice is never cut.
// `text` mirrors what the narrator says (no audio tags): it drives captions and word-synced animation.
export type Scene = { id: string; vo?: string; text?: string; lead: number; pad: number; min?: number };

export const SCENES: Scene[] = [
  { id: 'cold', lead: 0, pad: 0, min: 2.7 }, // flash-forward of the best moments, before a word is said
  { id: 'hook', vo: 's1', lead: 0.6, pad: 0.6,
    text: 'At every esports booth, one fan plays… and fifteen people stand in line, staring at their phones.' },
  { id: 'turn', vo: 's2', lead: 0.2, pad: 2.6, text: 'So we asked: what if the line WAS the game?' },
  { id: 'how', vo: 'v3_s3', lead: 0.4, pad: 0.6,
    text: 'One player flies a little sky spirit up nine layers of sky, in seventy-five seconds. Everyone in line scans a QR code — no app, no login — and gets a game of their own. Hold the ring… let go when it turns green… then you have five seconds to read the flyer and tap a lane. Team Tailwind throws lift where the flyer is going. Team Storm drops thunderclouds where it will try to escape. And every drop carries the name of the fan who threw it.' },
  { id: 'montage', vo: 's4', lead: 0.3, pad: 0.8,
    text: "Hit the dead centre, and it's a PERFECT: a golden thermal… or a storm cloud that hunts. Each side gets its own phone: dawn and turquoise, or night and lightning. Nobody in line yet? Sky spirits play the empty side, until a real fan takes it over. And in the last ten seconds, every PERFECT zone doubles." },
  { id: 'fun', vo: 's5', lead: 0.4, pad: 0.6,
    text: 'Before takeoff, the crowd calls how high the flyer will get. Every day rolls its own weather. A golden feather hides in the same spot all day… so by lunchtime, the whole line is shouting where it is. And Assist mode gives kids and first-timers a real flight, with one button.' },
  { id: 'card', vo: 'v3_s6', lead: 0.3, pad: 0.6,
    text: "Every flight ends with a shareable card and a video clip, straight to the player's phone. And every fan in line sees the skill behind their drops: timing, read, and hits." },
  { id: 'events', vo: 'v3_s7', lead: 0.3, pad: 0.6,
    text: "For the events team, there's a live dashboard and a one-day report: flights, phones joined, peak crowd, engagement by the hour. Staff run the booth from any laptop, behind a PIN." },
  { id: 'beyond', vo: 'v3_beyond', lead: 0.3, pad: 0.8,
    text: "And the game doesn't stop at the rope. A stream overlay puts the same QR on the broadcast, so fans at home play the same flight as the line. When Cloud9 takes a round on stage, staff hit the Cloud9 wave: golden lift for the flyer… and a flash on every phone." },
  // Only claims the repo backs up: Junie's work is in relay.Tests/, ci.yml, qodana.yaml, booth.http, /api/report;
  // Air's in card.html (Clip) and the phone page's five languages (docs/AIR_TASKS.md); the touch test in e2e/.
  { id: 'built', vo: 'v3_s8', lead: 0.4, pad: 0.8,
    text: "Under the hood: Unity 6 for the game, an ASP.NET Core relay, and plain web pages — no app store, no cloud bill. Built in JetBrains Rider. Junie wrote the relay's integration tests, the CI with Qodana, and the one-day report. JetBrains Air built the flight clip and the phone page in five languages. And on every push, a real touchscreen test plays the phone." },
  { id: 'outro', vo: 's9', lead: 0.6, pad: 3.4, text: 'UPDRAFT. Nobody waits. Everybody plays.' },
];

export const sceneFrames = (s: Scene, vo: number) =>
  Math.round(Math.max(s.min ?? 0, s.lead + vo + s.pad) * FPS) + T;

// Word timings estimated from the text: synthetic voices keep an even pace, so characters + punctuation pauses
// land within a few frames. Seconds from the start of the voice-over clip.
export type Word = { w: string; t: number; end: number };

export const wordTimes = (text: string, dur: number): Word[] => {
  const toks = text.split(/\s+/).filter(Boolean);
  const weight = (tok: string) =>
    tok.replace(/[^\p{L}\p{N}]/gu, '').length + 2 + (/[,:;]$/.test(tok) || tok === '—' ? 5 : 0) + (/[.?!…]$/.test(tok) ? 10 : 0);
  const ws = toks.map(weight);
  const total = ws.reduce((a, b) => a + b, 0);
  const speech = dur * 0.96;
  let acc = 0;
  return toks.map((w, i) => {
    const t = (acc / total) * speech;
    acc += ws[i];
    return { w, t, end: (acc / total) * speech };
  });
};

const norm = (s: string) => s.toLowerCase().replace(/[^\p{L}\p{N}-]/gu, '');

// Frame (relative to the scene start) at which `word` is spoken; nth = which occurrence.
export const beat = (scene: Scene, vo: number, word: string, nth = 0) => {
  const hits = wordTimes(scene.text ?? '', vo).filter(x => norm(x.w) === norm(word));
  const hit = hits[Math.min(nth, hits.length - 1)];
  return Math.round(((hit?.t ?? 0) + scene.lead) * FPS);
};
