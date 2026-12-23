// Records one phone's flight for the demo video: joins a room, plays CHARGE & DROP like a sharp player, and logs every
// message it receives plus its own touches, stamped with flight time (the game's "rt"), so the phone page's replay
// mode can be lined up frame by frame with a recording of the booth screen.
//   node tools/phone-recorder.mjs <room> <name> <tail|storm> <out.json> [relay]
import { writeFileSync } from 'node:fs';
import { laneFor } from './crowd-sim-lane.mjs';

const [room = 'BOOTH', name = 'Kite', team = 'storm', out = 'phone.json', relay = 'ws://localhost:5080'] = process.argv.slice(2);
const log = [];
let rt = -1, running = false, sky = null, ended = false;

const ws = new WebSocket(`${relay}/ws?role=phone&room=${room}&key=recorder${name}${team}0000000000`);
const send = o => { if (ws.readyState === 1) ws.send(JSON.stringify(o)); };
ws.onopen = () => send({ t: 'join', name, team });
ws.onmessage = e => {
  const m = JSON.parse(e.data);
  if (m.t === 'sky') rt = m.rt;
  if (m.t === 'state') { running = m.phase === 'run'; if (running) rt = Math.max(rt, 75 - m.time); }
  log.push({ rt, m });
  if (m.t === 'sky') sky = m;
  if (m.t === 'predict_open') console.log('flyer', m.player);   // the autopilot picks a random callsign: re-take if it's a secret one
  if (m.t === 'predict_open') setTimeout(() => { send({ t: 'predict', opt: 1 }); log.push({ rt, m: { t: '_predict', opt: 1 } }); }, 1500);
  if (m.t === 'run_end' && !ended) {
    ended = true;
    let k = 0;
    const tick = setInterval(() => log.push({ rt: rt + (k += 0.25), m: { t: '_noop' } }), 250);
    setTimeout(() => { clearInterval(tick); writeFileSync(out, JSON.stringify({ name, team, log })); console.log('saved', out, log.length, 'messages'); process.exit(0); }, 9000);
  }
};

// A sharp player, in the phone's two beats: hold and let go near dead centre (0.8 s; half PERFECT), then read the
// flyer for 0.5-1.5 s and tap its lane (Storm: sometimes its escape lane).
const charge = () => {
  const read = 0.5 + Math.random();
  setTimeout(charge, (0.8 + read) * 1000 + 700 + Math.random() * 700);
  if (!running || !sky) return;
  const perfect = Math.random() < 0.5, off = perfect ? Math.random() * 0.06 : 0.09 + Math.random() * 0.08;
  log.push({ rt, m: { t: '_charge' } });
  setTimeout(() => {
    log.push({ rt, m: { t: '_arm', perfect, off: Math.round(off * 1000) } });
    setTimeout(() => {
      const lane = laneFor(sky, team);
      send({ t: 'drop', lane, perfect }); log.push({ rt, m: { t: '_drop', lane, perfect } });
    }, read * 1000);
  }, (0.8 + (Math.random() < 0.5 ? -off : off)) * 1000);
};
setTimeout(charge, 600);
