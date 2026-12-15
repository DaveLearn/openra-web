import { dotnet } from './_framework/dotnet.js';
import * as audio from './audio.js';
import * as page from './page.js';

const status = document.getElementById('status');
const params = new URLSearchParams(location.search);
const say = text => { status.textContent = text; console.log(text); };
// Lets the page draw its message before the engine keeps the thread busy
const breathe = () => new Promise(r => setTimeout(r, 30));
const fetchBytes = async url => {
  const r = await fetch(url);
  if (!r.ok) throw new Error(`${url}: ${r.status}`);
  return new Uint8Array(await r.arrayBuffer());
};

const GAME_ZIP_SHA1 = '44241f68e69db9511db82cf83c174737ccda300b';
async function gameFiles() {
  const store = await caches.open('red-alert');
  const saved = await store.match('/ra-quickinstall.zip');
  if (saved) return new Uint8Array(await saved.arrayBuffer());
  // For testing on this computer only: never published
  if (params.has('dev')) return fetchBytes('dev/ra-quickinstall.zip');

  say('');
  document.getElementById('install').hidden = false;
  const input = document.getElementById('file');
  for (;;) {
    await new Promise(r => input.addEventListener('change', r, { once: true }));
    const bytes = new Uint8Array(await input.files[0].arrayBuffer());
    const hash = [...new Uint8Array(await crypto.subtle.digest('SHA-1', bytes))].map(b => b.toString(16).padStart(2, '0')).join('');
    input.value = '';
    if (hash !== GAME_ZIP_SHA1) { say('That is not ra-quickinstall.zip, or it was damaged.'); continue; }
    await store.put('/ra-quickinstall.zip', new Response(bytes));
    document.getElementById('install').hidden = true;
    return bytes;
  }
}

try {
  const t0 = performance.now();
  const time = {};
  const mark = (name, from) => { time[name] = Math.round(performance.now() - from); };

  say('Loading…');
  const content = await gameFiles();
  let t = performance.now();
  const [runtime, engineFiles] = await Promise.all([dotnet.create(), fetchBytes('openra.zip')]);
  mark('download', t);
  runtime.setModuleImports('audio', audio);
  runtime.setModuleImports('page', page);
  await runtime.runMain();
  const game = (await runtime.getAssemblyExports('OpenRA.Web')).OpenRA.Web.Program;
  window.game = game;

  say('Unpacking…');
  await breathe();
  t = performance.now();
  game.AddEngineFiles(engineFiles);
  game.AddGameFiles(content);
  mark('unpack', t);

  say('Starting Red Alert…');
  page.sizeCanvas();
  await breathe();
  t = performance.now();
  game.Start(params.getAll('arg'));
  mark('start', t);
  page.startInput((...e) => game.Input(...e));
  for (const type of ['pointerdown', 'keydown']) addEventListener(type, () => audio.unlock(), { capture: true });
  status.hidden = true;

  // Frames a second, and milliseconds in each part of the game. F8 hides it.
  const meter = document.getElementById('meter');
  addEventListener('keydown', e => { if (e.code === 'F8') { meter.hidden = !meter.hidden; e.preventDefault(); e.stopPropagation(); } }, { capture: true });
  let last = 0, gap = 0, shown = performance.now(), count = 0;
  const measure = now => {
    if (last) gap = Math.max(gap, now - last);
    last = now;
    count++;
    const span = now - shown;
    if (span < 1000) return;
    if (!meter.hidden && !window.measuring) {
      const [ticks, tickMs, worst, draws, drawMs, things] = game.Speed();
      meter.textContent = `${(count * 1000 / span).toFixed(0)} fps, longest gap ${gap.toFixed(0)} ms\n` +
        `logic ${(tickMs / (ticks || 1)).toFixed(1)} ms x ${ticks} (worst ${worst.toFixed(0)})\ndraw ${(drawMs / (draws || 1)).toFixed(1)} ms x ${draws}\n` +
        `${things} units and objects, ${canvas.width}x${canvas.height}`;
    }
    shown = now; count = 0; gap = 0;
  };
  const canvas = document.getElementById('canvas');

  const speed = window.speed = { frames: 0, work: 0, worst: 0, time };
  const frame = now => {
    measure(now);
    const a = performance.now();
    if (!game.Frame(true)) { say('The game has ended. Reload to play again.'); status.hidden = false; return; }
    const ms = performance.now() - a;
    if (!speed.frames++) { mark('firstFrame', a); mark('total', t0); console.log(JSON.stringify(time)); }
    speed.work += ms;
    speed.worst = Math.max(speed.worst, ms);
    requestAnimationFrame(frame);
  };
  requestAnimationFrame(frame);
} catch (e) {
  console.error(e);
  status.hidden = false;
  say(`Something went wrong: ${e?.message ?? e}`);
}
