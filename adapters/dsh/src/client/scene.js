function mountScene(root,model) {
  const theme=new FireflyBackdrop();
  const canvas=document.createElement('canvas');
  canvas.style.setProperty('background','transparent','important');
  Object.assign(canvas.style,{position:'absolute',pointerEvents:'none',display:'block',
    transition:matchMedia('(prefers-reduced-motion: reduce)').matches?'none':
      'opacity 180ms ease'});
  root.appendChild(canvas);
  let dark=false, layout, previous, start=null, count=0, stopped=false;
  const {read,update}=model;
  const stage=new FireflyStage(canvas,FireflyAtlas,{
    settings:{},
    capacity:maxTextureSize=>update({maxTextureSize}),
    lost:()=>update({webgl2:'lost',measured:0,losses:read().losses+1}),
    restored:()=>update({restores:read().restores+1}),
    status:webgl2=>{start=null;count=0;update({webgl2,measured:0});},
    error:webgl2=>update({webgl2,measured:0}),
    frame:()=>{
      const now=performance.now();
      if(start===null){start=now;return;}
      count++;
      if(now-start>=1000){
        const measured=Math.round(count*1000/(now-start));
        start=now;count=0;update({measured});
      }
    }
  });
  const refresh=()=>{
    const s=read();
    if(stopped||!s.visible||!layout)return;
    const key=[s.scale,s.margin,s.scene,s.mode,s.immersion,s.amount,s.fps,s.link,s.state,dark,layout.quiet].join('|');
    if(key===previous)return;
    previous=key;
    const night=s.mode==='native'?dark:s.mode==='night';
    theme.set(s.scene&&s.mode!=='native'?s.mode:null,s.immersion,update);
    stage.set({mode:'companion',visible:true,hourglass:true,particles:true,lights:true,
      amount:s.amount,fps:s.fps,phase:s.link?s.state:'idle',opacity:layout.quiet?24:100},
      true,night);
  };
  const adapter=new DshLayoutAdapter(root,read,(rect,isDark)=>{
    layout=rect;dark=isDark;
    theme.dock(rect);
    const {x,y,w,h,fade,quiet}=rect;
    const edge=(fade*100).toFixed(1);
    Object.assign(canvas.style,{left:x+'px',top:y+'px',width:w+'px',height:h+'px',
      maskImage:fade&&!quiet?'linear-gradient(90deg,rgba(0,0,0,.17) '+edge+'%, black '+Math.min(57,+edge+7)+'%)':'none'});
    canvas.style.clipPath=rect.corner?'polygon(46% 0,100% 0,100% 100%,0 100%,0 22%,46% 22%)':'none';
    canvas.style.visibility=rect.hidden?'hidden':'visible';
    refresh();
    update({dock:quiet?'compact':'normal',dark,width:Math.round(w)});
  });
  let last=read();
  const unsubscribe=model.subscribe(()=>{
    const s=read();
    if(last.scale!==s.scale||last.margin!==s.margin)adapter.refresh();
    last=s;
    refresh();
  });
  update({webgl2:'loading'});
  stage.load();
  return ()=>{
    if(stopped)return;
    stopped=true;unsubscribe();adapter.dispose();stage.destroy();theme.dispose();canvas.remove();
    canvas.width=canvas.height=1;
    update({webgl2:'off',measured:0,sky:'off',width:0});
  };
}
