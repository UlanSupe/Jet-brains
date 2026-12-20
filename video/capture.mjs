// Crisp page captures for the video: drives Remotion's headless Chrome over the DevTools protocol.
//   node capture.mjs <url> <out.png> [width] [height] [scale] [waitMs]
import { spawn } from 'node:child_process';
import { writeFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';

const [url, out, w = '1920', h = '1080', scale = '1', wait = '3000'] = process.argv.slice(2);
const root = join(import.meta.dirname, 'node_modules/.remotion/chrome-headless-shell');
const ver = readdirSync(root)[0];
const exe = join(root, ver, 'win64/chrome-headless-shell-win64/chrome-headless-shell.exe');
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
  ws.onmessage = e => { const m = JSON.parse(e.data); pending.get(m.id)?.(m.result); pending.delete(m.id); };
  const send = (method, params = {}) => new Promise(r => { pending.set(++id, r); ws.send(JSON.stringify({ id, method, params })); });

  await send('Emulation.setDeviceMetricsOverride', { width: +w, height: +h, deviceScaleFactor: +scale, mobile: +w < 600 });
  // TRANSPARENT=1 keeps the page's own transparency (the stream overlay), to composite it over footage.
  if (process.env.TRANSPARENT) await send('Emulation.setDefaultBackgroundColorOverride', { color: { r: 0, g: 0, b: 0, a: 0 } });
  await send('Page.enable');
  await send('Page.navigate', { url });
  await sleep(+wait);
  const shot = await send('Page.captureScreenshot', { format: 'png' });
  writeFileSync(out, Buffer.from(shot.data, 'base64'));
  console.log('saved', out);
  ws.close();
} finally {
  chrome.kill();
}
