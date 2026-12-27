let s={skin:'robin',active:true,visible:true,mode:'companion',fps:60,pose:'signing',theme:'dark',size:100,opacity:100,lights:true,launch:true,scene:true,depth:88}
icons()
function sync(v){
 const prev=s.skin
 s={...s,...v}
 let sunny=s.skin==='robin'
 document.body.dataset.skin=s.skin
 for(const b of document.querySelectorAll('[data-skin]'))if(b.tagName==='BUTTON')pressed(b,s.skin===b.dataset.skin)
 for(const b of document.querySelectorAll('[data-mode]'))pressed(b,s.mode===b.dataset.mode)
 pressed(byId('visible'),s.visible)
 pressed(byId('launch'),s.launch)
 byId('launch').title=s.reduced||s.systemReduced?'当前已减少动态效果，自动开屏暂停':'每次启动 Codex 时自动播放'
 if(prev!==s.skin||!byId('pose').children.length)byId('pose').innerHTML=optList(sunny)
 byId('pose').value=sunny?s.pose:s.theme
 byId('sun').innerHTML=icon(sunny?'wand':s.theme==='dark'?'moon':'sun')
 byId('special').innerHTML=sunny?icon('heart')+'画心签名':icon('star')+(s.lights?'关闭流光':'打开流光')
 byId('status').textContent=(s.visible?s.active?'动态陪伴':s.splash?'开屏播放中':'等待 Codex':'陪伴已隐藏')+'　·　'+s.fps+' FPS'
 for(const k of ['size','opacity','depth']){
   const a=byId(k);a.value=k==='opacity'?100-s[k]:k==='depth'&&!s.scene?0:s[k]
   a.nextElementSibling.textContent=a.value+'%'
   a.style.setProperty('--pct',100*(a.value-a.min)/(a.max-a.min)+'%')
 }
}
function send(k,v){post(k+':'+(typeof v==='boolean'?Number(v):v));sync({[k]:v})}
document.body.onclick=e=>{
 const b=e.target.closest('button');if(!b)return
 if(b.dataset.skin)send('skin',b.dataset.skin)
 else if(b.dataset.mode)send('mode',b.dataset.mode)
 else if(b.id==='visible')send('visible',!s.visible)
 else if(b.id==='launch')send('launch',!s.launch)
 else if(b.id==='special'){if(s.skin==='robin')post('sign');else send('lights',!s.lights)}
 else if(b.id)post(b.id)
}
byId('pose').onchange=e=>send(s.skin==='robin'?'pose':'theme',e.target.value)
for(let k of ['size','opacity','depth']){let last=0;const el=byId(k);el.oninput=e=>{const v=+el.value;if(k==='depth'&&s.scene!==(v>0))send('scene',v>0);sync({[k]:k==='opacity'?100-v:v});if(performance.now()-last>80){post(k+':'+s[k]);last=performance.now()}};el.onchange=e=>post(k+':'+s[k])}
window.onkeydown=e=>{if(e.key==='Escape')post('close')}
bridge?.addEventListener('message',e=>{if(e.data?.skin)sync(e.data)})
sync({});post('ready')
