function prepare(){
 if(!loaded)loaded=Promise.all(Object.entries(assets).map(async([k,url])=>{
  const im=new Image(); im.src=url;await im.decode();return [k,im]
 })).then(entries=>Object.fromEntries(entries)).catch(err=>{loaded=null;throw err})
 return loaded
}
function breeze(scope){
 const rows=[...scope.querySelectorAll('.paper path,.balloon,.ticket')].map((el,i)=>{
 const flag=el.closest('.ticket'),air=el.classList.contains('balloon')
 return {el,flag,air,i:xorshift(i),begin:el.style.transform||''}
 })
 function xorshift(k){return ((k*5.617+2.49)*17.2)%19.8}
 return (t,force=1)=>{
  for(const {el,air,i,flag,begin} of rows){
   const rate=t*(air?1.87:flag?2.8:2.9)+i
   const x=(air?9:flag?20:16)*Math.sin(rate)*force
   const y=(air?14:flag?13:19)*Math.cos(.71*rate+i)*force
   if(air||flag)el.style.transform=`translate(${x}px,${y}px) rotate(${(air?3:7)*Math.sin(rate*.91)*force}deg) ${begin}`
   else el.style.translate=`${x}px ${y}px`
  }
 }
}
function movie(parent,images,film){
 const root=element(parent,'div',{...fill,overflow:'hidden',zIndex:'2147483500'})
 const shadow=root.attachShadow({mode:'open'})
 const css=element(shadow,'style');css.textContent=movieCSS+' .art{position:absolute;inset:0;transform:none}.cast{aspect-ratio:3/2}.wide .cast{height:875px}.bgshot{position:absolute;inset:0}.art.panorama{background:transparent}.intro button{font:14px Microsoft Yahei UI, sans-serif}.intro button:hover{background:#fff}'
 const outer=element(shadow,'div',{...fill,overflow:'hidden'})
 const stage=element(outer,'div',{position:'absolute',top:'50%',left:'50%',width:'1600px',height:'900px',transformOrigin:'center center',pointerEvents:'none'})
 const resize=()=>{const w=root.clientWidth,h=root.clientHeight
   stage.style.transform='translate(-50%,-50%) scale('+Math.min(w/1600,h/900)+')'}
 const ob=new ResizeObserver(resize);ob.observe(root);resize()
 if(!film){
   const btn=element(shadow,'button',{position:'absolute',right:'14px',top:'14px',border:'1px solid #ccedffcc',background:'#f4fbffb8',color:'#225275',borderRadius:'25px',padding:'7px 16px',cursor:'pointer',pointerEvents:'auto'})
   btn.textContent='跳过  ›'
   btn.onclick=e=>{e.stopPropagation();root.click()}
 }
 const shell=element(stage,'div',fill);shell.innerHTML=backdrop()
 shell.style.isolation='isolate'
 const wide=element(stage,'div',fill),close=element(stage,'div',fill)
 function setup(el,isWide){
  el.innerHTML=`<div class="art panorama ${isWide?'wide':''}">${party(isWide?'wide':'close')}<div class="cast"></div></div>`
  return el.querySelector('.cast')
 }
 const swing=singer(setup(wide,true),images,'song2',true),star=actor(setup(close,false),images,true)
 const wind0=breeze(wide),wind1=breeze(close)
 const top=element(stage,'canvas',{...fill,zIndex:7})
 top.width=film?1920:1600;top.height=film?1080:900
 const title=SummerTitle.create(top,images.word,images.ribbon)
 const rays=element(stage,'div',{...fill,zIndex:6,background:'linear-gradient(112deg,transparent 34%,#b8fbff90 44%,#fff 49%,#fff 53%,#ffe4fd85 58%,transparent 68%)',opacity:0})
 let done=false
 return {root,resize,draw(t){
   if(done)return
   const hasScene=t<2.46,fade=smooth(2.88,3.2,t)
   outer.style.background=`rgba(224,245,255,${1-fade})`
   for(const el of [shell,wide,close])el.style.visibility=hasScene?'visible':'hidden'
   if(hasScene){
    const cut=smooth(.224,.405,t)
    const edge=-290+2190*cut
    wide.style.clipPath=`polygon(${edge+188}px 0, 2000px 0, 2000px 900px, ${edge-186}px 900px)`
    close.style.clipPath=`polygon(-200px 0, ${edge+240}px 0, ${edge-130}px 950px, -200px 950px)`
    if(cut<1){
      swing.draw(t+.25,1);wind0(t-.02)
      wide.firstChild.style.transform=`scale(${1+.037*smooth(0,.36,t)}) translateX(${-32*cut}px)`
    }
    if(cut>0){
      star.draw(t,t,1,[.4*Math.sin(3*t),-.28*Math.cos(3*t)],true);wind1(t-1.28,.85)
      close.firstChild.style.transform=`translate(${64*(1-cut)}px,${8*(1-cut)}px) scale(${1.035-.035*smooth(.34,1.22,t)})`
      close.firstChild.style.transformOrigin='69% 54%'
    }
    shell.style.transform=`scale(${1+.028*Math.pow(Math.sin(6*t),2)*smooth(0,.27,t)*(1-smooth(.42,1.34,t))})`
    rays.style.opacity=Math.min(1,Math.sin(cut*Math.PI)*1.75);rays.style.transform=`translateX(${edge-800}px)`
   }else rays.style.opacity=0
   title.draw(t)
 },destroy(){
   if(done)return;done=true;ob.disconnect();swing.destroy();star.destroy();title.destroy();root.remove()
 }}
}
function addHit(parent,callback,pose){
 const b=element(parent,'button',{...fill,pointerEvents:'auto',cursor:'pointer',background:'none',outlineOffset:'-2px',border:0,padding:0,touchAction:'manipulation',zIndex:5,WebkitAppRegion:'no-drag'})
 b.type='button';b.title='点击晴歌，画心签名';b.setAttribute('aria-label','让晴歌画心签名')
 b.addEventListener('click',e=>{e.stopPropagation();callback()})
 const refresh=k=>b.style.clipPath=k==='signing'?'polygon(4% 91%,20% 64%,29% 46%,36% 34%,47% 43%,55% 26%,59% 11%,68% 5%,84% 11%,77% 27%,90% 40%,78% 57%,94% 76%,82% 91%,65% 84%,35% 98%,30% 81%,19% 98%)':'ellipse(21% 44% at 50% 50%)'
 refresh(pose)
 return refresh
}
// Web hosts own the whole DOM viewport. The native companion separately
// sizes its dedicated splash pane against the Windows work area.
function embeddedPremiere(parent,options){
 const layer=premiere(parent,options)
 layer.root.style.background='#071528'
 Object.assign(layer.video.style,{objectFit:'cover',objectPosition:'50% 50%',background:'#071528'})
 return layer
}
function drawingRate(intro,requested,idle){
 if(intro)return intro.independent?Math.min(requested,15):60
 return idle?12:requested
}
function mount(root,options={}){
 let opt={fps:30,amount:100,pose:'signing',active:true,reduced:matchMedia('(prefers-reduced-motion: reduce)').matches,launch:false,overlay:true,...options}
 let t=0,origin=null,last=-1,frame=0,dead=false,view,extra,images,intro=null,started=null,signAt=-1,stopTime=0,command='',locked=false,staticDrawn=false
 let target=[0,0],look=[0,0],currentPose='',op=0
 const holder=element(root,'div',{...fill,overflow:'visible'})
 const zone=holder.attachShadow({mode:'open'}),layers=element(zone,'div',fill)
 const hit=addHit(zone,()=>opt.onTap?opt.onTap():sign(),opt.pose)
 const move=e=>{
  if(!opt.active)return
  const r=holder.getBoundingClientRect()
  target=[Math.max(-1,Math.min(1,(e.clientX-r.left)/Math.max(1,r.width)*2-1)),Math.max(-1,Math.min(1,(e.clientY-r.top)/Math.max(1,r.height)*2-1))]
 }
 function choose(k){
  if(currentPose===k)return
  currentPose=k;hit(k)
  if(extra)extra.destroy();extra=null
  view.layer.style.display=k==='signing'?'block':'none'
  if(k!=='signing')extra=singer(layers,images,k,opt.hi)
  staticDrawn=false
 }
 const onEsc=e=>{if(e.key==='Escape'&&intro)skip()}
 function skip(){
  if(!intro)return
  intro.destroy();intro=null;started=null;api.playing=false;window.removeEventListener('keydown',onEsc,true)
  if(opt.active&&!dead){last=-1;wake()}
  opt.onEnd?.()
 }
 function play(){
  if(dead)return
  if(!api.ready){command='play';return}
  if(intro)return
  if(opt.reduced&&!opt.film){opt.onEnd?.();return}
  const parent=opt.parent||document.body
  if(opt.manual||opt.film){
   intro=movie(parent,images,!!opt.film)
   Object.assign(intro.root.style,{position:opt.parent?'absolute':'fixed',pointerEvents:'auto'})
  }else{
   intro=embeddedPremiere(parent,{finish:(reason,q)=>{
     api.lastShow={reason,...q}
     skip()
   },onWarm:()=>{staticDrawn=false;last=-1;wake()}})
  }
  started=null;api.playing=true;signAt=-1
  if(!opt.film){
   intro.root.style.cursor='pointer'
   intro.root.title='点击跳过开屏'
   intro.root.addEventListener('click',skip)
   window.addEventListener('keydown',onEsc,true)
  }
  if(!intro.independent)intro.draw(0)
  wake()
 }
 function sign(){
  if(dead)return
  if(!api.ready){command='sign';return}
  if(intro)skip()
  if(signAt!==-1&&t-signAt<.16)return
  signAt=t;api.signatures++;staticDrawn=false
  choose('signing');last=-1;wake()
 }
 function draw(t0,age,dt=1/30){
  const amount=Math.min(1.3,Math.max(0,opt.amount/100))
  if(age>=4.15&&!opt.manual){signAt=-1;age=-1}
  const k=age>=0?'signing':opt.pose
  const step=1-Math.exp(-9.6*dt)
  for(let j=0;j<2;j++)look[j]+=(target[j]-look[j])*step
  choose(k)
  api.pose=k
  let freeze=(opt.reduced||amount===0)&&age<0
  if(freeze&&staticDrawn)return
  if(extra)extra.draw(t0,freeze?0:amount)
  else view.draw(t0,age,freeze?0:amount,look,false,opt.reduced)
  staticDrawn=freeze;api.frames++
  opt.onFrame?.(t0,age)
 }
 function tick(ms){
  frame=0
  if(dead||!api.ready||document.hidden||(!opt.active&&!intro))return
  if(origin==null)origin=ms
  if(intro&&!intro.independent&&!opt.hold){
   if(started===null)started=Math.max(ms,performance.now())
   const e=Math.max(0,(ms-started)/1000)
   if(e>=3.20)skip();else intro.draw(e)
  }
  if(intro?.independent&&intro.video.currentTime<4.6&&api.frames){last=-1;return}
  const fps=drawingRate(intro,opt.fps,!document.hasFocus()&&signAt<0&&!opt.foreground)
  if(last<0||ms-last>=1000/fps-1.3){
   const dt=last<0?0:Math.min(.25,(ms-last)*.001);last=ms;t+=dt
   if(!intro||started===null||ms-started>2310||!api.frames)draw(t,signAt<0?-1:t-signAt,dt)
  }
  if(!staticDrawn||intro||signAt>=0)wake()
 }
 function wake(){if(!frame&&!dead&&!opt.manual)frame=requestAnimationFrame(tick)}
 function resume(){if(!document.hidden){last=-1;wake()}}
 function configure(next){
  if(dead)return
  Object.assign(opt,next);staticDrawn=false
  if(opt.reduced&&intro)skip()
  if(!opt.active){if(intro)skip();last=-1}
  else wake()
 }
 function destroy(){
   if(dead)return;dead=true;api.ready=false
   if(frame)cancelAnimationFrame(frame)
   if(intro){intro.destroy();intro=null}
   window.removeEventListener('keydown',onEsc,true);document.removeEventListener('visibilitychange',resume)
   window.removeEventListener('pointermove',move)
   extra?.destroy();view?.destroy();holder.remove()
 }
 const api={ready:false,playing:false,signatures:0,frames:0,sign,play,skip,configure,destroy,
  present(){opt.hold=false;started=null;wake()},
  seek(sec,age=-1){if(!opt.manual||!api.ready)return false
    t=sec;draw(t,age);if(intro)intro.draw(sec);return true},
  get holder(){return holder}
 }
 document.addEventListener('visibilitychange',resume);window.addEventListener('pointermove',move,{passive:true})
 api.loading=prepare().then(im=>{
  if(dead)return
  images=im;view=actor(layers,images,!!opt.hi)
  api.gpu=view.rig.gpu;api.triangles=view.rig.triangles||0;api.ready=true
  draw(0,-1)
  if(command==='sign')sign();else if(command==='play'||opt.launch)play()
  opt.onStatus?.({ready:true,gpu:api.gpu})
  if(!dead)wake()
 }).catch(e=>{api.error=String(e);console.error(e);api.ready=false;opt.onStatus?.({ready:false,gpu:false,error:String(e)});if(intro)skip();else opt.onEnd?.()})
 return api
}
return {assets,mount,prepare,breeze}
})()
