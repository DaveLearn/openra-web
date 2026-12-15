// Takes one file off a CD image without loading the rest of it.
//
// The image can also be inside a zip or rar that only stores it, as the freeware
// downloads are: then it is all there in one piece, and only its start has to be found.

const MB = 1024 * 1024;
const bytes = async (blob, at, length) => new Uint8Array(await blob.slice(at, at + length).arrayBuffer());
const text = b => String.fromCharCode(...b);

// Where the image starts: its volume descriptor is 16 sectors in.
async function findImage(file) {
  const LOOK = 8 * MB;
  const head = await bytes(file, 0, LOOK);
  for (let i = 32768; i < head.length - 7; i++)
    if (head[i] === 1 && head[i + 1] === 0x43 && text(head.subarray(i + 1, i + 6)) === 'CD001' && head[i + 6] === 1) return i - 32768;
  return -1;
}

// The files in one of the disc's folders, as [name, offset in the image, size]
async function folder(file, image, sector, size) {
  if (size > MB) throw new Error('This disc image is damaged.');
  const data = await bytes(file, image + sector * 2048, size), view = new DataView(data.buffer), found = [];
  for (let at = 0; at < data.length;) {
    const length = data[at];
    if (!length) { at = (Math.floor(at / 2048) + 1) * 2048; continue; }    // entries don't cross sectors
    const name = text(data.subarray(at + 33, at + 33 + data[at + 32])).replace(/;\d+$/, '').toUpperCase();
    found.push([name, view.getUint32(at + 2, true) * 2048, view.getUint32(at + 10, true)]);
    at += length;
  }
  return found;
}

// The music, from a disc image or from the file itself. findInMix(start of a mix, name) is the engine's.
export async function music(file, findInMix) {
  const fail = () => { throw new Error("There is no music in that file. It should be the game's CD image, as downloaded."); };
  if (/^scores\.mix$/i.test(file.name)) return bytes(file, 0, file.size);

  const image = await findImage(file);
  if (image < 0) {
    const magic = text(await bytes(file, 0, 4));
    if (magic === 'Rar!' || magic.startsWith('PK')) throw new Error("That archive is compressed. Please unpack it, then choose the disc image (.iso) inside.");
    fail();
  }
  const root = new DataView((await bytes(file, image + 32768 + 156, 34)).buffer);
  const files = await folder(file, image, root.getUint32(2, true), root.getUint32(10, true));
  const find = name => files.find(f => f[0] === name);

  // Tiberian Dawn has it on the disc as it is, Red Alert inside another mix
  let at, size;
  const scores = find('SCORES.MIX'), main = find('MAIN.MIX');
  if (scores) [, at, size] = scores;
  else if (main) {
    const inside = findInMix(await bytes(file, image + main[1], MB), 'scores.mix');
    if (!inside.length) fail();
    at = main[1] + inside[0];
    size = inside[1];
  } else fail();
  const data = await bytes(file, image + at, size);
  if (data.length !== size) throw new Error("That file isn't complete. Please download it again.");
  return data;
}
