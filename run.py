"""Build only the Windows x64 player from the included runtime. Python 3.10+, stdlib only."""
import argparse
import hashlib
import os
from pathlib import Path
import shutil
import subprocess
import urllib.request
import zipfile

ROOT = Path(__file__).resolve().parent
VERSION = '1.0.4370.26'
HASH = '1c0dacac84b70109b3fd42f90c53a0ba942abc3a87590d7a4e0ccd86e4a06cf4'
SDK = {
    'Microsoft.Web.WebView2.Core.dll': '43319abb99f77a74cc7e05c987e8e3dc9029bfd95bb2bbb9eef61c4976998313',
    'Microsoft.Web.WebView2.WinForms.dll': 'ad7fa76950f997368c17e8cc83cbaa2e75f8f9b4e66ad793ced7db82cb66caec',
    'WebView2Loader.dll': '37996d81f0f3a13e93549f74f722fce25d70b00e93e4a470c34b75d7231bfd1d',
    'LICENSE.txt': '0af8f1b807512aae39c2ac1aa4d0cae65cabecb6fd554b8439a5162a0d6eca55',
    'NOTICE.txt': '106423785c5b7eba0a8e61d1837f2132e9c828e20ad530f565d981c1df60dd90',
}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def restore(path, download):
    cache = ROOT/'build'/'sdk'
    if download:
        url = 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/'+VERSION
        with urllib.request.urlopen(url+'/microsoft.web.webview2.'+VERSION+'.nupkg', timeout=60) as response:
            data = response.read(64*1024**2)
        require(digest(data) == HASH, 'SDK archive checksum mismatch')
        cache.mkdir(parents=True, exist_ok=True)
        archive = cache/'sdk.nupkg'
        archive.write_bytes(data)
        with zipfile.ZipFile(archive) as z:
            for name, expected in SDK.items():
                for item in z.infolist():
                    if Path(item.filename).name.lower() == name.lower():
                        blob = z.read(item)
                        if digest(blob) == expected:
                            (cache/name).write_bytes(blob)
                            break
                else:
                    raise ValueError('SDK component missing: '+name)
    directory = path or cache
    for name, expected in SDK.items():
        require(digest((directory/name).read_bytes()) == expected, 'SDK mismatch: '+name)
    return directory


FILES = ('ambient.js','engine.js','hour.js','mark.png','motion.js','preview.css',
         'preview.html','preview.js','settings.css','settings.js','skin.js','wings.js')
SKIN_HASH = '5984bda38b3526ddca9ca0fb2fbed7059a654afd26fef5352eacde4fbb1335f8'


def main():
    cli = argparse.ArgumentParser(description='Build and start Astral Companion for Windows x64')
    cli.add_argument('--build-only', action='store_true', help='compile without starting')
    cli.add_argument('--studio', action='store_true', help='open the standalone viewer only')
    cli.add_argument('--sdk-dir', type=Path, help='verified offline WebView2 SDK folder')
    args = cli.parse_args()
    require(os.name == 'nt', 'Windows x64 required. For other systems open web/preview.html.')
    require(digest((ROOT/'web/skin.js').read_bytes()) == SKIN_HASH, 'Damaged Firefly runtime. Extract the full package again.')
    fw = Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319'
    require((fw/'csc.exe').is_file(), 'Install .NET Framework 4.8 for Windows x64.')
    output = ROOT/'build'/'Firefly'
    web = output/'web'
    web.mkdir(parents=True, exist_ok=True)
    download = args.sdk_dir is None and not all((ROOT/'build/sdk'/name).is_file() for name in SDK)
    if download:
        print('Downloading Microsoft.Web.WebView2 ' + VERSION + ' from NuGet ...', flush=True)
    sdk = restore(args.sdk_dir, download)
    for name in SDK:
        shutil.copyfile(sdk/name, output/name)
    for name in FILES:
        shutil.copyfile(ROOT/'web'/name, web/name)
    for name in ('LICENSE','ASSETS.md','使用说明.txt'):
        shutil.copyfile(ROOT/name, output/name)
    refs = ['System','System.Drawing','System.Windows.Forms','System.Core',
            'System.Web.Extensions','Microsoft.Web.WebView2.Core','Microsoft.Web.WebView2.WinForms']
    refs.extend(str(fw/'WPF'/k) for k in ('UIAutomationClient','UIAutomationTypes','WindowsBase'))
    src = ROOT/'src/windows'
    subprocess.run([fw/'csc.exe','/nologo','/target:winexe','/platform:x64','/optimize+',
                    '/codepage:65001','/out:AstralCompanion.exe','/win32icon:'+str(src/'Firefly.ico'),
                    *['/r:'+name+'.dll' for name in refs],
                    *[src/name for name in ('Program.cs','Direct.cs','Geometry.cs','Native.cs',
                                            'Recovery.cs','Standby.cs','Version.cs')]],
                   cwd=output,check=True)
    exe = output/'AstralCompanion.exe'
    print('Ready:',exe)
    if not args.build_only:
        subprocess.Popen([exe]+(['--studio'] if args.studio else []),cwd=output)


if __name__ == '__main__':
    main()
