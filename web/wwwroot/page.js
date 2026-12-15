// The page's side of the game: canvas, cursors, clipboard and input.
const canvas = document.getElementById('canvas');

// Event numbers match WebWindow.InputType
const MOUSE_DOWN = 1, MOUSE_UP = 2, MOUSE_MOVE = 3, WHEEL = 4, KEY_DOWN = 5, KEY_UP = 6, TEXT = 7, FOCUS = 8, MODIFIERS = 9;

// SDL's key numbers, which OpenRA uses. This table is from Redline Wars
// (https://github.com/Randynamic/redlinewars), GPL-3.0-or-later.
const ScancodeMask = 1 << 30;
const keycodes = new Map([
	['Escape', 27],
	['Enter', 13],
	['NumpadEnter', 88 | ScancodeMask],
	['Backspace', 8],
	['Tab', 9],
	['Delete', 127],
	['CapsLock', 57 | ScancodeMask],
	['F1', 58 | ScancodeMask],
	['F2', 59 | ScancodeMask],
	['F3', 60 | ScancodeMask],
	['F4', 61 | ScancodeMask],
	['F5', 62 | ScancodeMask],
	['F6', 63 | ScancodeMask],
	['F7', 64 | ScancodeMask],
	['F8', 65 | ScancodeMask],
	['F9', 66 | ScancodeMask],
	['F10', 67 | ScancodeMask],
	['F11', 68 | ScancodeMask],
	['F12', 69 | ScancodeMask],
	['F13', 104 | ScancodeMask],
	['F14', 105 | ScancodeMask],
	['F15', 106 | ScancodeMask],
	['F16', 107 | ScancodeMask],
	['F17', 108 | ScancodeMask],
	['F18', 109 | ScancodeMask],
	['F19', 110 | ScancodeMask],
	['F20', 111 | ScancodeMask],
	['F21', 112 | ScancodeMask],
	['F22', 113 | ScancodeMask],
	['F23', 114 | ScancodeMask],
	['F24', 115 | ScancodeMask],
	['PrintScreen', 70 | ScancodeMask],
	['ScrollLock', 71 | ScancodeMask],
	['Pause', 72 | ScancodeMask],
	['Insert', 73 | ScancodeMask],
	['Home', 74 | ScancodeMask],
	['PageUp', 75 | ScancodeMask],
	['End', 77 | ScancodeMask],
	['PageDown', 78 | ScancodeMask],
	['ArrowRight', 79 | ScancodeMask],
	['ArrowLeft', 80 | ScancodeMask],
	['ArrowDown', 81 | ScancodeMask],
	['ArrowUp', 82 | ScancodeMask],
	['NumLock', 83 | ScancodeMask],
	['NumpadDivide', 84 | ScancodeMask],
	['NumpadMultiply', 85 | ScancodeMask],
	['NumpadSubtract', 86 | ScancodeMask],
	['NumpadAdd', 87 | ScancodeMask],
	['Numpad1', 89 | ScancodeMask],
	['Numpad2', 90 | ScancodeMask],
	['Numpad3', 91 | ScancodeMask],
	['Numpad4', 92 | ScancodeMask],
	['Numpad5', 93 | ScancodeMask],
	['Numpad6', 94 | ScancodeMask],
	['Numpad7', 95 | ScancodeMask],
	['Numpad8', 96 | ScancodeMask],
	['Numpad9', 97 | ScancodeMask],
	['Numpad0', 98 | ScancodeMask],
	['NumpadDecimal', 99 | ScancodeMask],
	['ContextMenu', 101 | ScancodeMask],
	['Power', 102 | ScancodeMask],
	['NumpadEqual', 103 | ScancodeMask],
	['ControlLeft', 224 | ScancodeMask],
	['ShiftLeft', 225 | ScancodeMask],
	['AltLeft', 226 | ScancodeMask],
	['MetaLeft', 227 | ScancodeMask],
	['ControlRight', 228 | ScancodeMask],
	['ShiftRight', 229 | ScancodeMask],
	['AltRight', 230 | ScancodeMask],
	['MetaRight', 231 | ScancodeMask],
	['MediaTrackNext', 258 | ScancodeMask],
	['MediaTrackPrevious', 259 | ScancodeMask],
	['MediaStop', 260 | ScancodeMask],
	['MediaPlayPause', 261 | ScancodeMask],
	['AudioVolumeMute', 262 | ScancodeMask],
	['BrowserSearch', 268 | ScancodeMask],
	['BrowserHome', 269 | ScancodeMask],
	['BrowserBack', 270 | ScancodeMask],
	['BrowserForward', 271 | ScancodeMask],
	['BrowserStop', 272 | ScancodeMask],
	['BrowserRefresh', 273 | ScancodeMask],
	['BrowserFavorites', 274 | ScancodeMask],
	['BrightnessDown', 275 | ScancodeMask],
	['BrightnessUp', 276 | ScancodeMask],
	['Eject', 281 | ScancodeMask],
	['Sleep', 282 | ScancodeMask]
]);
// Gives the canvas a pixel for each of the window's. True if that changed anything, which also clears it.
let ratio = 0;
export function sizeCanvas() {
  const scale = window.devicePixelRatio || 1;
  // A minimised window can have no size at all
  const width = Math.round(innerWidth * scale) || 1024, height = Math.round(innerHeight * scale) || 600;
  if (canvas.width === width && canvas.height === height && ratio === scale) return false;
  canvas.width = width;
  canvas.height = height;
  ratio = scale;
  return true;
}

export const canvasSize = () => [canvas.width, canvas.height, window.devicePixelRatio || 1];

const cursors = [null];
export function createCursor(width, height, view, hotX, hotY, scale) {
  const bgra = view.slice();
  const small = new OffscreenCanvas(width, height);
  const g = small.getContext('2d');
  const image = g.createImageData(width, height);
  for (let i = 0; i < bgra.length; i += 4) {
    const a = bgra[i + 3];
    // The engine's colours are multiplied by alpha already
    const k = a ? 255 / a : 0;
    image.data[i] = bgra[i + 2] * k;
    image.data[i + 1] = bgra[i + 1] * k;
    image.data[i + 2] = bgra[i] * k;
    image.data[i + 3] = a;
  }
  g.putImageData(image, 0, 0);
  const big = document.createElement('canvas');
  big.width = width * scale;
  big.height = height * scale;
  const b = big.getContext('2d');
  b.imageSmoothingEnabled = false;
  b.drawImage(small, 0, 0, big.width, big.height);
  cursors.push(`url(${big.toDataURL()}) ${hotX * scale} ${hotY * scale}, auto`);
  return cursors.length - 1;
}
export const deleteCursor = id => { cursors[id] = null; };
export const setCursor = id => { canvas.style.cursor = cursors[id] ?? 'none'; };

let clipboard = '';
export const getClipboard = () => clipboard;
export function setClipboard(text) {
  clipboard = text;
  navigator.clipboard?.writeText(text).catch(() => {});
}
let manage = () => {};
export const onManageContent = f => { manage = f; };
export const manageContent = () => manage();
export const openUrl = url => { window.open(url, '_blank', 'noopener'); };

export function startInput(send) {
  // Until the mouse moves, the game would take it to be in the corner and scroll the map there
  send(MOUSE_MOVE, canvas.width >> 1, canvas.height >> 1, 0, 0);
  let mods = 0;
  const modifiers = e => {
    const m = (e.shiftKey ? 1 : 0) | (e.altKey ? 2 : 0) | (e.ctrlKey ? 4 : 0) | (e.metaKey ? 8 : 0);
    if (m !== mods) send(MODIFIERS, mods = m, 0, 0, 0);
  };
  const place = e => {
    const r = canvas.getBoundingClientRect();
    return [Math.round((e.clientX - r.left) * canvas.width / r.width), Math.round((e.clientY - r.top) * canvas.height / r.height)];
  };
  // Left, middle, right, as OpenRA numbers them
  const BUTTONS = [1, 4, 2];
  const button = (e, type) => {
    modifiers(e);
    if (e.button > 2) send(type === MOUSE_DOWN ? KEY_DOWN : KEY_UP, (280 + e.button) | ScancodeMask, 0, 63, 0);
    else send(type, BUTTONS[e.button], ...place(e), 0);
  };

  canvas.addEventListener('pointerdown', e => {
    canvas.focus({ preventScroll: true });
    canvas.setPointerCapture(e.pointerId);
    button(e, MOUSE_DOWN);
    e.preventDefault();
  });
  // A second button pressed while one is held arrives as a move
  let held = 0;
  canvas.addEventListener('mousedown', e => { if (held && e.button !== first) button(e, MOUSE_DOWN); else first = e.button; held = e.buttons; });
  canvas.addEventListener('mouseup', e => { if (e.buttons) button(e, MOUSE_UP); held = e.buttons; });
  let first = 0;
  canvas.addEventListener('pointerup', e => { button(e, MOUSE_UP); e.preventDefault(); });
  canvas.addEventListener('pointermove', e => { modifiers(e); send(MOUSE_MOVE, ...place(e), 0, 0); });
  canvas.addEventListener('contextmenu', e => e.preventDefault());
  canvas.addEventListener('wheel', e => {
    modifiers(e);
    if (e.deltaY) send(WHEEL, ...place(e), -Math.sign(e.deltaY), 0);
    e.preventDefault();
  }, { passive: false });

  const key = (e, type) => {
    if (e.target instanceof HTMLInputElement || e.target instanceof HTMLButtonElement) return;
    modifiers(e);
    const one = [...e.key].length === 1 ? e.key : '';
    const code = one ? one.toLowerCase().codePointAt(0) : keycodes.get(e.code);
    if (code) send(type, code, e.repeat ? 1 : 0, one ? one.codePointAt(0) : 0, 0);
    if (type === KEY_DOWN && one && !e.ctrlKey && !e.metaKey && !e.isComposing) send(TEXT, one.codePointAt(0), 0, 0, 0);
    // Leave reload, full screen, developer tools and the clipboard to the browser
    if (!['F5', 'F11', 'F12'].includes(e.code) && !(e.ctrlKey && 'rcvx'.includes(one.toLowerCase() || '-'))) e.preventDefault();
  };
  addEventListener('keydown', e => key(e, KEY_DOWN));
  addEventListener('keyup', e => key(e, KEY_UP));
  addEventListener('paste', e => { clipboard = e.clipboardData?.getData('text/plain') ?? ''; });
  addEventListener('focus', () => send(FOCUS, 1, 0, 0, 0));
  addEventListener('blur', () => { send(FOCUS, 0, 0, 0, 0); send(MODIFIERS, mods = 0, 0, 0, 0); });
}
