from pathlib import Path
import json, base64, shutil
p=Path(__file__).resolve().parent
w=p.parent
day=w/'day'
web=p/'web'
web.mkdir(exist_ok=True)
def read(f):return f.read_text(encoding='utf-8-sig')
def save(f,s):f.write_text(s,encoding='utf-8',newline='\n')
def asset(f):
 return 'data:image/'+('png' if f.suffix=='.png' else 'svg+xml')+';base64,'+base64.b64encode(f.read_bytes()).decode()
imgs={k:asset(w/a) for k,a in dict(beach='festival-wide.png',word='summer-word.png',balls='day/balloons.png',signing='day/alt.png',idle='idle.png',listen='listen.png',song2='song2.png',ribbon='day/ribbon.svg').items()}
css=read(day/'kit.css')+read(day/'scene.css')
scene=read(day/'scene.js').split('function shot')[0]
scene=scene[scene.index('function backdrop'):scene.index('function figure')]+scene[scene.index('function balloon'):]
js='const SummerPlayer=(()=>{\n"use strict"; let loaded, SummerRig, SummerHoop, SummerTitle;\n'
js+='const assets='+json.dumps(imgs,separators=(',',':'))+',img=assets;\n'
js+='const movieCSS='+json.dumps(css)+';\nconst inkShape='+json.dumps(read(day/'ink.svg').strip())+';\n'
js+=scene+'\n'+read(p/'opening/player.js')+'\n'
for f in ['rig','hoop','title','model','movie']:
 js+=read(p/(f+'.js')).replace('globalThis.Summer','Summer')+';\n'
save(web/'common.js',js)
print('common',len(js))
def doc(body,script,style='',embed=False):
 return '''<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'self' 'unsafe-inline'; img-src data: blob:; media-src 'self' data: blob:; base-uri 'none';form-action 'none';connect-src 'none'"><title>星轨伴行 · 晴歌　/　夏日庆典</title><style>html,body{margin:0;height:100%;overflow:hidden}'''+style+'</style><body>'+body+('<script>'+js+'</script>' if embed else '<script src="common.js"></script>')+'<script>'+script+'</script></body></html>'
for splash in [True,False]:
 body='<div id="anchor"></div>'
 script="window.Robin=SummerPlayer.mount(document.getElementById('anchor'),{"+('launch:true,hold:!!window.chrome?.webview,onEnd:()=>window.chrome?.webview?.postMessage("robin:done")' if splash else 'launch:false')+"});"
 save(web/('splash.html' if splash else 'overlay.html'),doc(body,script,'#anchor{width:min(100vw,150vh);aspect-ratio:3/2;position:absolute;left:50%;transform:translateX(-50%);bottom:0;'+('visibility:hidden;' if splash else '')+'}'))
save(web/'splash.html',read(p/'opening/splash.html').replace('/*PREMIERE*/',read(p/'opening/player.js')))
