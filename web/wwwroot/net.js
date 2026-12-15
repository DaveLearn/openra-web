// Peer-to-peer multiplayer: carries the engine's byte streams over WebRTC.
//
// The host's own game is the server. Each guest has one reliable, ordered
// channel to the host. Binary messages are the stream; text messages are JSON:
//
//   guest: {t:'hi'}            are you there? Repeated until the host answers with its state:
//                              whatever is sent before the other side has made its channels is lost
//          {t:'open', n}       let me into your lobby, as session n
//   host:  {t:'ok', n}         the stream for session n starts here
//          {t:'no', n, state}  there is no lobby open (state as below)
//   both:  {t:'end', n}        session n is over
//   host:  {t:'state', state, music}  0 no game, 1 lobby open, 2 match running; whether it has music to share
//
// On the files channel a guest asks for 'zip' (the original game's files) or
// 'music', one at a time, and gets {size} and then the bytes.
//
// Sessions let players stay connected from one match to the next: anything
// still on its way from the last one is dropped.
//
// The invite link and WebRTC setup come from qz-web, armagetron-web and
// notblood-web (https://github.com/DaveLearn).

const APP = 'DaveLearn/openra-web';
const STREAM = 1000, FILES = 1001;     // negotiated channel numbers
const CHUNK = 64 * 1024;               // what every browser accepts in one message
const QUEUED = 2 * 1024 * 1024;
const MATCH_SPEED = 400 * 1024;        // bytes a second, for all guests together, while a match is running

let game;                              // the engine's exports, once it has started
const peers = new Map();               // number -> {id, stream, n, ready}; a guest knows only the host, 0
let nextPeer = 1;
let on = { log: () => {}, state: () => {}, lost: () => {}, guests: () => {}, file: () => null, hasMusic: () => false };

export const setup = handlers => { on = { ...on, ...handlers }; };
export const channelStates = () => [...peers.values()].map(p => `${p.id}: stream ${p.stream.readyState}, files ${p.files.readyState} ${p.files.bufferedAmount}`).join('; ');
export const setGame = g => { game = g; };
export const guestCount = () => [...peers.keys()].filter(id => id > 0).length;

function newCode() {
  const abc = '23456789abcdefghjkmnpqrstuvwxyz';
  const r = crypto.getRandomValues(new Uint8Array(12));
  return [0, 4, 8].map(i => Array.from(r.slice(i, i + 4), b => abc[b % abc.length]).join('')).join('-');
}

// Trystero passes the connection details over public Nostr relays or
// BitTorrent trackers, encrypted with the room code.
async function joinRoom(code, { via, lan }) {
  const trystero = await import('./vendor/trystero-0.27.0.mjs');
  const config = { appId: APP, password: code };
  if (lan) config.rtcConfig = { iceServers: [] };
  const room = trystero[via === 'torrent' ? 'torrent' : 'nostr'].joinRoom(config, code);
  room.onError(e => on.log(`${e.code || ''} ${e.message || e}`));
  return room;
}

function channels(room, peerId) {
  const pc = room.getPeers()[peerId]?.connection;
  if (!pc) return null;
  const open = (name, id) => {
    const c = pc.createDataChannel(name, { negotiated: true, id, ordered: true });
    c.binaryType = 'arraybuffer';
    return c;
  };
  return { pc, stream: open('stream', STREAM), files: open('files', FILES) };
}

// The other side's first message can arrive just before our end of the channel
// counts as open: until it does, keep what we have to say, in order.
const unsent = new WeakMap();
function put(channel, data) {
  if (channel.readyState === 'open' && !unsent.has(channel)) { channel.send(data); return; }
  if (channel.readyState !== 'connecting' && !unsent.has(channel)) return;
  if (unsent.has(channel)) { unsent.get(channel).push(data); return; }
  unsent.set(channel, [data]);
  opened(channel).then(() => { const waiting = unsent.get(channel); unsent.delete(channel); for (const d of waiting) channel.send(d); });
}
const say = (peer, m) => put(peer.stream, JSON.stringify(m));
const opened = c => new Promise(ok => { if (c.readyState === 'open') ok(); else c.addEventListener('open', ok, { once: true }); });

// What the engine calls
export function sendToPeer(id, view) {
  const peer = peers.get(id);
  if (!peer?.ready) return;
  const data = view.slice();
  for (let at = 0; at < data.length; at += CHUNK) put(peer.stream, data.subarray(at, at + CHUNK));
}
export function startSession() {
  const host = peers.get(0);
  if (!host) { setTimeout(() => game.PeerLeft(0)); return; }
  host.ready = false;
  say(host, { t: 'open', n: ++host.n });
}
export function endSession(id) {
  const peer = peers.get(id);
  if (!peer) return;
  peer.ready = false;
  say(peer, { t: 'end', n: peer.n });
}

let sending = 0;
async function sendFile(channel, name) {
  const zip = await on.file(name);
  await opened(channel);
  channel.send(JSON.stringify({ size: zip ? zip.length : 0 }));
  if (!zip) return;
  sending++;
  try { await sendAll(channel, zip); } finally { sending--; }
}
async function sendAll(channel, zip) {
  channel.bufferedAmountLowThreshold = QUEUED / 2;
  for (let at = 0; at < zip.length && channel.readyState === 'open'; at += CHUNK) {
    if (channel.bufferedAmount > QUEUED) await new Promise(ok => {
      for (const e of ['bufferedamountlow', 'close']) channel.addEventListener(e, ok, { once: true });
    });
    // Everyone's orders go the same way: don't make a match wait behind a file
    if (state === 2) await new Promise(ok => setTimeout(ok, 1000 * CHUNK * sending / MATCH_SPEED));
    if (channel.readyState === 'open') channel.send(zip.subarray(at, at + CHUNK));
  }
}

let state = 0;
export function setState(now) {
  state = now;
  tellState();
}
const stateNow = () => ({ t: 'state', state, music: on.hasMusic() });
export function tellState() {
  for (const peer of peers.values()) say(peer, stateNow());
}

// Host: opens the room guests come to. Resolves to the invite's parameters.
export async function host(options) {
  const code = newCode();
  const room = await joinRoom(code, options);
  const self = await room.getSelf();
  const numbers = new Map();
  const left = peerId => {
    const id = numbers.get(peerId);
    if (id === undefined) return;
    numbers.delete(peerId);
    peers.delete(id);
    game.PeerLeft(id);
    on.log(`player ${id} left`);
    on.guests();
  };
  room.onPeerJoin(({ peerId }) => {
    const c = channels(room, peerId);
    if (!c) { on.log(`no direct connection to ${peerId.slice(0, 6)}`); return; }
    const id = nextPeer++;
    const peer = { id, stream: c.stream, files: c.files, n: 0, ready: false };
    numbers.set(peerId, id);
    peers.set(id, peer);
    c.stream.addEventListener('message', ({ data }) => {
      if (typeof data !== 'string') { if (peer.ready) game.PeerData(id, new Uint8Array(data)); return; }
      const m = JSON.parse(data);
      if (m.t === 'hi') say(peer, stateNow());
      else if (m.t === 'open') {
        peer.n = m.n;
        // The engine starts sending at once, so say so first
        if (state !== 1) { say(peer, { t: 'no', n: m.n, state }); return; }
        say(peer, { t: 'ok', n: m.n });
        peer.ready = true;
        if (!game.PeerJoined(id)) endSession(id);
      } else if (m.t === 'end' && m.n === peer.n) { peer.ready = false; game.PeerLeft(id); }
    });
    c.files.addEventListener('message', ({ data }) => { if (data === 'zip' || data === 'music') sendFile(c.files, data).catch(e => on.log(e)); });
    c.stream.addEventListener('close', () => left(peerId));
    opened(c.stream).then(() => { say(peer, stateNow()); on.log(`player ${id} connected`); on.guests(); });
  });
  room.onPeerLeave(({ peerId }) => left(peerId));
  return { join: code, h: self.peerId };
}

// Guest: resolves once connected to the host.
export async function connect(code, hostId, options) {
  const room = await joinRoom(code, options);
  return new Promise(resolve => {
    room.onPeerJoin(({ peerId }) => {
      if (peerId !== hostId) return;      // another guest
      const c = channels(room, peerId);
      if (!c) { on.log('could not connect directly to the host'); return; }
      const peer = { id: 0, stream: c.stream, files: c.files, n: 0, ready: false };
      peers.set(0, peer);
      c.stream.addEventListener('message', ({ data }) => {
        if (typeof data !== 'string') { if (peer.ready) game.PeerData(0, new Uint8Array(data)); return; }
        const m = JSON.parse(data);
        if (m.t === 'state') on.state(state = m.state, m.music);
        else if (m.n !== peer.n) return;
        else if (m.t === 'ok') peer.ready = true;
        else if (m.t === 'no' || m.t === 'end') { peer.ready = false; game.PeerLeft(0); if (m.t === 'no') on.state(state = m.state); }
      });
      const gone = () => { if (!peers.delete(0)) return; game?.PeerLeft(0); on.lost(); };
      c.stream.addEventListener('close', gone);
      // Otherwise the host only notices after a timeout
      addEventListener('pagehide', () => { c.stream.close(); c.pc.close(); });
      const answered = new Promise(ok => c.stream.addEventListener('message', ok, { once: true }));
      const hello = setInterval(() => say(peer, { t: 'hi' }), 200);
      answered.then(() => clearInterval(hello));
      Promise.all([answered, opened(c.files)]).then(() => resolve({
        // Files from the host: one at a time
        file: (name, progress = () => {}) => new Promise((ok, fail) => {
          let bytes, at = 0;
          const done = new AbortController(), { signal } = done;
          signal.addEventListener('abort', () => fail(new Error('The host left.')));   // does nothing if it went well
          c.files.addEventListener('close', () => done.abort(), { signal });
          c.files.addEventListener('message', ({ data }) => {
            if (typeof data === 'string') { const { size } = JSON.parse(data); if (!size) { fail(new Error("The host can't send the files.")); done.abort(); return; } bytes = new Uint8Array(size); return; }
            bytes.set(new Uint8Array(data), at);
            at += data.byteLength;
            progress(at / bytes.length);
            if (at === bytes.length) { ok(bytes); done.abort(); }
          }, { signal });
          c.files.send(name);
        }),
      }));
    });
  });
}
