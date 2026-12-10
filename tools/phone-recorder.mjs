// Records one phone's flight for the demo video: joins a room, plays cards like a sharp player, and logs every message
// it receives plus its own taps, stamped with flight time (the game's "rt"), so the phone page's replay mode can be
// lined up frame by frame with a recording of the booth screen.
//   node tools/phone-recorder.mjs <room> <name> <tail|storm> <out.json> [relay]
import { writeFileSync } from 'node:fs';

const [room = 'BOOTH', name = 'Kite', team = 'storm', out = 'phone.json', relay = 'ws://localhost:5080'] = process.argv.slice(2);
const cost = { thermal: 2, updraft: 4, flare: 5, cloud: 2, squall: 4, mirage: 4 };
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const log = [];
let rt = -1, running = false, final = false, energy = 5, pts = 0, sky = null, specialUsed = false, ended = false;

const ws = new WebSocket(`${relay}/ws?role=phone&room=${room}&key=recorder${name}${team}0000000000`);
const send = o => {
  if (ws.readyState !== 1) return;
  ws.send(JSON.stringify(o));
  if (o.t === 'play') log.push({ rt, m: { t: '_tap', card: o.card, x: o.x, y: o.y } });
  if (o.t === 'vote') log.push({ rt, m: { t: '_vote', opt: o.opt } });
  if (o.t === 'predict') log.push({ rt, m: { t: '_predict', opt: o.opt } });
};
ws.onopen = () => send({ t: 'join', name, team });
ws.onmessage = e => {
  const m = JSON.parse(e.data);
  if (m.t === 'sky') rt = m.rt;
  if (m.t === 'state') { running = m.phase === 'run'; final = running && m.time <= 10; if (running) rt = Math.max(rt, 75 - m.time); }
  log.push({ rt, m });
  if (m.t === 'sky') sky = m;
  if (m.t === 'you') { energy = m.e / 10; pts = m.pts; }
  if (m.t === 'run_start') specialUsed = false;
  if (m.t === 'vote_open') setTimeout(() => send({ t: 'vote', vid: m.vid, opt: team === 'tail' ? 0 : 1 }), 900 + Math.random() * 1500);
  if (m.t === 'predict_open') setTimeout(() => send({ t: 'predict', opt: 1 }), 1500);
  if (m.t === 'run_end' && !ended) {
    ended = true;
    let k = 0;
    const tick = setInterval(() => log.push({ rt: rt + (k += 0.25), m: { t: '_noop' } }), 250);
    setTimeout(() => { clearInterval(tick); writeFileSync(out, JSON.stringify({ name, team, log })); console.log('saved', out, log.length, 'messages'); process.exit(0); }, 9000);
  }
};

// Plays the way a sharp player would: read the flyer's heading, put lies (or help) right in its path.
setInterval(() => {
  if (!running || final || !sky) return;
  energy = Math.min(10, energy + 0.08 * 12);   // the game refills it too; its reply corrects this
  const o = sky.o || [];
  const lead = 1 + Math.random();
  const x = +clamp(sky.fx / 10 + (sky.vx / 10) * lead + (Math.random() - 0.5) * 1.6, -7.5, 7.5).toFixed(1);
  const ahead = +clamp(6 + Math.random() * 5, 4.5, 17).toFixed(1);
  let card;
  if (team === 'tail') {
    for (let k = 0; k + 3 < o.length; k += 4)
      if ((o[k] === 2 || o[k] === 4) && energy >= cost.flare && o[k + 2] > sky.fy + 45)
        return send({ t: 'play', card: 'flare', x: o[k + 1] / 10, y: +clamp(o[k + 2] / 10 - sky.fy / 10, 4.5, 17).toFixed(1) });
    card = energy >= 4 && Math.random() < 0.5 ? 'updraft' : 'thermal';
  } else card = energy >= 4 ? (Math.random() < 0.55 ? 'squall' : 'mirage') : 'cloud';
  if (energy >= cost[card]) send({ t: 'play', card, x, y: ahead });
}, 1200);
setInterval(() => { if (running && !specialUsed && !final && pts >= 25) { specialUsed = true; send({ t: 'special' }); } }, 1000);
