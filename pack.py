"""Puts the page together in build/site: the built engine, OpenRA's own files in
a zip for each game, and the licences. None of the original games' files.

The version includes a fingerprint of all of it. Players must match exactly, or
their games would drift apart, so OpenRA turns away anyone with another version."""
import base64, hashlib, pathlib, re, shutil, zipfile
root = pathlib.Path(__file__).resolve().parent
engine, built, site = root / 'engine', root / 'build/publish/wwwroot', root / 'build/site'

files = {'global mix database.dat': (engine / 'global mix database.dat').read_bytes()}
GAMES = ('ra', 'cnc', 'd2k')
own = lambda game: (f'mods/{game}', f'mods/{game}-content')
for top in ('mods/common', 'mods/common-content', 'glsl', *(d for g in GAMES for d in own(g))):
    for f in sorted((engine / top).rglob('*')):
        if f.is_file():
            files[str(f.relative_to(engine))] = f.read_bytes()

h = hashlib.sha256()
for name, data in sorted(files.items()):
    h.update(name.encode() + b'\0' + hashlib.sha256(data).digest())
for f in sorted((built / '_framework').iterdir()):
    h.update(f.name.encode() + b'\0')    # these names hold a fingerprint already
build = h.hexdigest()[:8]
version = f"web-{(root / 'engine-version.txt').read_text().strip().removeprefix('playtest-')}-{build}"

# Keep .git, so the published branch carries on
site.mkdir(parents=True, exist_ok=True)
for old in site.iterdir():
    if old.name != '.git':
        shutil.rmtree(old) if old.is_dir() and not old.is_symlink() else old.unlink()
shutil.copytree(built, site, dirs_exist_ok=True)

# .NET's tools leave this computer's folder names in a few files. Blank them, and
# correct the checksums the loader holds for those files.
home = str(root.parent).encode()
framework = list((site / '_framework').iterdir())
digest = lambda data: base64.b64encode(hashlib.sha256(data).digest())
for f in framework:
    data = f.read_bytes()
    if home not in data:
        continue
    clean = data.replace(home, b'/' + b'x' * (len(home) - 1))
    f.write_bytes(clean)
    for js in framework:
        if js.suffix == '.js' and digest(data) in (text := js.read_bytes()):
            js.write_bytes(text.replace(digest(data), digest(clean)))

for game in GAMES:
    others = tuple(d + '/' for g in GAMES if g != game for d in own(g))
    with zipfile.ZipFile(site / f'openra-{game}.zip', 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for name, data in files.items():
            if name.startswith(others):
                continue
            if name.endswith('.yaml'):
                data = data.replace(b'{DEV_VERSION}', version.encode())
            z.writestr(zipfile.ZipInfo(name, (2026, 1, 1, 0, 0, 0)), data, zipfile.ZIP_DEFLATED)
        z.writestr(zipfile.ZipInfo('VERSION', (2026, 1, 1, 0, 0, 0)), version + '\n')

# For the loading bar: what the page downloads, apart from scripts. Only one of
# the language files (icudt) is used.
common = sum(f.stat().st_size for f in (site / '_framework').iterdir() if f.suffix != '.js' and not (f.name.startswith('icudt') and 'EFIGS' not in f.name))
sizes = ', '.join(f"{g}: {common + (site / f'openra-{g}.zip').stat().st_size}" for g in GAMES)
text = (site / 'main.js').read_text()
assert 'const SIZES = { ra: 1, cnc: 1, d2k: 1 };' in text
(site / 'main.js').write_text(text.replace('const SIZES = { ra: 1, cnc: 1, d2k: 1 };', f'const SIZES = {{ {sizes} }};'))

# A new build must never run with files a browser kept from the last one
page = hashlib.sha256(b''.join((site / n).read_bytes() for n in ('main.js', 'net.js', 'page.js', 'audio.js', 'disc.js', 'p2p.js', 'loading.js', 'loading.css')) + build.encode()).hexdigest()[:8]
def stamp(name, *targets):
    s = (site / name).read_text()
    for t in targets:
        s, n = re.subn(re.escape(t) + r"(['\"])", rf'{t}?v={page}\1', s)
        assert n, (name, t)
    (site / name).write_text(s)
stamp('main.js', './audio.js', './page.js', './net.js', './disc.js', './loading.js', *(f'openra-{g}.zip' for g in GAMES))
stamp('net.js', './p2p.js')
stamp('index.html', 'main.js', 'loading.css')

shutil.copytree(root / 'licenses', site / 'licenses')
shutil.copy(root / 'web/SOURCE.md', site)
(site / '.nojekyll').touch()             # or GitHub Pages leaves out _framework
print(version, round(sum(f.stat().st_size for f in site.rglob('*') if f.is_file() and '.git' not in f.parts) / 1e6, 1), 'MB')
