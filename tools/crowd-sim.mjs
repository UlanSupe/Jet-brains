// Fake queue: N phones join a room, read the flyer's heading and play CHARGE & DROP: charge, flick into a lane.
// For rehearsals and the demo video when the real crowd isn't there.  node tools/crowd-sim.mjs [room] [phones] [relay]
import { laneFor } from './crowd-sim-lane.mjs';

const [room = 'BOOTH', count = '6', relay = 'ws://localhost:5080'] = process.argv.slice(2);
const names = ['Nova', 'Kite', 'Ember', 'Gale', 'Pixel', 'Zephyr', 'Rook', 'Juno', 'Echo', 'Drift'];
const log = { drops: 0, perfect: 0, burned: 0, ends: 0 };
for (let i = 0; i < +count; i++) {
  const team = i % 2 ? 'storm' : 'tail';
  const ws = new WebSocket(`${relay}/ws?role=phone&room=${room}`);
  let running = false, sky = null, myId = 0;
  const send = o => ws.readyState === 1 && ws.send(JSON.stringify(o));
  ws.onopen = () => send({ t: 'join', name: names[i % names.length], team });
  ws.onmessage = e => {
    const m = JSON.parse(e.data);
    if (m.t === 'welcome') myId = m.id;
    if (m.t === 'state') running = m.phase === 'run';
    if (m.t === 'sky') sky = m;
    if (m.t === 'predict_open') setTimeout(() => send({ t: 'predict', opt: Math.floor(Math.random() * 3) }), 800 + Math.random() * 4000);
    if (m.t === 'run_end') { log.ends++; console.log(`[${names[i % names.length]}] run_end`, JSON.stringify(m.crowd?.find(c => c.id === myId))); }
  };
  // One charge every couple of seconds: most land in the green, some PERFECT, some burn (and send nothing).
  const charge = () => {
    setTimeout(charge, 1600 + Math.random() * 1800);
    if (!running || !sky) return;
    const roll = Math.random();
    if (roll < 0.15) { log.burned++; return; }
    const perfect = roll > 0.7;
    setTimeout(() => { send({ t: 'drop', lane: laneFor(sky, team), perfect }); log.drops++; if (perfect) log.perfect++; }, 800);
  };
  setTimeout(charge, Math.random() * 1500);
}
setInterval(() => console.log('crowd-sim', JSON.stringify(log)), 5000);
