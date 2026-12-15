"""Packs OpenRA's own files (no Red Alert files) into one zip for the page."""
import pathlib, sys, zipfile
root = pathlib.Path(__file__).resolve().parent
engine, out = root / 'engine', pathlib.Path(sys.argv[1])
version = 'web-' + (root / 'engine-version.txt').read_text().strip()
with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for top in ('mods/ra', 'mods/common', 'mods/ra-content', 'mods/common-content', 'glsl'):
        for f in sorted((engine / top).rglob('*')):
            if f.is_file():
                data = f.read_bytes()
                if f.suffix == '.yaml':
                    data = data.replace(b'{DEV_VERSION}', version.encode())
                z.writestr(str(f.relative_to(engine)), data)
    z.write(engine / 'global mix database.dat', 'global mix database.dat')
    z.writestr('VERSION', version + '\n')
print(out, round(out.stat().st_size / 1e6, 1), 'MB')
