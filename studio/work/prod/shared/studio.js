icons()
const params=new URLSearchParams(location.search)
const box=byId('stageBox'),clip=byId('clip'),clipBox=byId('clipBox'),sp=byId('pose')
const mode={skin:params.get('skin')==='firefly'?'firefly':'robin',pose:'signing',theme:'dark',lights:true,particles:true,hourglass:true,launch:true,fps:60,reduced:matchMedia('(prefers-reduced-motion:reduce)').matches,amount:100}
let current='',serial=0,summer,stage,frame,played=false
const app=window.Astral={ready:false,sign(){summer?.sign()},get skin(){return mode.skin},get frames(){return (summer||stage)?.frames||0},play}
const sunflower=()=>mode.skin==='robin'
function drawDock(){
 document.body.dataset.skin=mode.skin
 const rb=sunflower()
 for(const btn of document.querySelectorAll('.switch [data-skin]'))pressed(btn,btn.dataset.skin===mode.skin)
 sp.innerHTML=optList(rb)
 sp.value=rb?mode.pose:mode.theme
 byId('icon').innerHTML=icon(rb?'wand':mode.theme==='dark'?'moon':'sun')
 byId('action').innerHTML=(rb?icon('heart')+'画心签名':icon('star')+(mode.lights?'关闭流光':'打开流光'))
}
function layout(){
 if(!frame)return
 const scale=Math.min(innerWidth/1600,innerHeight/900)
 const ratio=innerWidth/innerHeight
 if(ratio<1.25){
   frame.style.transform=`translate(-50%,-50%) scale(${Math.min(innerHeight/1240,innerWidth/975)}) translateX(-206px)`
 }else frame.style.transform=`translate(-50%,-50%) scale(${scale})`
}
function hideClip(){clipBox.hidden=true;clip.pause()}
function play(){
 if(sunflower())summer?.play()
 else{clipBox.hidden=false;clip.currentTime=0;clip.play().catch(()=>{clip.controls=true})}
}
function ffSettings(){
 const dark=mode.theme==='dark'||mode.theme==='auto'&&matchMedia('(prefers-color-scheme:dark)').matches
 document.body.classList.toggle('dark',dark)
 box.firstChild.style.backgroundImage='url("'+AstralSky[dark?'night':'dawn']+'")'
 stage.set({...AstralSettings.defaults,mode:'companion',theme:mode.theme,amount:mode.reduced?0:mode.amount,fps:mode.fps,lights:mode.lights,particles:mode.particles,hourglass:mode.hourglass},true,dark)
}
function destroy(){
 if(summer){summer.destroy();summer=null}
 if(stage){stage.destroy();stage.gl?.getExtension('WEBGL_lose_context')?.loseContext();stage=null}
 frame=null;box.replaceChildren();hideClip()
}
async function render(first=false){
 drawDock()
 const key=sunflower()?mode.pose:'firefly'
 if(current===key){
   if(summer)summer.configure({fps:mode.fps,amount:mode.amount,reduced:mode.reduced})
   if(stage)ffSettings()
   return
 }
 current=key;let v=++serial
 app.ready=false;byId('loading').hidden=false;destroy();document.body.classList.remove('dark')
 try{
  if(sunflower()){
   const wide=mode.pose!=='signing'
   box.innerHTML=`<div class="frame ${wide?'wide':''}"><div class="place"></div><img class="beach" src="${img.beach}" alt="">${party(wide?'wide':'close')}<div class="cast"></div></div>`
   box.querySelector('.place').style.backgroundImage='url("'+img.beach+'")'
   frame=box.firstChild;layout()
   const air=SummerPlayer.breeze(box)
   const a=summer=SummerPlayer.mount(box.querySelector('.cast'),{hi:true,pose:mode.pose,reduced:mode.reduced,amount:mode.amount,launch:first&&mode.launch&&!params.has('skip'),fps:mode.fps,
     onTap:sign,onFrame(t){if(v===serial)air(t,mode.reduced?0:.79)}})
   await a.loading
   if(a.error)throw Error(a.error)
  }else{
   box.innerHTML='<div class="free"><canvas role="img" aria-label="流萤与沙漏"></canvas></div>'
   stage=new AstralStage(box.querySelector('canvas'),AstralAtlas,{})
   ffSettings();await stage.load()
   if(v===serial&&first&&mode.launch&&!mode.reduced&&!params.has('skip'))play()
  }
  if(v!==serial)return
  byId('loading').hidden=true;app.ready=true;document.body.dataset.ready='true'
  if(!played){played=true;post('ready')}
 }catch(e){byId('loading').textContent='无法显示当前角色，请检查 WebGL 2。'+e.message;console.error(e)}
}
function setState(key,v){
 if(mode[key]===v)return Promise.resolve()
 mode[key]=v;post(key+':'+(typeof v==='boolean'?Number(v):v));return render()
}
async function sign(){
 if(mode.pose!=='signing')await setState('pose','signing')
 summer?.sign()
}
for(const b of document.querySelectorAll('.switch button'))b.onclick=()=>setState('skin',b.dataset.skin)
byId('action').onclick=()=>sunflower()?sign():setState('lights',!mode.lights)
sp.onchange=()=>setState(sunflower()?'pose':'theme',sp.value)
byId('replay').onclick=play
function toggle(){document.body.classList.toggle('clean')}
byId('hide').onclick=byId('reveal').onclick=toggle
clip.onended=clip.onerror=clipBox.onclick=hideClip
window.addEventListener('keydown',e=>{
 if(e.key==='Escape'){hideClip();document.body.classList.remove('clean')}
 if(e.key.toLowerCase()==='f'&&!e.ctrlKey&&!e.altKey)toggle()
})
window.addEventListener('resize',layout)
bridge?.addEventListener('message',e=>{const v=e.data;if(!['robin','firefly'].includes(v?.skin))return;for(const k of Object.keys(mode))if(Object.hasOwn(v,k))mode[k]=v[k];render()})
window.addEventListener('pagehide',e=>{if(!e.persisted)destroy()})
render(true)
