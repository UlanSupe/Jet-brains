// Phone footage that lines up frame by frame with the booth recording: loads the phone page in replay mode, feeds it
// a flight logged by tools/phone-recorder.mjs, and for every recorded booth frame seeks the phone to that frame's
// flight time (clock.txt from the game's -record) and saves a screenshot.
//   node phone-capture.mjs <phone.json> <clock.txt> <outDir> [pageUrl]
import { spawn } from 'node:child_process';
import { readFileSync, writeFileSync, readdirSync, mkdirSync } from 'node:fs';
import { join } from 'node:path';

const [logPath, clockPath, outDir, page = 'http://localhost:5080/?room=VIDEO&replay=1'] = process.argv.slice(2);
const data = JSON.parse(readFileSync(logPath, 'utf8'));
const clock = readFileSync(clockPath, 'utf8').trim().split('\n').map(Number);
mkdirSync(outDir, { recursive: true });

// Each booth frame's flight time: before take-off the pre-flight state; on the results screen, time keeps running.
const lastRun = clock.reduce((a, c) => (c >= 0 ? c : a), 0);
const firstResults = clock.findIndex(c => c === -2);
const times = clock.map((c, i) => (c >= 0 ? c : c === -1 || firstResults < 0 ? -1 : lastRun + (i - firstResults) / 30));

const root = join(import.meta.dirname, 'node_modules/.remotion/chrome-headless-shell');
const exe = join(root, readdirSync(root)[0], 'win64/chrome-headless-shell-win64/chrome-headless-shell.exe');
const port = 9300 + Math.floor(Math.random() * 500);
const chrome = spawn(exe, [`--remote-debugging-port=${port}`, '--hide-scrollbars', '--disable-gpu', 'about:blank'], { stdio: 'ignore' });
const sleep = ms => new Promise(r => setTimeout(r, ms));

try {
  let target;
  for (let i = 0; i < 50 && !target; i++) {
    await sleep(200);
    target = await fetch(`http://127.0.0.1:${port}/json/new?about:blank`, { method: 'PUT' }).then(r => r.json()).catch(() => null);
  }
  const ws = new WebSocket(target.webSocketDebuggerUrl);
  await new Promise(r => (ws.onopen = r));
  let id = 0;
  const pending = new Map();
  ws.onmessage = e => { const m = JSON.parse(e.data); pending.get(m.id)?.(m); pending.delete(m.id); };
  const send = (method, params = {}) => new Promise(r => { pending.set(++id, r); ws.send(JSON.stringify({ id, method, params })); });
  const run = async expr => {
    const r = await send('Runtime.evaluate', { expression: expr, awaitPromise: true });
    if (r.result?.exceptionDetails) throw new Error(JSON.stringify(r.result.exceptionDetails).slice(0, 400));
  };

  await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 2, mobile: true });
  await send('Page.enable');
  await send('Page.navigate', { url: page });
  await sleep(2500);
  await run(`__load(${JSON.stringify(data)})`);
  for (let f = 0; f < times.length; f++) {
    await run(`__seek(${times[f]})`);
    const shot = await send('Page.captureScreenshot', { format: 'jpeg', quality: 90 });
    writeFileSync(join(outDir, `${String(f).padStart(5, '0')}.jpg`), Buffer.from(shot.result.data, 'base64'));
    if (f % 300 === 0) console.log('frame', f, 'of', times.length, 'rt', times[f].toFixed(2));
  }
  ws.close();
} finally {
  chrome.kill();
}
