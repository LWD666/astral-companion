"""Offline build of the Astral desktop companion. No network, installation, or remote host."""
import argparse, hashlib, os, shutil, struct, subprocess, sys
from pathlib import Path
ROOT=Path(__file__).resolve().parent
SDK={
 'Microsoft.Web.WebView2.Core.dll':'43319abb99f77a74cc7e05c987e8e3dc9029bfd95bb2bbb9eef61c4976998313',
 'Microsoft.Web.WebView2.WinForms.dll':'ad7fa76950f997368c17e8cc83cbaa2e75f8f9b4e66ad793ced7db82cb66caec',
 'WebView2Loader.dll':'37996d81f0f3a13e93549f74f722fce25d70b00e93e4a470c34b75d7231bfd1d',
 'LICENSE.txt':'0af8f1b807512aae39c2ac1aa4d0cae65cabecb6fd554b8439a5162a0d6eca55',
 'NOTICE.txt':'106423785c5b7eba0a8e61d1837f2132e9c828e20ad530f565d981c1df60dd90',
}
def verify(sdk):
    for name,sha in SDK.items():
        p=sdk/name
        if not p.is_file() or hashlib.sha256(p.read_bytes()).hexdigest()!=sha:
            raise ValueError('WebView2 1.0.4370.26 x64 signature mismatch: '+str(p))

def main():
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--sdk-dir',type=Path,default=ROOT/'sdk')
    cli.add_argument('--web',type=Path,default=ROOT.parent/'combined-web')
    cli.add_argument('--host-only',action='store_true',help='Compile host before HTML materials are ready.')
    cli.add_argument('--tests',action='store_true',help='Run geometry and resource policy tests without opening a window.')
    cli.add_argument('--build-only',action='store_true',help='Compatibility flag. Build never launches the companion.')
    opt=cli.parse_args()
    if os.name!='nt': raise OSError('Windows x64 required.')
    web=opt.web.resolve()
    sdk=opt.sdk_dir.resolve()
    verify(sdk)
    dest=ROOT/'bin'
    if not opt.host_only:
        if not (web/'preview.html').is_file() and (ROOT/'web/preview.html').is_file():
            web=ROOT/'web'
        missing=[n for n in ('overlay.html','preview.html','splash.html','common.js','panel.html','firefly/preview.html','firefly/skin.js') if not (web/n).is_file()]
        if missing: raise ValueError('Missing '+str(missing)+' in '+str(web))
        files=[x for x in web.rglob('*') if x.is_file()]
        for x in files:
            if x.is_symlink() or web not in x.resolve().parents or x.suffix.lower() not in (
              '.html','.js','.mjs','.css','.json','.svg','.png','.jpg','.jpeg','.webp','.avif',
              '.woff2','.ttf','.ico','.mp4','.webm','.bin','.glsl','.frag','.vert','.wasm','.txt','.md','.mp3','.gif'):
                raise ValueError('Unexpected web resource: '+str(x))
    fw=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319'
    refs=['System','System.Drawing','System.Windows.Forms','System.Core','System.Web.Extensions',
          'Microsoft.Web.WebView2.Core','Microsoft.Web.WebView2.WinForms']
    refs.extend(str(fw/'WPF'/k) for k in ('UIAutomationClient','UIAutomationTypes','WindowsBase'))
    src=ROOT/'src/windows'
    dest.mkdir(exist_ok=True)
    for name in SDK:
        if (sdk/name).resolve()!=(dest/name).resolve(): shutil.copyfile(sdk/name,dest/name)
    verify(dest)
    for name in ('LICENSE','ASSETS.md','FIREFLY-ASSETS.md','使用说明.txt'):
        shutil.copyfile(ROOT/name,dest/name)
    args=[fw/'csc.exe','/nologo','/platform:x64','/optimize+','/codepage:65001',
            *['/r:'+name+'.dll' for name in refs]]
    sources=sorted(src.glob('*.cs'))
    exe=dest/'AstralCompanion.exe'
    subprocess.run([*args,'/target:winexe','/out:'+str(exe),'/win32icon:'+str(src/'Astral.ico'),*sources],cwd=dest,check=True)
    image=exe.read_bytes()
    pe=struct.unpack_from('<I',image,60)[0]
    if image[pe:pe+6]!=b'PE\0\0\x64\x86': raise ValueError('Build is not Windows x64.')
    if not opt.host_only:
        web_dest=dest/'web'
        if web!=web_dest.resolve():
            if web_dest.is_dir():
                stale=[str(p.relative_to(web_dest)) for p in web_dest.rglob('*') if p.is_file() and not (web/p.relative_to(web_dest)).is_file()]
                if stale: raise ValueError('Unexpected stale web resources in bin/web: '+str(stale))
            for x in files:
                out=web_dest/x.relative_to(web)
                out.parent.mkdir(parents=True,exist_ok=True)
                if not out.is_file() or hashlib.sha256(out.read_bytes()).digest()!=hashlib.sha256(x.read_bytes()).digest():
                    shutil.copyfile(x,out)
        print('Web assets:',len(files))
    if opt.tests:
        test=ROOT/'build'/'GeometryTest.exe'
        test.parent.mkdir(exist_ok=True)
        for name in SDK:
            if name.endswith('.dll'): shutil.copyfile(sdk/name,test.parent/name)
        subprocess.run([*args,'/target:exe','/main:Astral.GeometryTest','/out:'+str(test),*sources,ROOT/'tests/GeometryTest.cs'],cwd=dest,check=True)
        subprocess.run([test],cwd=test.parent,check=True)
    print('Windows x64:',exe,'\nSHA256:',hashlib.sha256(image).hexdigest())
    if opt.host_only: print('Host-only build. Rerun without --host-only before distribution.')
if __name__=='__main__': main()
