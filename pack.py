"""Puts the page together in build/site: the built engine, OpenRA's own files in
one zip, and the licences. No Red Alert files.

The version includes a fingerprint of all of it. Players must match exactly, or
their games would drift apart, so OpenRA turns away anyone with another version."""
import hashlib, pathlib, re, shutil, zipfile
root = pathlib.Path(__file__).resolve().parent
engine, built, site = root / 'engine', root / 'build/publish/wwwroot', root / 'build/site'

files = {'global mix database.dat': (engine / 'global mix database.dat').read_bytes()}
for top in ('mods/ra', 'mods/common', 'mods/ra-content', 'mods/common-content', 'glsl'):
    for f in sorted((engine / top).rglob('*')):
        if f.is_file():
            files[str(f.relative_to(engine))] = f.read_bytes()

h = hashlib.sha256()
for name, data in sorted(files.items()):
    h.update(name.encode() + b'\0' + hashlib.sha256(data).digest())
for f in sorted((built / '_framework').iterdir()):
    h.update(f.name.encode() + b'\0')    # these names hold a fingerprint already
build = h.hexdigest()[:8]
version = f"web-{(root / 'engine-version.txt').read_text().strip()}-{build}"

# Keep .git, so the published branch carries on
site.mkdir(parents=True, exist_ok=True)
for old in site.iterdir():
    if old.name != '.git':
        shutil.rmtree(old) if old.is_dir() and not old.is_symlink() else old.unlink()
shutil.copytree(built, site, dirs_exist_ok=True)

with zipfile.ZipFile(site / 'openra.zip', 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for name, data in files.items():
        if name.endswith('.yaml'):
            data = data.replace(b'{DEV_VERSION}', version.encode())
        z.writestr(zipfile.ZipInfo(name, (2026, 1, 1, 0, 0, 0)), data, zipfile.ZIP_DEFLATED)
    z.writestr(zipfile.ZipInfo('VERSION', (2026, 1, 1, 0, 0, 0)), version + '\n')

# A new build must never run with files a browser kept from the last one
page = hashlib.sha256(b''.join((site / n).read_bytes() for n in ('main.js', 'net.js', 'page.js', 'audio.js')) + build.encode()).hexdigest()[:8]
def stamp(name, *targets):
    s = (site / name).read_text()
    for t in targets:
        s, n = re.subn(re.escape(t) + r"(['\"])", rf'{t}?v={page}\1', s)
        assert n, (name, t)
    (site / name).write_text(s)
stamp('main.js', './audio.js', './page.js', './net.js', 'openra.zip')
stamp('index.html', 'main.js')

shutil.copytree(root / 'licenses', site / 'licenses')
shutil.copy(root / 'web/SOURCE.md', site)
(site / '.nojekyll').touch()             # or GitHub Pages leaves out _framework
print(version, round(sum(f.stat().st_size for f in site.rglob('*') if f.is_file() and '.git' not in f.parts) / 1e6, 1), 'MB')
