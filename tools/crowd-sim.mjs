// Fake queue: N phones join a room, tap gusts, vote, react and fire their specials. For rehearsals and the
// demo video when the real crowd isn't there.  node tools/crowd-sim.mjs [room] [phones] [relay]
const [room = 'BOOTH', count = '6', relay = 'ws://localhost:5080'] = process.argv.slice(2);
const names = ['Nova', 'Kite', 'Ember', 'Gale', 'Pixel', 'Zephyr', 'Rook', 'Juno', 'Echo', 'Drift'];
const reactions = ['fire', 'wow', 'heart', 'star'];
const log = { spawns: 0, votes: 0, ends: 0, specials: 0 };

for (let i = 0; i < +count; i++) {
  const team = i % 2 ? 'storm' : 'tail';
  const ws = new WebSocket(`${relay}/ws?role=phone&room=${room}`);
  let running = false, final = false, gusts = 0, specialUsed = false;
  const send = o => ws.readyState === 1 && ws.send(JSON.stringify(o));
  ws.onopen = () => send({ t: 'join', name: names[i % names.length], team });
  ws.onmessage = e => {
    const m = JSON.parse(e.data);
    if (m.t === 'state') { running = m.phase === 'run'; final = running && m.time <= 10; }
    if (m.t === 'run_start') { gusts = 0; specialUsed = false; }
    if (m.t === 'vote_open') { log.votes++; setTimeout(() => send({ t: 'vote', vid: m.vid, opt: team === 'tail' ? 0 : 1 }), 500 + Math.random() * 3000); }
    if (m.t === 'predict_open') setTimeout(() => send({ t: 'predict', opt: Math.floor(Math.random() * 3) }), 800 + Math.random() * 4000);
    if (m.t === 'spawn') log.spawns++;
    if (m.t === 'special') log.specials++;
    if (m.t === 'run_end') { log.ends++; console.log(`[${names[i]}] run_end`, JSON.stringify(m)); }
  };
  // Tap faster in the final; humans get excited too.
  setInterval(() => { if (running && Math.random() < (final ? 0.95 : 0.6)) { send({ t: 'gust' }); gusts++; } }, 180);
  setInterval(() => {
    if (!running) return;
    if (Math.random() < 0.35) send({ t: 'react', r: reactions[Math.floor(Math.random() * 4)] });
    if (!specialUsed && !final && gusts >= 25 && Math.random() < 0.15) { specialUsed = true; send({ t: 'special' }); }
  }, 1500);
}
setInterval(() => console.log('crowd-sim', JSON.stringify(log)), 5000);
