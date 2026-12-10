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
  { id: 'how', vo: 's3', lead: 0.4, pad: 0.6,
    text: 'One player flies a little sky spirit up nine layers of sky, in seventy-five seconds. Everyone in line scans a QR code — no app, no login — and gets a live map of the sky ahead… and a hand of cards. Team Tailwind plants thermals to lift the flyer. Team Storm plants thunderclouds to knock them down. And every card carries the name of the fan who played it.' },
  { id: 'montage', vo: 's4', lead: 0.3, pad: 0.8,
    text: "But the best cards are secret. Storm hides squalls and mirages that only the phones can see… so the whole line starts shouting: go left, it's safe! Tailwind fires a flare to expose them. Win with your cards, and unlock a hero move: a golden Jet Stream… or a Twister. And in the last ten seconds, the whole line takes over. Final Gust: a tug-of-war for the flyer." },
  { id: 'fun', vo: 's5', lead: 0.4, pad: 0.6,
    text: 'Before takeoff, the crowd calls how high the flyer will get. Every day rolls its own weather. A golden feather hides in the same spot all day… so by lunchtime, the whole line is shouting where it is. And Assist mode gives kids and first-timers a real flight, with one button.' },
  { id: 'card', vo: 's6', lead: 0.3, pad: 0.6,
    text: "Every flight ends with a shareable card — altitude curve, badges, the crowd's verdict — straight to the player's phone. And the crowd gets its own leaderboard." },
  { id: 'events', vo: 's7', lead: 0.3, pad: 0.6,
    text: "For the events team, there's a live dashboard: flights, phones joined, peak crowd, engagement by the hour. Staff can switch today's sky, record a pro's ghost, or put a message on the big screen — from any laptop, behind a PIN." },
  // Only claims the repo backs up: Junie's work is in relay.Tests/, .github/workflows/ci.yml, qodana.yaml, /api/report.
  { id: 'built', vo: 's8', lead: 0.4, pad: 0.8,
    text: "Under the hood: Unity 6 for the game, an ASP.NET Core relay, and plain web pages — no app store, no cloud bill. And Junie, the AI agent in JetBrains Rider, wrote the relay's integration tests, the CI with Qodana, and the events team's one-day report." },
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
