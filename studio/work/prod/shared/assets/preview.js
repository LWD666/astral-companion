(() => {
  'use strict';
  const $=id=>document.getElementById(id);
  $('skin-name').textContent=globalThis.AstralName;
  const query=new URLSearchParams(location.search),body=document.body;
  const host=window.chrome?.webview, overlay=!!host&&query.has('overlay');
  const manual=query.has('manual'),film=query.has('film');
  const media=matchMedia('(prefers-color-scheme: dark)');
  const key='astral.firefly.22', {panel,normalize,defaults}=AstralSettings;
  let prefs={...defaults,theme:'dark'},previous='companion';
  if(!overlay&&!manual&&!film){try{prefs=normalize(JSON.parse(localStorage.getItem(key))||prefs)}catch{}}
  if(film)prefs={...prefs,mode:'gallery',amount:100,size:100};
  let resting=false,dark=true,opened=innerWidth>920,update,layoutBox;
  // Only presentation timings from this app. A bounded buffer in RAM allows
  // the user to check frame pacing on demand, without recording the client.
  let first=0,prev=0,total=0,notified=false;
  const timing=new Float32Array(8192);
  function present(st){
    const now=performance.now();
    if(prev)timing[(total++)&8191]=now-prev;else first=now;
    prev=now;
    if(!notified){notified=true;host.postMessage('painted')}
  }
  function resetStats(){first=prev=total=0}
  function stats(){
    const data=Array.from(timing.subarray(0,Math.min(total,8192))).sort((a,b)=>a-b);
    const n=data.length,fix=x=>Number((x||0).toFixed(3));
    const q=p=>fix(data[Math.floor(p*n)]);
    const gl=stage.gl;
    return {frames:stage.frames,interv:n,cadence:fix(1000*n/data.reduce((a,v)=>a+v,0)||0),span:fix((prev-first)*.001),
      p50:q(.5),p95:q(.95),p99:q(.99),max:fix(data.at(-1)),over50:data.filter(v=>v>50.1).length,
      active:stage.visible,hidden:document.hidden,limited:stage.slow.matches,cap:prefs.fps,
      resolution:[stage.canvas.width,stage.canvas.height],gl:gl.getError(),dpr:devicePixelRatio,view:[innerWidth,innerHeight]};
  }
  const stage=new AstralStage($('actor'),AstralAtlas,{manual,frame:overlay?present:null,
    seed:manual?4237:undefined,error:fail});
  function fail(e){
    $('status').textContent='加载失败 · '+e.message;
    if(host)host.postMessage('error');
    console.error(e);
  }
  function layout(){
    const was=body.classList;
    dark=prefs.theme==='dark'||(prefs.theme==='auto'&&media.matches);
    if(!overlay&&!query.has('clean')&&!film){
      const next=dark?'night':'dawn';
      if(body.dataset.sky!==next){body.dataset.sky=next;
        body.style.setProperty('--sky','url("'+AstralSky[next]+'")');}
    }
    was.toggle('light',!dark);was.toggle('overlay',overlay);was.toggle('film',film);
    was.toggle('gallery',prefs.mode==='gallery'&&!overlay);
    was.toggle('focus',prefs.mode==='focus');was.toggle('free',!opened);
    was.toggle('clean',query.has('clean'));was.toggle('nostars',!prefs.particles);
    $('actor').style.visibility=prefs.visible?'visible':'hidden';
    $('scene').style.visibility=prefs.visible?'visible':'hidden';
    let d=Math.min(innerHeight,$('scene').clientWidth);
    let sz=prefs.mode==='focus'?Math.min(275,d*.38):d*(opened&&!film&&prefs.mode!=='gallery'?.935:.98);
    $('scene').style.setProperty('--width',Math.round(Math.min(sz*prefs.size/100,d*1.065))+'px');
    const shift=prefs.anchor==='top'?-1:prefs.anchor==='bottom'?1:0;
    $('scene').style.transform=overlay?'none':'translate('+-prefs.offset+'px,'+Math.round(shift*Math.max(0,(innerHeight-sz*prefs.size/100)/2-12))+'px)';
    if(overlay&&layoutBox){
      // Geometry already arrives in physical (not CSS) monitor pixels.
      // Reading a larger framebuffer wastes fill rate with no extra display pixels.
      stage.events.width=layoutBox.actor[2];stage.events.height=layoutBox.actor[3];
      AstralAmbient.draw(layoutBox,prefs,dark);
    }
    stage.events.hold=resting;
    stage.set(prefs,prefs.visible,dark);
  }
  function configure(next){
    if(next.mode==='gallery'&&prefs.mode!=='gallery')previous=prefs.mode;
    prefs=normalize(next);update?.(prefs);
    if(!manual&&!film&&!overlay){
      try{localStorage.setItem(key,JSON.stringify({...prefs,mode:prefs.mode==='gallery'?previous:prefs.mode}))}catch{}
    }
    layout();
  }
  $('tune').onclick=()=>{opened=!opened;layout()};
  $('leave').onclick=()=>configure({...prefs,mode:previous});
  if(!overlay)document.addEventListener('keydown',e=>{if(e.key==='Escape'&&prefs.mode==='gallery')$('leave').click()});
  if(!overlay)update=panel($('controls'),prefs,configure,{desktop:true});
  if(overlay){
    host.addEventListener('message',e=>{
      if(e.data?.mode){
        // Keep the last composited pose while covered, with no render loop.
        if(resting!==!!e.data.rest)resetStats();
        resting=!!e.data.rest;
        layoutBox=e.data.geometry;
        if(!prefs.visible||prefs.fps!==e.data.fps||!e.data.visible)resetStats();
        if(!e.data.visible)notified=false;
        configure(e.data);
      }
    });
    globalThis.presentation={stats,resetStats};
    prefs.visible=false;
  }
  if(!overlay&&!film&&!manual){
    let last=performance.now(),count=0;
    setInterval(()=>{let now=performance.now();$('status').textContent=!stage.ready?$('status').textContent:
      !prefs.visible?'已隐藏':!stage.scheduled?'静态 · WebGL 2':
      'WebGL 2   ·   '+((stage.frames-count)*1000/(now-last)).toFixed(1)+' FPS';
      last=now;count=stage.frames},2000);
  }
  addEventListener('resize',layout);media.addEventListener('change',layout);
  addEventListener('pagehide',e=>{if(!e.persisted)stage.destroy()});
  if(!overlay)window.preview={stage,configure,get prefs(){return prefs}};
  layout(); stage.load().then(()=>{
    if(host)host.postMessage('ready');
    if(manual)stage.render(0);
    body.dataset.ready='true';
  }).catch(fail);
})();
