"""Build one DSH local plugin. This script never reads or modifies an installation."""
from pathlib import Path
import argparse, hashlib, json, base64
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parent
SRC = ROOT / 'src'
ROBIN = ROOT.parent / 'dshbuild' / 'src'
VERSION = '3.2.1-rc.1'
NAME = 'dsh-firefly-companion'
PIN = 'ad52109839954d6045c332106d1bb2df651b6645f0d72c14193124cfaf69e207'
OUT = ROOT / NAME
def read(path):
    return path.read_text(encoding='utf-8-sig')

def digest(data):
    return hashlib.sha256(data).hexdigest()

def once(s, old, new):
    assert s.count(old)==1, 'Missing or duplicate marker: '+old[:44]
    return s.replace(old,new,1)

def adapt(s):
    # Keep a small allowlisted fallback only if disk access was denied. Do not
    # hold the old model, renderer, session binding, or decoded image cache.
    s=once(s,'function createModel(ctx) {','function createModel(ctx, fallback) {')
    s=once(s,'...loadPreferences(),','...(fallback || loadPreferences()),')
    return once(s,'  theme.sync(state);\n  connect();\n  return model;',
        '  try {theme.sync(state);connect();return model;}\n  catch (failure) {model.dispose();throw failure;}')

def build():
    pkg = json.loads(read(SRC/'package.json'))
    assert pkg['name']==NAME and pkg['version']=='2.3.1-rc.2'
    pkg.update(version=VERSION,description='星轨伴行 · 流萤·末光与知更鸟·晴歌，可在设置中切换角色与主题。')
    # This service is owned by its own web package in the desktop graph.
    services = pkg['dsh']['client']['inject']
    status = '@deepseek-ai/dsh-client-ui-session-status'
    if status not in services: services.append(status)
    pkg['engines']['dsh'] = '^0.4.0-rc.1'
    for name in services:
        pkg['peerDependencies'][name] = pkg['engines']['dsh']
        pkg['peerDependenciesMeta'][name] = {'optional': True}
    pkg['peerDependencies']['@deepseek-ai/cordis'] = '^4.3.0'
    pkg['files'].remove('tools/*.ps1')
    del pkg['scripts']
    raw = (SRC/'firefly.js').read_bytes()
    assert digest(raw)==PIN, 'The original Firefly client does not match 2.3.1-rc.2.'
    old=raw.decode('utf-8')
    ff=old[old.index('const FireflyRig='):old.rindex('function apply(ctx) {')]
    ff=adapt(ff)
    # Both characters use the same 0.4 heading detector. Keep the original
    # source pinned and apply the small adapter changes only at build time.
    layout=read(ROBIN/'layout.js')
    heading=layout[layout.index('// 0.4 puts'):layout.index('// Fit the seated portrait')]
    start=ff.index('          const title=rects(global.')
    end=ff.index('        }\n      } else if(main)',start)
    ff=once(ff,ff[start:end],'          input.heading=panelHeading(page,rects,width,height);\n')
    ff=once(ff,'function dock({',heading+'function dock({')
    ff=once(ff,"'data-plugin-panel','data-plugin-bar'", "'data-plugin-panel','data-plugin-bar','data-plugin-body','data-plugin-header-part','aria-selected'")
    ff=once(ff,'[data-plugin-bar][data-natural][data-scrolled]::before','[data-plugin-body] > [data-plugin-bar]')
    mark=next(x for x in ff.splitlines() if x.startswith('const FireflyMark='))
    ff=once(ff,mark,'')
    ff=once(ff,"'星轨伴行 · 流萤'","'流萤·末光'")
    shared=read(ROOT.parent/'web'/'common.js').replace('console.error(e);','')
    movie=ROOT.parent/'opening/assets/premiere-1080.mp4'
    shared=once(shared,"src='robin.mp4'","src='data:video/mp4;base64,"+base64.b64encode(movie.read_bytes()).decode('ascii')+"'")
    # The first full layout and GPU setup can overlap the first photograph.
    # Warm the static surface, then start the clock on a stable compositor.
    shared=once(shared,"  let fade=null,stage=false", """  let fade=null,stage=false,frame=0
  function settle(){
    if(typeof requestAnimationFrame!=='function'){present();return}
    const start=performance.now()
    let last=start,stable=0
    style.opacity='1';style.pointerEvents='auto'
    function next(now){
      frame=0
      if(dead||begun)return
      stable=now>last&&now-last<26&&video.readyState>=4?stable+1:0
      last=now
      if(stable>=7||now-start>=1350){present();return}
      frame=requestAnimationFrame(next)
    }
    frame=requestAnimationFrame(next)
  }""")
    shared=once(shared,"    else present()", "    else settle()")
    shared=once(shared,"    if(fade)fade.cancel()", """    if(frame)cancelAnimationFrame(frame)
    if(fade)fade.cancel()""")
    # DSH embeds the film. Offer the decoder a small, seekable object URL
    # instead of forwarding a multi-megabyte src attribute through Electron.
    shared=once(shared,"  arm(5500);video.src=src;video.load()", """  arm(5500)
  let local=null
  try{
    if(typeof Uint8Array.fromBase64==='function'&&typeof URL!=='undefined'&&URL.createObjectURL){
      const raw=Uint8Array.fromBase64(src.slice(src.indexOf(',')+1))
      local=URL.createObjectURL(new Blob([raw],{type:'video/mp4'}))
    }
  }catch{}
  if(local){
    const fail=video.onerror
    video.onerror=()=>{
      if(dead)return
      URL.revokeObjectURL(local);local=null;video.onerror=fail
      arm(5500);video.src=src
    }
  }
  video.src=local||src""")
    shared=once(shared,"    video.pause();video.removeAttribute('src');video.load()", """    video.pause();video.removeAttribute('src');video.load()
    if(local){URL.revokeObjectURL(local);local=null}""")
    shared=once(shared,"    if(!warm&&remaining<=2.30){","    if(!warm&&remaining<=1.18){")
    shared=once(shared,"intro.video.currentTime<4.6","intro.video.currentTime<5.7")
    assert shared.startswith('const SummerPlayer=') and 'function mount(' in shared
    assets=next(x for x in shared.splitlines() if x.startswith('const assets='))
    assert assets.endswith(',img=assets;')
    shared=once(shared,assets,'const assets=summerAssets,img=assets;')
    assets=assets.replace('const assets=','const summerAssets=',1).removesuffix(',img=assets;')+';'
    sections=['session','layout','palette','theme','scene','panel','plugin']
    rb='\n'.join(read(ROBIN/(s+'.js')) for s in sections)
    assert "festival" in rb and "robin-balls" in rb and '"balls":' in assets
    rb=adapt(rb[:rb.rindex('function apply(ctx) {')])
    rb=once(rb,"'星轨伴行 · 知更鸟·晴歌'","'知更鸟·晴歌'")
    inject=next(x for x in ff.splitlines() if x.startswith('const inject ='))
    assert inject in rb
    bundle="""// Astral Companion. DSH edition. See LICENSE and ASSETS.md.
window.__ModuleLoader__.load({
  id: "%s",
  factory: (require) => {
    "use strict";
    const React = require("react");
    const VERSION = "%s";
    %s
%s
%s
    function makeFirefly() {
%s
      return {createModel, preferences, Overlay:FireflyOverlay, Settings:FireflySettings};
    }
    function makeRobin() {
    // BEGIN shared player
%s
    // END shared player
%s
      return {createModel, preferences, Overlay:RobinOverlay, Settings:RobinSettings};
    }
%s
    return { inject, apply };
  }
});
"""%(NAME,VERSION,inject,mark,assets,ff,shared,rb,read(SRC/'hub.js'))
    assert bundle.count('window.__ModuleLoader__.load(')==1
    assert bundle.count('function apply(ctx)')==1
    assert bundle.count('require(')==1
    files={
        'lib/client.js':bundle,
        'lib/index.js':read(SRC/'index.js'),
        'cordis.patch.yml':read(SRC/'cordis.patch.yml'),
        'LICENSE':read(SRC/'LICENSE'),
        'ASSETS.md':read(SRC/'ASSETS.md').strip()+'\n\n'+read(ROBIN/'ASSETS.md'),
        'README.md':read(SRC/'README.md'),
        'package.json':json.dumps(pkg,indent=2,ensure_ascii=False)+'\n',
    }
    assert set(pkg['files'])==set(files)-{'package.json'}
    return {key:value.encode('utf-8') for key,value in files.items()}

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--check',action='store_true',help='fail on stale files')
    parser.add_argument('--zip',action='store_true',help='also write/check standalone plugin zip')
    args=parser.parse_args()
    files=build()
    for k,data in files.items():
        dest=OUT/k
        if args.check:
            assert dest.read_bytes()==data,'Stale file '+k
        else:
            dest.parent.mkdir(exist_ok=True,parents=True)
            dest.write_bytes(data)
        print(k,len(data),digest(data))
    assert {p.relative_to(OUT).as_posix() for p in OUT.rglob('*') if p.is_file()}==set(files)
    if args.zip:
        z=ROOT/(NAME+'-'+VERSION+'.zip')
        if not args.check:
            with ZipFile(z,'w') as a:
                for k,data in files.items():
                    meta=ZipInfo(NAME+'/'+k,date_time=(2026,12,26,0,0,0))
                    meta.create_system=0
                    meta.external_attr=32
                    a.writestr(meta,data,compress_type=ZIP_DEFLATED,compresslevel=8)
        with ZipFile(z,'r') as a:
            assert sorted(a.namelist())==sorted(NAME+'/'+k for k in files)
            for k,v in files.items():assert a.read(NAME+'/'+k)==v
        print(z.name,z.stat().st_size,digest(z.read_bytes()))
if __name__=='__main__':main()
