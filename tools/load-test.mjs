// Load test: N simulated phones and one stand-in game socket against a relay, in a room of their own (the real
// booth room is not touched). Measures what a crowd feels: drop -> game latency, game -> every phone fan-out
// latency, and that the one-drop-per-0.35-s limit holds against a script flicking far faster than a thumb can.
//   node tools/load-test.mjs [relay=ws://localhost:5080] [phones=50] [seconds=30]
// Both ends run on this machine, so every latency below includes the network trip to the relay and back.
const [relay = 'ws://localhost:5080', count = '50', secs = '30'] = process.argv.slice(2);
const room = 'LOAD' + Math.floor(Math.random() * 1e4);
const TAP_MS = 400, SPAM_MS = 40; // a drop every 0.4 s (faster than any real charge); 25/s for the spammer

const open = url => new Promise((res, rej) => { const ws = new WebSocket(url); ws.onopen = () => res(ws); ws.onerror = rej; });
const pct = (a, p) => { const s = [...a].sort((x, y) => x - y); return s.length ? s[Math.min(s.length - 1, Math.floor((p / 100) * s.length))] : NaN; };
const ms = v => `${Math.round(v)} ms`;
const sleep = t => new Promise(r => setTimeout(r, t));

const game = await open(`${relay}/ws?role=game&room=${room}`);
const sentAt = new Map(), gotById = new Map(), tapLat = [], fanLat = [];
game.onmessage = e => {
  const m = JSON.parse(e.data);
  if (m.t !== 'drop') return;
  gotById.set(m.id, (gotById.get(m.id) ?? 0) + 1);
  const q = sentAt.get(m.id);
  if (q?.length) tapLat.push(performance.now() - q.shift());
};

const join = async i => {
  const t = performance.now();
  const ws = await open(`${relay}/ws?role=phone&room=${room}`);
  const connectMs = performance.now() - t;
  const id = await new Promise(r => ws.addEventListener('message', e => r(JSON.parse(e.data).id), { once: true }));
  ws.addEventListener('message', e => { const m = JSON.parse(e.data); if (m.t === 'ping') fanLat.push(performance.now() - m.ts); });
  ws.send(JSON.stringify({ t: 'join', name: `Load${i}`, team: i % 2 ? 'storm' : 'tail' }));
  return { ws, id, connectMs };
};
const phones = (await Promise.all(Array.from({ length: +count }, (_, i) => join(i).catch(() => null)))).filter(Boolean);
const spammer = await join(999);
await sleep(1000);

let sent = 0, spamSent = 0;
const timers = phones.map(p => setInterval(() => {
  (sentAt.get(p.id) ?? sentAt.set(p.id, []).get(p.id)).push(performance.now());
  p.ws.send('{"t":"drop","lane":1,"perfect":false}'); sent++;
}, TAP_MS));
timers.push(setInterval(() => { spammer.ws.send('{"t":"drop","lane":0,"perfect":true}'); spamSent++; }, SPAM_MS));
timers.push(setInterval(() => game.send(JSON.stringify({ t: 'ping', ts: performance.now() })), 250));
await sleep(+secs * 1000);
timers.forEach(clearInterval);
await sleep(2000);

const got = phones.reduce((s, p) => s + (gotById.get(p.id) ?? 0), 0);
const spamGot = gotById.get(spammer.id) ?? 0;
const conn = phones.map(p => p.connectMs);
console.log(`relay ${relay} · room ${room} · ${secs} s`);
console.log(`phones connected   ${phones.length}/${count}   connect p50 ${ms(pct(conn, 50))} · p95 ${ms(pct(conn, 95))}`);
console.log(`drops              ${sent} sent · ${got} reached the game · ${sent - got} lost`);
console.log(`drop -> game       p50 ${ms(pct(tapLat, 50))} · p95 ${ms(pct(tapLat, 95))} · p99 ${ms(pct(tapLat, 99))} · max ${ms(Math.max(...tapLat))}`);
console.log(`game -> phones     p50 ${ms(pct(fanLat, 50))} · p95 ${ms(pct(fanLat, 95))} · max ${ms(Math.max(...fanLat))} over ${fanLat.length} deliveries`);
console.log(`rate limit         spammer sent ${(spamSent / +secs).toFixed(1)}/s · game got ${(spamGot / +secs).toFixed(1)}/s (cap 2.9/s)`);
[...phones, spammer].forEach(p => p.ws.close());
game.close();
