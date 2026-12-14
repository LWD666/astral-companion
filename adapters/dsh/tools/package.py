"""Assemble only runtime files. Run from the complete source checkout."""
import hashlib
import json
from pathlib import Path
import re
import subprocess
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

root = Path(__file__).resolve().parents[1]
out = root.parents[1] / 'build' / 'release'
manifest = json.loads((root / 'package.json').read_text('utf8'))
name, version = manifest['name'], manifest['version']
files = (
    'package.json', 'cordis.patch.yml', 'lib/client.js', 'lib/index.js',
    'tools/backup-dsh-profile.ps1', 'tools/install-local-plugin.ps1',
    'tools/profile-common.ps1', 'tools/uninstall-local-plugin.ps1',
    'README.md', 'LICENSE', 'ASSETS.md',
)
if name != 'dsh-firefly-companion' or not re.fullmatch(r'\d+\.\d+\.\d+(?:-[a-z0-9.]+)?', version):
    raise ValueError('Unexpected release identity')
subprocess.run(['node', 'tools/build.mjs', '--check'], cwd=root, check=True)
out.mkdir(exist_ok=True, parents=True)
target = out / f'{name}-v{version}.zip'
with ZipFile(target, 'w') as archive:
    for path in files:
        source = root / path
        if source.resolve() != source:
            raise ValueError('Unexpected link in package')
        entry = ZipInfo(f'{name}/{path}')
        entry.create_system = 3
        entry.external_attr = 0o100644 << 16
        archive.writestr(entry, source.read_bytes(), compress_type=ZIP_DEFLATED, compresslevel=9)
with ZipFile(target) as archive:
    for path in files:
        if archive.read(f'{name}/{path}') != (root / path).read_bytes():
            raise ValueError(f'Archive mismatch: {path}')
print(target.name, len(files), 'files', hashlib.sha256(target.read_bytes()).hexdigest())
