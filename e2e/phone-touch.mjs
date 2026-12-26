// The phone page under a real touchscreen: a Chromium phone (touch events through the browser's own input pipeline,
// not synthetic DOM events) plays Charge & Drop against a fake booth screen on a running relay, and every check
// below is a way a real thumb at a booth could go wrong.
//   RELAY=http://localhost:5080 node e2e/phone-touch.mjs
import { chromium, devices } from 'playwright';
import assert from 'node:assert/strict';

const RELAY = process.env.RELAY || 'http://localhost:5080';
const room = 'E' + Math.random().toString(36).slice(2, 7).toUpperCase().replace(/[^A-Z]/g, 'Q').padEnd(5, 'Q');
const sleep = ms => new Promise(r => setTimeout(r, ms));

// ------------------------------------------------------------ a fake booth screen: always mid-flight
const drops = [];
const game = new WebSocket(`${RELAY.replace(/^http/, 'ws')}/ws?role=game&room=${room}`);
await new Promise((ok, fail) => { game.onopen = ok; game.onerror = fail; });
game.onmessage = e => { const m = JSON.parse(e.data); if (m.t === 'drop') drops.push({ lane: m.lane, perfect: m.perfect, at: Date.now() }); };
const flying = setInterval(() => {
  game.send(JSON.stringify({ t: 'state', phase: 'run', time: 60, player: 'E2E', layer: 2, alt: 900, top: 5400, par: 2700 }));
  game.send(JSON.stringify({ t: 'sky', rt: 15, fx: 0, fy: 900, vx: 0, vy: 60, o: [] }));
}, 200);

// ------------------------------------------------------------ the phone
const browser = await chromium.launch();
const context = await browser.newContext({ ...devices['Pixel 7'], locale: 'en-US' });
const page = await context.newPage();
const errors = [];
page.on('pageerror', e => errors.push(e.message));
await page.goto(`${RELAY}/?room=${room}&lang=en`);
// A CALL IT vote that opens before this phone has joined must not cover the nickname form.
await page.waitForFunction(() => ws && ws.readyState === 1);
await page.evaluate(() => on({ t: 'predict_open', player: 'E2E', options: ['a', 'b'], secs: 10 }));
assert.equal(await page.evaluate(() => $('predictSheet').classList.contains('open')), false, 'no vote sheet over the join form');
await page.fill('#name', 'Thumb');
await page.tap('.team.tail');
await page.waitForFunction(() => running === true, null, { timeout: 10000 });

const cdp = await context.newCDPSession(page);
const touch = (type, x, y) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x, y }] });
const box = async sel => { const b = await page.locator(sel).boundingBox(); return { x: b.x + b.width / 2, y: b.y + b.height / 2, w: b.width, h: b.height, left: b.x, top: b.y }; };
const pad = await box('#pad'), lanes = await box('#lanes');
const state = () => page.evaluate(() => ({ armed: !!armed, charge: !!charge, label: $('padlbl').textContent, hint: $('lanehint').textContent }));
async function charge(holdMs) { await touch('touchStart', pad.x, pad.y); await sleep(holdMs); await touch('touchEnd'); }
async function waitUnlocked() { await page.waitForFunction(() => lockUntil <= now() && !armed && !charge, null, { timeout: 4000 }); }
let checks = 0;
const ok = name => console.log(`  ok ${++checks} · ${name}`);

// 1. Let go in the green: the charge waits for a lane, and the lifting finger is not itself a drop.
await charge(800);
let s = await state();
assert.ok(s.armed, 'releasing in the green arms the charge');
assert.match(s.hint, /· 5s$/, `the countdown starts at 5 s, got "${s.hint}"`);
await sleep(400);
assert.equal(drops.length, 0, 'releasing the charge must not drop anything by itself');
ok('release arms the charge, shows 5 s, and drops nothing');

// 2. A tap on the right lane of the sky map drops there, exactly once.
await touch('touchStart', lanes.left + lanes.w * 0.85, lanes.y); await sleep(60); await touch('touchEnd');
await sleep(500);
assert.deepEqual(drops.map(d => d.lane), [2], 'one drop, in the right lane');
ok('a tap on the sky map drops once, in that lane');
await waitUnlocked();

// 3. Waiting past 5 s burns the charge: no drop, "TOO SLOW", and it really took about 5 s.
await charge(800);
const armedAt = Date.now();
await page.waitForFunction(() => !armed, null, { timeout: 7000 });
const waited = Date.now() - armedAt;
s = await state();
assert.ok(waited > 4700 && waited < 5600, `the pick window is 5 s, measured ${waited} ms`);
assert.match(s.label, /TOO SLOW/);
await sleep(300);
assert.equal(drops.length, 1, 'a burned charge sends nothing');
ok(`5 s with no lane burns the charge (${waited} ms)`);
await waitUnlocked();

// 4. A thumb resting on the pad past the green zone (a long press) burns as "too late", with no browser menu and no
//    text selection, and the page does not scroll.
const menus = await page.evaluate(() => { window.__menus = []; addEventListener('contextmenu', e => __menus.push(e.defaultPrevented)); return 0; });
await touch('touchStart', pad.x, pad.y); await sleep(1600); await touch('touchEnd');
s = await state();
const after = await page.evaluate(() => ({ menus: window.__menus, selected: String(getSelection()), scrollY }));
assert.ok(!s.armed, 'a charge held too long is not armed');
assert.ok(after.menus.every(prevented => prevented), `a long press must not open the context menu (${JSON.stringify(after.menus)})`);
assert.equal(after.selected, '', 'no text selected');
assert.equal(after.scrollY, 0, 'no scroll');
ok(`a long press burns as too late, no menu (${after.menus.length} contextmenu events, all blocked), no selection`);
await waitUnlocked();

// 5. A drag on the sky map while armed picks that lane and does not scroll the page.
await charge(800);
await sleep(300);
await touch('touchStart', lanes.x, lanes.y); await touch('touchMove', lanes.x, lanes.y - 120); await touch('touchEnd');
await sleep(400);
assert.equal(drops.at(-1).lane, 1, 'touching the middle of the sky drops in the centre lane');
assert.equal(await page.evaluate(() => scrollY), 0, 'no scroll from a drag on the sky');
ok('a drag on the sky picks its lane and does not scroll');
await waitUnlocked();

// 6. A tap on the left third of the pad picks the left lane.
await charge(800);
await sleep(300);
await touch('touchStart', pad.left + pad.w * 0.12, pad.y); await sleep(50); await touch('touchEnd');
await sleep(400);
assert.equal(drops.at(-1).lane, 0, 'the left third of the pad is the left lane');
ok('a tap on the left third of the pad drops left');
await waitUnlocked();

// 7. A second touch landing within 150 ms of arming (a bounce) is ignored; the charge stays armed.
await touch('touchStart', pad.x, pad.y); await sleep(800); await touch('touchEnd');
await touch('touchStart', pad.left + pad.w * 0.88, pad.y); await touch('touchEnd');
const bounced = drops.length;
s = await state();
await sleep(300);
assert.ok(s.armed, 'a bounce right after arming is not a lane pick');
assert.equal(drops.length, bounced);
ok('a bounce right after arming does not drop');
await page.evaluate(() => { armed = null; });
await waitUnlocked();

// 8. Too early burns; the end screen shows timing, read time and hits for the flight.
await charge(300);
s = await state();
assert.match(s.label, /TOO EARLY/);
ok('letting go too early burns');
await page.evaluate(() => on({ t: 'run_end', verdict: 'tail', player: 'E2E', crowd: [] }));
const end = await page.evaluate(() => ({ timing: $('eTiming').textContent, read: $('eRead').textContent, hits: $('eHits').textContent, shown: $('eSkill').style.display }));
assert.equal(end.shown, '', 'the skill row is shown');
assert.match(end.timing, /^±\d+ ms$/);
assert.match(end.read, /^\d+\.\d s$/);
assert.match(end.hits, /^0\/\d+$/);
ok(`the end screen shows timing ${end.timing}, read ${end.read}, hits ${end.hits}`);

assert.deepEqual(errors, [], 'no page errors');
console.log(`phone-touch: ${checks} checks passed, ${drops.length} drops`);
clearInterval(flying); game.close(); await browser.close();
