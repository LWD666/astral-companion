from pathlib import Path
import shutil, base64
s=Path(__file__).resolve().parent
p=s.parent
w=p.parent
out=w.parent/'outputs'/'星轨伴行-晴歌首演版'
out.mkdir(parents=True,exist_ok=True)
d=p/'combined-web'
d.mkdir(exist_ok=True)
fdir=d/'firefly'
fdir.mkdir(exist_ok=True)
def read(f):return f.read_text(encoding='utf-8-sig')
def save(f,txt):f.write_text(txt,encoding='utf-8',newline='\n')
def data(f):return 'data:'+{'.jpg':'image/jpeg','.png':'image/png','.mp4':'video/mp4'}[f.suffix]+';base64,'+base64.b64encode(f.read_bytes()).decode()
for page in ('overlay.html','splash.html','common.js'):
 shutil.copyfile(p/'web'/page,d/page)
ar=s/'assets'
if not ar.is_dir(): raise FileNotFoundError('Missing bundled shared/assets directory')
for f in ar.glob('*'):
 shutil.copyfile(f,d/f.name if f.name in ('flow.mp4','portrait.jpg') else fdir/f.name)
shutil.copyfile(p/'opening/assets/premiere-1080.mp4',d/'robin.mp4')
shutil.copyfile(w/'day/alt.png',d/'sunny.png')
shutil.copyfile(p/'glass/astral.png',d/'brand.png')
head='''<!doctype html><html lang="zh-CN"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'self' 'unsafe-inline'; img-src 'self' data: blob:;media-src 'self' data: blob:; connect-src 'none'; base-uri 'none'; form-action 'none'"><title>星轨伴行</title>'''
save(d/'firefly-splash.html',head+'<style>html,body{margin:0;height:100%;overflow:hidden;background:#0c1832;cursor:pointer}</style></head><body>'+read(s/'ffclip.html')+'</body></html>')
style=read(w/'day/kit.css')+read(w/'day/scene.css')
scene=read(w/'day/scene.js').split('function shot')[0]
scene=scene[scene.index('function balloon'):]
# Use the live wide stage for the companion as well as the independent viewer.
decor=scene[:scene.index('function paper')]
shore='\n'.join(line for line in read(w/'day/scene.css').splitlines() if line.startswith(('.pass','.balloon','.ticket')))
save(d/'overlay.html',head+'<style>html,body{margin:0;height:100%;overflow:hidden}'+shore+read(s/'coast.css')+'</style></head><body><div id="anchor"></div><script src="common.js"></script><script>(()=>{const img=SummerPlayer.assets;'+decor+'\n;'+read(s/'coast.js')+'\n})();</script></body></html>')
jsfiles=['common.js']+['firefly/'+k+'.js' for k in ('settings','skin','motion','hour','wings','engine')]
for panel,stand in [(True,False),(False,False),(False,True)]:
 key='panel' if panel else 'studio'
 txt=head+'<style>'+('' if panel else style)+read(s/(key+'.css'))+'</style></head><body>'+read(s/(key+'.html'))
 for k,f in dict(film='flow.mp4',portrait='portrait.jpg',sunny='sunny.png',ico='brand.png').items():txt=txt.replace('__'+k+'__',data(d/f) if stand else f)
 if not panel:
  for k in jsfiles:txt+=('<script>'+read(d/k)+'</script>' if stand else '<script src="'+k+'"></script>')
 txt+='<script>(()=>{\n'+read(s/'icons.js')+'\n'+('' if panel else 'const img=SummerPlayer.assets;\n'+scene)+'\n'+read(s/(key+'.js'))+'\n})();</script></body></html>'
 if stand:
  assert txt.count("src='robin.mp4'")==1
  txt=txt.replace("src='robin.mp4'","src='"+data(p/'opening/assets/premiere-1080.mp4')+"'")
 dst=out/'星轨伴行-双角色互动.html' if stand else d/('panel.html' if panel else 'preview.html')
 save(dst,txt)
 print(dst.name,dst.stat().st_size)

