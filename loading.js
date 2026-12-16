// What the loading screen shows; loading.css makes it move.
const $ = id => document.getElementById(id);
const cover = document.querySelector('#progress i');
const fill = part => { cover.style.transform = `scaleX(${1 - part})`; };

// Red Alert's and Dune 2000's lines are OpenRA's own
const TIPS = {
  ra: ['Charging capacitors…', 'Reticulating splines…', 'Building bridges…', 'Compiling EVA…', 'Splitting atoms…'],
  cnc: ['Establishing battlefield control…', 'Waking up EVA…', 'Surveying the Tiberium…', 'Aiming the Ion Cannon…', 'Briefing the commandos…'],
  d2k: ['Breeding sandworms…', 'Fuelling carryalls…', 'Deploying harvesters…', 'Preparing thopters…', 'Summoning mentats…'],
};

function solid(src, depth, layers) {
  const d = document.createElement('div');
  d.className = 'solid';
  // One set of copies for each side, and only the set facing the viewer shows:
  // that way it reads the right way round from behind as well
  for (const turn of [0, 180]) for (let i = 0; i < layers; i++) {
    const img = new Image();
    img.src = src;
    img.alt = '';
    img.style.transform = `rotateY(${turn}deg) translateZ(${depth * (i / (layers - 1) - .5)}px)`;
    if (i < layers - 1) img.style.filter = 'brightness(.4)';
    d.append(img);
  }
  return d;
}

export function theme(id) {
  const art = $('art');
  $('status').dataset.game = id;
  if (id === 'd2k') art.innerHTML = '<img class="planet" src="logo-d2k.png" alt=""><div class="orbit"><i></i></div>';
  else art.replaceChildren(id === 'ra' ? solid('logo-ra.png', 22, 9) : solid('load-eva.png', 24, 9));
  $('tips').replaceChildren(...TIPS[id].map((t, i) => Object.assign(document.createElement('span'), { textContent: t, style: `--i:${i};--n:${TIPS[id].length}` })));
}

export function say(text, busy = true) {
  $('say').textContent = text;
  $('status').hidden = !text;
  $('status').classList.toggle('still', !busy);
}

// The first part of the bar is the download, counted as it arrives
const DOWNLOAD = .7;
let got = 0, total = 1;
export const expect = bytes => { total = bytes; };
export function counted(response) {
  if (!response.body) return response;
  const stream = response.body.pipeThrough(new TransformStream({ transform(chunk, out) {
    got += chunk.byteLength;
    fill(DOWNLOAD * Math.min(1, got / total));
    out.enqueue(chunk);
  } }));
  return new Response(stream, { status: response.status, headers: response.headers });
}

// The rest goes by the clock, as the page can't move the bar meanwhile: heads
// for `to`, slowing down. Wait for it before keeping the thread busy.
export async function glide(to, ms) {
  cover.style.transition = `transform ${ms}ms cubic-bezier(.2, .6, .4, 1)`;
  fill(to);
  await new Promise(r => { const t = setTimeout(r, 100); requestAnimationFrame(() => requestAnimationFrame(() => { clearTimeout(t); setTimeout(r, 20); })); });
}
