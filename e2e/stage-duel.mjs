// The stage screen and the duel link, against a fake booth screen on a running relay: the flight in the air climbs the
// board as its own row, a new number one gets its banner, and the flight card hands out a link the game can read.
//   RELAY=http://localhost:5080 node e2e/stage-duel.mjs
import { chromium } from 'playwright';
import assert from 'node:assert/strict';

const RELAY = process.env.RELAY || 'http://localhost:5080';
const room = 'S' + Array.from({ length: 5 }, () => 'ABCDEFGHJKLMNPQRSTUVWXYZ'[Math.floor(Math.random() * 24)]).join('');
const sleep = ms => new Promise(r => setTimeout(r, ms));
const d = new Date(), day = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;

let token;
const game = new WebSocket(`${RELAY.replace(/^http/, 'ws')}/ws?role=game&room=${room}`);
await new Promise((ok, fail) => { game.onopen = ok; game.onerror = fail; });
game.onmessage = e => { const m = JSON.parse(e.data); if (m.t === 'flight') token = m.token; };
const state = (player, alt, score, phase = 'run') => game.send(JSON.stringify({ t: 'state', phase, player, layer: 1, alt, score, time: 40, top: 5400, par: 2700 }));
async function fly(name, meters, score) {
  token = null;
  game.send(JSON.stringify({ t: 'run_start', player: name }));
  state(name, meters, score);
  while (!token) await sleep(20);
  game.send(JSON.stringify({ t: 'run_end', player: name, alt: meters, verdict: 'storm', crowd: [] }));
  const res = await fetch(`${RELAY}/api/run`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({
    room, name, score, meters, layer: 1, style: score - meters, day, token, verdict: 'storm', sky: 'STORM SEASON', rank: 1, secs: 75, path: Array.from({ length: 75 }, (_, i) => Math.round(i / 74 * meters)) }) });
  assert.equal(res.status, 200, 'the relay takes the score');
  return (await res.json()).id;
}

const browser = await chromium.launch();
try {
  await fly('KAI', 200, 240);
  const id = await fly('OMI', 250, 300);

  const stage = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
  const errors = [];
  stage.on('pageerror', e => errors.push(e.message));
  await stage.goto(`${RELAY}/stage?room=${room}`);
  const rows = () => stage.$$eval('#flyers li', ls => ls.map(l => `${l.dataset.n} ${l.querySelector('span').firstChild.textContent}${l.classList.contains('live') ? '*' : ''}`));
  await stage.waitForFunction(() => document.querySelectorAll('#flyers li').length === 2);
  assert.deepEqual(await rows(), ['1 OMI', '2 KAI']);

  game.send(JSON.stringify({ t: 'run_start', player: 'ZOE' }));
  state('ZOE', 100, 120);
  await stage.waitForSelector('#flyers li.live');
  assert.deepEqual(await rows(), ['1 OMI', '2 KAI', '3 ZOE*'], 'a new flight starts at the bottom');
  state('ZOE', 230, 270);
  await sleep(300);
  assert.deepEqual(await rows(), ['1 OMI', '2 ZOE*', '3 KAI'], 'and climbs past KAI while still flying');
  state('', 0, 0, 'attract');
  await sleep(300);
  assert.deepEqual(await rows(), ['1 OMI', '2 KAI'], 'a dropped flight leaves the board');

  await fly('ZOE', 280, 400);
  await stage.waitForSelector('#top1.on', { timeout: 8000 });
  assert.equal(await stage.textContent('#top1'), 'NEW #1 · ZOE · 400');
  assert.deepEqual(errors, []);

  const card = await browser.newPage();
  await card.goto(await (await fetch(`${RELAY}/card-url?id=${id}`)).text().then(u => `${RELAY}/card/${id}${new URL(u).hash}`));
  await card.waitForSelector('#duel:not([hidden])');
  const duel = new URL(await card.getAttribute('#beat', 'href')).searchParams.get('duel');
  const [name, score, on, sky, secs, path] = duel.split('.');
  assert.deepEqual([name, score, on, sky, secs], ['OMI', '300', day.replaceAll('-', ''), '1', '75']);
  assert.equal(path.split('-').length, 20);
  assert.equal(path.split('-').at(-1), '250', 'the climb ends where the flight did');
  console.log('stage and duel: ok');
} finally {
  await browser.close();
  game.close();
}
