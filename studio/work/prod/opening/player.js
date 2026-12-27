// The desktop splash is just one silent video layer. No rig or canvas needed here.
function premiere(parent,{native=false,src='robin.mp4',onStage,onWarm,onFade,finish}={}){
  const root=document.createElement('div')
  const video=document.createElement('video')
  const style=root.style
  root.dataset.astralPremiere='robin'
  Object.assign(style,{position:'fixed',inset:'0',zIndex:'2147483500',overflow:'hidden',
    opacity:'0',pointerEvents:'none',cursor:'pointer',userSelect:'none',willChange:'opacity',
    background:native?'transparent':'#0a2037ed',isolation:'isolate',WebkitAppRegion:'no-drag'})
  root.setAttribute('aria-label','知更鸟 · 夏日首演')
  video.muted=true;video.defaultMuted=true;video.playsInline=true
  video.preload='auto';video.disablePictureInPicture=true;video.disableRemotePlayback=true
  video.controls=false;video.loop=false;video.tabIndex=-1
  Object.assign(video.style,{display:'block',position:'absolute',inset:'0',width:'100%',height:'100%',
    objectFit:'contain',background:'transparent',pointerEvents:'none',maxWidth:'none',maxHeight:'none'})
  root.appendChild(video);parent.appendChild(root)
  if(!native){
    const button=document.createElement('button');button.type='button'
    button.append('跳过  ›')
    Object.assign(button.style,{position:'absolute',right:'18px',top:'16px',border:'1px solid #fff7',
      background:'#10284d66',color:'white',font:'14px "Microsoft YaHei UI",sans-serif',
      padding:'6px 16px',cursor:'pointer',borderRadius:'24px',WebkitAppRegion:'no-drag'})
    root.appendChild(button)
  }
  let dead=false,begun=false,ended=false,warm=false,fading=false,timer=0,cb=0,frames=0,maxGap=0,prev=0,shownAt=0,first=-1,stalls=0
  let fade=null,stage=false
  function arm(ms){clearTimeout(timer);timer=setTimeout(()=>end('timeout'),ms)}
  function remove(){
    if(dead)return
    dead=true;api.playing=false
    clearTimeout(timer)
    if(cb&&video.cancelVideoFrameCallback)video.cancelVideoFrameCallback(cb)
    if(fade)fade.cancel()
    video.onloadeddata=video.oncanplay=video.onended=video.onerror=video.ontimeupdate=video.onwaiting=null
    video.pause();video.removeAttribute('src');video.load()
    root.remove()
  }
  function quality(){
    const data=video.getVideoPlaybackQuality?.()||{}
    return {total:data.totalVideoFrames||frames,dropped:data.droppedVideoFrames||0,
      callbacks:frames,first,maxGap,stalls,warm,fading,elapsed:Math.round(performance.now()-shownAt),duration:video.duration||0}
  }
  function end(reason){
    if(dead||ended)return
    ended=true
    const result=quality()
    remove()
    finish?.(reason,result)
  }
  function progress(t){
    if(dead||!begun||!Number.isFinite(t))return
    if(!stage&&t>=2.05){stage=true;onStage?.()}
    const remaining=video.duration-t
    if(!warm&&remaining<=2.30){
      warm=true
      onWarm?.()
    }
    if(!fading&&remaining<=.64){
      fading=true
      onFade?.()
      const ms=Math.max(80,Math.min(640,remaining*1000-20))
      if(root.animate)fade=root.animate([{opacity:1},{opacity:0}],{duration:ms,easing:'cubic-bezier(.4,.03,.2,1)',fill:'forwards'})
      else{style.transition='opacity '+ms+'ms ease';style.opacity='0'}
    }
  }
  function sample(now,meta){
    if(dead)return
    if(first<0)first=Math.round(now-shownAt)
    if(prev)maxGap=Math.max(maxGap,Math.round(now-prev))
    prev=now;frames++
    progress(meta.mediaTime)
    cb=video.requestVideoFrameCallback(sample)
  }
  function present(){
    if(!api.ready||begun||dead)return false
    begun=true;shownAt=performance.now()
    style.opacity='1';style.pointerEvents='auto';arm(10500)
    if(video.requestVideoFrameCallback)cb=video.requestVideoFrameCallback(sample)
    video.play().catch(()=>end('blocked'))
    return true
  }
  const api={root,video,ready:false,playing:true,independent:true,present,quality,destroy:remove}
  video.onerror=()=>end('decode')
  video.onwaiting=()=>{if(begun&&video.currentTime>.08)stalls++}
  video.ontimeupdate=()=>progress(video.currentTime)
  video.onended=()=>{
    if(dead)return
    if(!fading){progress(video.duration);clearTimeout(timer);timer=setTimeout(()=>end('done'),95)}
    else end('done')
  }
  video.onloadeddata=video.oncanplay=()=>{
    if(dead||api.ready||video.readyState<3||!video.videoWidth||!(video.duration>0))return
    api.ready=true
    // Prepare the decoded first frame before making the non-activating native pane visible.
    if(native)style.opacity='1'
    else present()
  }
  arm(5500);video.src=src;video.load()
  return api
}
