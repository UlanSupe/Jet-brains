// Fake queue: N phones join a room, read the sky map, play cards, vote, react, fire specials and tap the Final
// Gust. For rehearsals and the demo video when the real crowd isn't there.  node tools/crowd-sim.mjs [room] [phones] [relay]
const [room = 'BOOTH', count = '6', relay = 'ws://localhost:5080'] = process.argv.slice(2);
const names = ['Nova', 'Kite', 'Ember', 'Gale', 'Pixel', 'Zephyr', 'Rook', 'Juno', 'Echo', 'Drift'];
const reactions = ['fire', 'wow', 'heart', 'star'];
const cost = { thermal: 2, updraft: 4, flare: 5, cloud: 2, squall: 4, mirage: 4 };
const log = { plays: 0, refused: 0, votes: 0, ends: 0, specials: 0 };
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));

for (let i = 0; i < +count; i++) {
  const team = i % 2 ? 'storm' : 'tail';
  const ws = new WebSocket(`${relay}/ws?role=phone&room=${room}`);
  let running = false, final = false, specialUsed = false, energy = 5, pts = 0, sky = null, myId = 0;
  const send = o => ws.readyState === 1 && ws.send(JSON.stringify(o));
  ws.onopen = () => send({ t: 'join', name: names[i % names.length], team });
  ws.onmessage = e => {
    const m = JSON.parse(e.data);
    if (m.t === 'welcome') myId = m.id;
    if (m.t === 'state') { running = m.phase === 'run'; final = running && m.time <= 10; }
    if (m.t === 'sky') sky = m;
    if (m.t === 'you') { energy = m.e / 10; pts = m.pts; if (m.card) m.ok ? log.plays++ : log.refused++; }
    if (m.t === 'run_start') specialUsed = false;
    if (m.t === 'vote_open') { log.votes++; setTimeout(() => send({ t: 'vote', vid: m.vid, opt: team === 'tail' ? 0 : 1 }), 500 + Math.random() * 3000); }
    if (m.t === 'predict_open') setTimeout(() => send({ t: 'predict', opt: Math.floor(Math.random() * 3) }), 800 + Math.random() * 4000);
    if (m.t === 'special') log.specials++;
    if (m.t === 'run_end') { log.ends++; console.log(`[${names[i]}] run_end`, JSON.stringify(m.crowd?.find(c => c.id === myId))); }
  };

  // A rough read of the map: guess where the flyer will be in a second or two and play there.
  function play() {
    if (!running || final || !sky) return;
    const lead = 0.8 + Math.random() * 1.4;
    const x = clamp(sky.fx / 10 + (sky.vx / 10) * lead + (Math.random() - 0.5) * 3, -7.5, 7.5);
    const ahead = clamp(5 + Math.random() * 7, 4.5, 17);
    let card;
    if (team === 'tail') {
      // A Flare where Storm hid something, if the map shows one.
      const o = sky.o || [];
      for (let k = 0; k + 3 < o.length; k += 4) {
        if ((o[k] === 2 || o[k] === 4) && energy >= cost.flare && Math.random() < 0.6) {
          return send({ t: 'play', card: 'flare', x: o[k + 1] / 10, y: clamp(o[k + 2] / 10 - sky.fy / 10, 4.5, 17) });
        }
      }
      card = energy >= 4 && Math.random() < 0.4 ? 'updraft' : 'thermal';
    } else {
      card = energy >= 4 ? (Math.random() < 0.5 ? 'squall' : 'mirage') : 'cloud';
    }
    if (energy >= cost[card]) send({ t: 'play', card, x: +x.toFixed(1), y: +ahead.toFixed(1) });
  }
  setInterval(() => { if (running && !final) energy = Math.min(10, energy + 0.08); }, 100);   // the game refills it too
  setTimeout(() => setInterval(play, 1300 + Math.random() * 1200), Math.random() * 1500);
  // The Final Gust is still a tap race; humans get excited.
  setInterval(() => { if (final && Math.random() < 0.95) send({ t: 'gust' }); }, 180);
  setInterval(() => {
    if (!running) return;
    if (Math.random() < 0.35) send({ t: 'react', r: reactions[Math.floor(Math.random() * 4)] });
    if (!specialUsed && !final && pts >= 25 && Math.random() < 0.3) { specialUsed = true; send({ t: 'special' }); }
  }, 1500);
}
setInterval(() => console.log('crowd-sim', JSON.stringify(log)), 5000);
