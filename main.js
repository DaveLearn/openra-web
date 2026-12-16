import { dotnet } from './_framework/dotnet.js';
import * as audio from './audio.js?v=056ba4d0';
import * as page from './page.js?v=056ba4d0';
import * as net from './net.js?v=056ba4d0';
import * as disc from './disc.js?v=056ba4d0';
import * as loading from './loading.js?v=056ba4d0';

const $ = id => document.getElementById(id);
const params = new URLSearchParams(location.search);
const joining = params.get('join');
const canvas = $('canvas');
const say = (text, busy) => { loading.say(text, busy); if (text && !text.endsWith('%')) console.log(text); };
const fetchBytes = async url => {
  const r = await fetch(url);
  if (!r.ok) throw new Error(`${url}: ${r.status}`);
  return new Uint8Array(await r.arrayBuffer());
};
const fetchCounted = async url => {
  const r = await fetch(url);
  if (!r.ok) throw new Error(`${url}: ${r.status}`);
  return loading.counted(r);
};
// Bytes to download for each game, filled in by pack.py
const SIZES = { ra: 67831507, cnc: 77422296, d2k: 72092683 };

// ---- Which game ----

// `zip` is what OpenRA itself downloads for each game, `sha1` its checksum there, `folder` where OpenRA unpacks it.
const GAMES = {
  ra: {
    name: 'Red Alert', engine: 'openra-ra.zip?v=056ba4d0', folder: 'ra/v2',
    zip: 'ra-quickinstall.zip', size: '13.5 MB', sha1: '44241f68e69db9511db82cf83c174737ccda300b',
    mirrors: ['openra.0x47.net/', 'openra.ppmsite.com/', 'openra.baxxster.no/openra/', 'republic.community/hosted/files/command-and-conquer/openra/'],
    about: 'The game has been free since 2008, and this is the file OpenRA itself installs.',
    disc: 'the Red Alert Allied or Soviet disc', unpack: ' and unpack it: the one you need is the .iso inside',
  },
  cnc: {
    name: 'Tiberian Dawn', engine: 'openra-cnc.zip?v=056ba4d0', folder: 'cnc',
    zip: 'cnc-packages.zip', size: '7.9 MB', sha1: '72f337464963fa37d3688eb03e80eefd33669a3d',
    mirrors: ['openra.0x47.net/', 'openra.ppmsite.com/', 'openra.baxxster.no/openra/', 'republic.community/hosted/files/command-and-conquer/openra/'],
    about: 'The game has been free since 2007, and this is the file OpenRA itself installs.',
    disc: 'the Tiberian Dawn GDI or Nod disc',
  },
  d2k: {
    name: 'Dune 2000', engine: 'openra-d2k.zip?v=056ba4d0', folder: 'd2k',
    zip: 'd2k-quickinstall-v3.zip', size: '13.3 MB', sha1: '7bcaa55408a5e6995b43a0d02862c4e8574cf861',
    mirrors: ['openra.0x47.net/', 'openra.ppmsite.com/', 'openra.baxxster.no/openra/d2k-v3/'],
    about: 'This is the file OpenRA itself installs.',
  },
};

// ?game= says which. Invites from before there was a choice are all for Red Alert.
async function chooseGame() {
  const asked = params.get('game');
  if (Object.hasOwn(GAMES, asked)) return asked;
  if (joining || params.has('dev')) return 'ra';
  say('');
  $('choose').hidden = false;
  return new Promise(r => $('choose').addEventListener('click', e => {
    const id = e.target.closest('[data-game]')?.dataset.game;
    if (!id) return;
    $('choose').hidden = true;
    params.set('game', id);
    history.replaceState(null, '', `?${params}`);
    r(id);
  }));
}

// ---- The original game's files ----

let gameId, chosen, zip;
const openStore = () => caches.open(gameId === 'ra' ? 'red-alert' : `openra-${gameId}`);
const isRightZip = async bytes => [...new Uint8Array(await crypto.subtle.digest('SHA-1', bytes))].map(b => b.toString(16).padStart(2, '0')).join('') === chosen.sha1;

async function gameFiles(fromHost) {
  const store = await openStore();
  const saved = await store.match('/' + chosen.zip);
  if (saved) return zip = new Uint8Array(await saved.arrayBuffer());
  let bytes;
  if (params.has('dev')) bytes = await fetchBytes('dev/' + chosen.zip);   // this computer only: never published
  else if (fromHost) {
    const { file: ask } = await fromHost;
    bytes = await ask('zip', p => say(`Getting ${chosen.name}'s files from the host… ${Math.round(p * 100)}%`));
    if (!await isRightZip(bytes)) throw new Error("The files from the host were damaged. Reload to try again.");
  } else {
    say('');
    // OpenRA's mirrors are run by volunteers: share the load. The link has to open in a
    // new tab: in Firefox, following it here would cancel the engine's own download.
    $('mirror').href = `https://${chosen.mirrors[Math.floor(Math.random() * chosen.mirrors.length)]}${chosen.zip}`;
    $('install').hidden = false;
    for (;;) {
      const file = await new Promise(r => {
        $('file').onchange = () => r($('file').files[0]);
        $('install').ondragover = e => { e.preventDefault(); $('install').classList.add('over'); };
        $('install').ondragleave = () => $('install').classList.remove('over');
        $('install').ondrop = e => { e.preventDefault(); $('install').classList.remove('over'); if (e.dataTransfer.files[0]) r(e.dataTransfer.files[0]); };
      });
      bytes = new Uint8Array(await file.arrayBuffer());
      $('file').value = '';
      if (await isRightZip(bytes)) break;
      $('wrong').hidden = false;
    }
    $('install').hidden = true;
  }
  if (!params.has('dev')) await store.put('/' + chosen.zip, new Response(bytes));
  return zip = bytes;
}

// ---- Music: on the original discs only, so optional ----

let hasMusic = false, gettingMusic = false, hostHasMusic = false;

async function savedMusic() {
  const saved = await (await openStore()).match('/scores.mix');
  return saved ? new Uint8Array(await saved.arrayBuffer()) : null;
}
async function addMusic(bytes) {
  game.AddMusic(bytes, chosen.folder);
  hasMusic = true;
  await (await openStore()).put('/scores.mix', new Response(bytes)).catch(e => console.log('The music was not kept:', e.message));
  net.tellState();
}

// Guest: get it from the host while playing
async function musicFromHost() {
  if (!hostHasMusic || hasMusic || gettingMusic || !game || !chosen.disc) return;
  gettingMusic = true;
  try { await addMusic(await (await fromHost).file('music')); console.log('Got the music from the host'); } catch (e) { console.log('No music from the host:', e.message); }
  gettingMusic = false;
}

// Anyone: from a disc image, through Manage Content in the main menu
function askForMusic() {
  $('discName').textContent = chosen.disc;
  $('unpack').textContent = chosen.unpack ?? '';
  $('musicStatus').textContent = hasMusic ? 'The music is installed.' : '';
  $('music').hidden = false;
}
async function readDisc(file) {
  if (!file) return;
  $('musicStatus').textContent = 'Looking for the music…';
  try {
    if (!hasMusic) await addMusic(await disc.music(file, game.FindInMix));
    $('musicStatus').textContent = 'The music is installed. It plays from the next match.';
  } catch (e) { $('musicStatus').textContent = e.message; }
  $('disc').value = '';
}
$('disc').onchange = () => readDisc($('disc').files[0]);
$('music').ondragover = e => { e.preventDefault(); $('music').classList.add('over'); };
$('music').ondragleave = () => $('music').classList.remove('over');
$('music').ondrop = e => { e.preventDefault(); $('music').classList.remove('over'); readDisc(e.dataTransfer.files[0]); };
$('musicClose').onclick = () => { $('music').hidden = true; canvas.focus(); };

// ---- Settings, kept between visits ----

const SETTINGS = 'openra-settings';
let savedSettings = localStorage.getItem(SETTINGS) ?? '';

// Someone following an invite has no use for the game's first-run screen: ask only for a name
async function askName() {
  say('');
  $('welcome').hidden = false;
  $('name').focus();
  await new Promise(r => $('welcome').addEventListener('submit', e => { e.preventDefault(); r(); }, { once: true }));
  $('welcome').hidden = true;
  const name = $('name').value.replace(/[^\p{L}\p{N} _.'-]/gu, '').trim().slice(0, 16) || 'Commander';
  savedSettings = `Player:\n\tName: ${name}\nGame:\n\tIntroductionPromptVersion: 2\n`;
  localStorage.setItem(SETTINGS, savedSettings);
}

// ---- Multiplayer ----

const options = { via: params.get('via'), lan: params.has('lan') };
let game, invite, opening, hostState = 0, joinedOnce = false;

async function showInvite() {
  opening ??= net.host(options).then(i => {
    const url = new URL(location.pathname, location.href);
    url.searchParams.set('game', gameId);
    for (const [k, v] of Object.entries(i)) url.searchParams.set(k, v);
    if (options.via) url.searchParams.set('via', options.via);
    if (options.lan) url.searchParams.set('lan', '1');
    invite = url.href;
  });
  $('link').value = 'Making the invite link…';
  $('invite').hidden = false;
  $('local').hidden = !['localhost', '127.0.0.1'].includes(location.hostname);
  try { await opening; $('link').value = invite; } catch (e) { opening = undefined; $('link').value = `No invite link: ${e.message ?? e}`; }
}
$('copy').addEventListener('click', async () => {
  if (!invite) return;
  try { await navigator.clipboard.writeText(invite); } catch { $('link').select(); document.execCommand('copy'); }
  $('copy').textContent = 'Copied';
  setTimeout(() => { $('copy').textContent = 'Copy'; canvas.focus(); }, 1500);
});

// Host: follow what the game is doing
let hosting = 0;
function watchHosting() {
  const now = game.Hosting();
  if (now === hosting) return;
  hosting = now;
  net.setState(now);
  if (now === 1) showInvite(); else $('invite').hidden = true;
}

// Guest: go to the lobby by itself the first time, with a button after that
function hostChanged() {
  if (!game || !joining) return;
  const there = hostState === 1;
  if (there && !joinedOnce) { joinedOnce = true; if (game.JoinHost()) { notice(''); return; } }
  if (there) notice('The host has a lobby open.', 'Join', () => { if (game.JoinHost()) notice(''); else notice('Leave your current game first, then press Join.', 'Join', hostChangedAgain); });
  else notice(hostState === 2 && !joinedOnce ? 'The match has already started. You can join when the host opens the next lobby.' : !joinedOnce ? 'Waiting for the host to open a lobby…' : '');
}
const hostChangedAgain = () => { if (game.JoinHost()) notice(''); };

function notice(text, label, action) {
  $('notice').hidden = !text;
  $('noticeText').textContent = text;
  $('noticeButton').hidden = !label;
  $('noticeButton').textContent = label ?? '';
  $('noticeButton').onclick = () => { action(); canvas.focus(); };
}

net.setup({
  log: text => console.log('[net]', text),
  file: name => name === 'zip' ? zip : savedMusic(),
  hasMusic: () => hasMusic,
  state: (now, music) => { hostState = now; hostChanged(); hostHasMusic = !!music; musicFromHost(); },
  lost: () => { hostState = 0; notice('Lost the connection to the host.', 'Join again', () => location.reload()); },
  // Looking for the host goes on by itself; the button is for the impatient
  status: text => notice(text, 'Try again', () => fromHost.retry()),
});

// ---- Start, then run ----

let fromHost;
const speed = window.speed = { frames: 0, work: 0, worst: 0, time: {} };
try {
  const t0 = performance.now();
  const mark = (name, from) => { speed.time[name] = Math.round(performance.now() - from); };
  // Its scripts have to be loaded the usual way, and are small
  const runtimeReady = dotnet.withResourceLoader((type, name, url) => (type === 'dotnetjs' || type === 'manifest' || name.endsWith('.js') ? undefined : fetchCounted(url))).create();
  runtimeReady.catch(() => {});    // reported when it is waited for
  gameId = await chooseGame();
  chosen = GAMES[gameId];
  loading.theme(gameId);
  loading.expect(SIZES[gameId]);
  document.title = `OpenRA: ${chosen.name}`;
  for (const e of document.querySelectorAll('.game')) e.textContent = chosen.name;
  for (const e of document.querySelectorAll('.zip')) e.textContent = chosen.zip;
  for (const e of document.querySelectorAll('.logo')) e.src = `logo-${gameId}.png`;
  $('size').textContent = chosen.size;
  $('aboutFiles').textContent = chosen.about;
  say('Loading…');

  const engineFiles = fetchCounted(chosen.engine).then(async r => new Uint8Array(await r.arrayBuffer()));
  engineFiles.catch(() => {});
  const host = fromHost = joining ? net.connect(joining, options) : null;
  if (joining && !savedSettings) await askName();
  say(joining ? 'Waiting for the host…' : 'Loading…');
  const content = await gameFiles(host);
  say('Loading…');
  const runtime = await runtimeReady;
  mark('download', t0);
  runtime.setModuleImports('audio', audio);
  runtime.setModuleImports('page', page);
  runtime.setModuleImports('net', net);
  await runtime.runMain();
  const exports = (await runtime.getAssemblyExports('OpenRA.Web')).OpenRA.Web.Program;

  // How long the rest took last time is the best guess for this time
  const before = JSON.parse(localStorage.getItem('openra-loading') ?? '{}')[gameId] ?? { unpack: 800, start: 6000 };
  say('Unpacking…');
  await loading.glide(.78, before.unpack);
  let t = performance.now();
  exports.AddEngineFiles(await engineFiles);
  exports.AddGameFiles(content, chosen.folder);
  const music = chosen.disc && await savedMusic();
  if (music) { exports.AddMusic(music, chosen.folder); hasMusic = true; }
  page.onManageContent(askForMusic);
  if (savedSettings) exports.WriteSettings(savedSettings);
  mark('unpack', t);

  say(`Starting ${chosen.name}…`);
  page.sizeCanvas();
  await loading.glide(.98, before.start * 1.1);
  t = performance.now();
  exports.Start(gameId, !!chosen.disc, params.getAll('arg'));
  mark('start', t);
  localStorage.setItem('openra-loading', JSON.stringify({ ...JSON.parse(localStorage.getItem('openra-loading') ?? '{}'), [gameId]: { unpack: speed.time.unpack, start: speed.time.start } }));
  game = window.game = exports;
  sessionStorage.removeItem('openra-retried');
  net.setGame(game);
  page.startInput((...e) => game.Input(...e));
  for (const type of ['pointerdown', 'keydown']) addEventListener(type, () => audio.unlock(), { capture: true });
  say('');
  $('about').hidden = true;
  if (joining) {
    host.then(() => { hostChanged(); musicFromHost(); });
  }

  // Frames a second, and milliseconds in each part of the game. F8 shows or hides it.
  const meter = $('meter');
  meter.hidden = localStorage.getItem('openra-meter') !== 'on';
  addEventListener('keydown', e => {
    if (e.code !== 'F8') return;
    meter.hidden = !meter.hidden;
    localStorage.setItem('openra-meter', meter.hidden ? 'off' : 'on');
    e.preventDefault();
    e.stopPropagation();
  }, { capture: true });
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

  let ended = false, lastStep = performance.now();
  const step = visible => {
    if (ended) return false;
    const a = performance.now();
    lastStep = a;
    try {
      if (visible && page.sizeCanvas()) game.Resized();
      if (!game.Frame(visible)) { ended = true; say('The game has ended. Reload to play again.', false); return false; }
    } catch (e) {
      ended = true;
      console.error(e);
      say(`The game crashed: ${e?.message ?? e}\nReload to start again.`, false);
      return false;
    }
    const ms = performance.now() - a;
    speed.work += ms;
    speed.worst = Math.max(speed.worst, ms);
    return true;
  };
  const frame = now => {
    measure(now);
    if (!step(true)) return;
    if (!speed.frames++) { mark('total', t0); console.log(JSON.stringify(speed.time)); }
    requestAnimationFrame(frame);
  };
  requestAnimationFrame(frame);

  // Browsers stop drawing a page nobody can see, but the others are still playing:
  // a worker's timer keeps the game going.
  const beat = new Worker(URL.createObjectURL(new Blob(['setInterval(() => postMessage(0), 20)'])));
  beat.onmessage = () => { if (document.hidden || performance.now() - lastStep > 150) step(false); };

  setInterval(() => {
    if (ended) return;
    watchHosting();
    const now = game.ReadSettings();
    if (now && now !== savedSettings) localStorage.setItem(SETTINGS, savedSettings = now);
  }, 500);
} catch (e) {
  console.error(e);
  // What has been installed is kept, so starting again usually does it: try that once
  if (!game && !sessionStorage.getItem('openra-retried')) {
    sessionStorage.setItem('openra-retried', '1');
    say('Loading was interrupted. Trying again…');
    setTimeout(() => location.reload(), 1000);
  } else say(`Something went wrong: ${e?.message ?? e}\nReload the page to try again.`, false);
}
