function linkedPose(s) {
  if (!s.link) return s.pose;
  if (['thinking','running','tool'].includes(s.state)) return 'listen';
  if (s.state==='responding') return 'song2';
  if (s.state==='waiting') return 'idle';
  return s.pose;
}

// The card always sits in front of the legs, including its rounded corner.
// A separate soft mask only fades the small parts that would cross a line.
function seatMask(rect) {
  if(!rect.cut)return {clipPath:'none',mask:rect.fade?
    'linear-gradient(to right,#0001 0px,#0002 '+Math.max(0,rect.fade-13)+'px,black '+(rect.fade+18)+'px)':'none'};
  const {top:t,right:r,radius}=rect.cut;
  const w=Math.ceil(rect.w),h=Math.ceil(rect.h),a=Math.min(radius,r,h-t);
  const clipPath=r>0&&t<h?'path("M0 0 H'+w+' V'+h+' H'+r+' V'+(t+a)+' Q'+r+' '+t+' '+(r-a)+' '+t+' H0 Z")':'none';
  if(!rect.bands?.length)return {clipPath,mask:'none'};
  const stops=new Set([0,h]);
  for(const [y,b] of rect.bands){stops.add(y);stops.add(b)}
  const rows=[],boundaries=[...stops].sort((a,b)=>a-b);
  for(let i=1;i<boundaries.length;i++) {
    const y=boundaries[i-1],b=boundaries[i];
    let edge=0;
    for(const row of rect.bands)if(row[0]<b&&row[1]>y)edge=Math.max(edge,row[2]);
    const last=rows.at(-1);
    if(last&&last.edge===edge)last.bottom=b;
    else rows.push({top:y,bottom:b,edge});
  }
  const mask=rows.map(({top,bottom,edge})=>
    (edge?'linear-gradient(90deg,transparent '+edge+'px,black '+(edge+12)+'px)':'linear-gradient(black,black)')+
    ' 0 '+top+'px / 100% '+(bottom-top)+'px no-repeat').join(',');
  return {clipPath,mask};
}
function mountScene(root,model) {
  const {read,update}=model;
  const badge=document.createElement('div'),subject=document.createElement('div');
  badge.setAttribute('data-robin','actor');
  Object.assign(badge.style,{position:'absolute',pointerEvents:'none',visibility:'hidden',overflow:'hidden'});
  Object.assign(subject.style,{position:'absolute',pointerEvents:'none',userSelect:'none'});
  badge.appendChild(subject); root.appendChild(badge);
  const media=window.matchMedia('(prefers-reduced-motion: reduce)');
  let disposed=false,player,layout,lastOptions,sky,festival,request;
  let last=read();

  // One continuous daytime image, without a shaded reading lane.
  // A single backdrop runs continuously underneath the shell and both rails.
  function background(s) {
    if (s.mode==='native'||!s.scene||!s.visible) {
      if (sky) { sky.remove(); sky=null; festival?.remove();festival=null }
      update({sky:'off'});
      return;
    }
    if (!sky) {
      const el=sky=document.createElement('img');
      el.setAttribute('data-robin','beach'); el.setAttribute('aria-hidden','true');
      el.alt=''; el.draggable=false;
      Object.assign(el.style,{position:'fixed',inset:0,width:'100%',height:'100%',zIndex:-1,
        objectFit:'cover',objectPosition:'center bottom',pointerEvents:'none',userSelect:'none'});
      el.onload=()=>{if (!disposed && el===sky)update({sky:'ready'});};
      el.onerror=()=>{if (!disposed && el===sky)update({sky:'failed'});};
      document.body.prepend(el);
      el.src=SummerPlayer.assets.beach;
      if(SummerPlayer.assets.balls){
        festival=document.createElement('div');
        festival.setAttribute('data-robin','festival');festival.setAttribute('aria-hidden','true')
        festival.appendChild(document.createElement('i'))
        festival.style.setProperty('--robin-balls','url("'+SummerPlayer.assets.balls+'")')
        sky.after(festival)
      }
      update({sky:'loading'});
    }
    sky.style.opacity=String(s.immersion/100);
    if(festival)festival.style.opacity=String(s.immersion/100);
  }
  function position(rect,dark) {
    layout=rect;
    const {x,y,w,h,hidden,focus}=rect;
    Object.assign(badge.style,{left:x+'px',top:y+'px',width:w+'px',height:h+'px',
      visibility:hidden?'hidden':'visible',borderRadius:focus?'50%':'0',
      ...seatMask(rect),
      background:focus?'linear-gradient(145deg,#fcfbff,#96deff)':'transparent',
      boxShadow:focus?'0 0 0 1px #2564aa52,0 4px 10px #285b9522':'none'});
    badge.style.setProperty('corner-shape','round','important');
    // Focus uses the same cached signing pose, centered on the face instead of the legs.
    const width=hidden?300:focus?w*4.15:w;
    Object.assign(subject.style,{left:(focus?w*.5-width*.65:0)+'px',top:(focus?w*.5-width*.154:0)+'px',
      width:width+'px',height:width/1.5+'px'});
    update({dock:hidden?'hidden':focus?'focus':'normal',dark,width:hidden?0:Math.round(w)});
    refresh();
  }
  function flush() {
    if (!request || !player?.ready || disposed || document.hidden) return;
    if (request==='sign' && (!layout||layout.hidden||layout.focus))return;
    const action=request;
    request=null;
    if(action==='sign')player.sign();
    if(action==='play')player.play();
  }
  function refresh() {
    if(disposed||!layout)return;
    const s=read();
    const opts={active:!layout.hidden,reduced:media.matches,fps:s.fps,amount:s.amount,
      pose:layout.focus?'signing':linkedPose(s),overlay:true};
    const key=JSON.stringify(opts);
    if(key!==lastOptions){
      lastOptions=key;
      if(!player) {
        player=SummerPlayer.mount(subject,{
          ...opts,launch:false,onStatus:info=>{
            if(disposed)return;
            update({ready:!!info.ready,gpu:!!info.gpu,error:!!info.error});
            flush();
          }
        });
      } else player.configure(opts);
    }
    const hit=player?.holder?.shadowRoot?.querySelector('button');
    if(hit){
      const left=layout.hitInset??layout.fade;
      hit.style.clip=left?'rect(0px, auto, auto, '+Math.ceil(left)+'px)':'auto';
      hit.style.pointerEvents=layout.focus||layout.hidden?'none':'auto';
      hit.tabIndex=layout.focus||layout.hidden?-1:0;
    }
    if(player?.ready && !layout.hidden&&!layout.focus&&model.consumeLaunch()&&!request&&!media.matches)
      request='play';
    flush();
  }
  function sync() {
    const s=read(),old=last;
    last=s;
    if(disposed||!s.visible)return;
    if(old.scale!==s.scale||old.margin!==s.margin||old.mode!==s.mode)adapter.refresh();
    if(old.mode!==s.mode||old.immersion!==s.immersion||old.scene!==s.scene)background(s);
    refresh();
  }
  background(last);
  const adapter=new DshLayoutAdapter(root,read,position);
  const off=model.subscribe(sync);
  media.addEventListener('change',refresh);
  document.addEventListener('visibilitychange',refresh);
  return {
    request(action) {
      if(!['sign','play'].includes(action))return '';
      if(action==='play'&&media.matches)return '系统已开启减少动态效果，开屏已跳过。';
      model.consumeLaunch();
      request=action;
      flush();
      return request?'已排队，返回有足够留白的对话页后播放。':action==='sign'?'已重播签名':'已重播开屏';
    },
    destroy(){
      if(disposed)return;
      disposed=true; off(); adapter.dispose();
      media.removeEventListener('change',refresh);
      document.removeEventListener('visibilitychange',refresh);
      player?.destroy();
      sky?.remove();festival?.remove();badge.remove();
      update({ready:false,gpu:false,error:false,width:0,sky:'off',dock:'hidden'});
    }
  };
}
