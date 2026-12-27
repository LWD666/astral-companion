// Physical pixels from our composition controller. No sampling the desktop or host.
(()=>{
 'use strict'
 const img=SummerPlayer.assets
 const scene=document.createElement('div'), anchor=document.getElementById('anchor')
 scene.id='coast';scene.hidden=true;scene.setAttribute('aria-hidden','true')
 const stage=document.createElement('div')
 stage.id='festival';stage.innerHTML=balloon(1,22,0,51,-7,2)+balloon(2,54,17,37,13,1)+
   balloon(0,2,76,28,-16,1)+ticket(0,12,117,63,-17,2)
 const veil=document.createElement('div')
 veil.id='shore'
 const sun=document.createElement('div');sun.id='sunlit';sun.hidden=true
 const glint=document.createElement('div');glint.id='drift'
 for(let i=0;i<15;i++){
   const strip=document.createElement('i')
   strip.style.cssText='left:'+((19+53*i)%91+3)+'%;top:'+((81*i+18)%87+4)+'%;--a:'+((39*i)%177)+'deg;--d:'+(-i*1.44)+'s;--s:'+(i%3*.25+.62)+';background:'+['#fff8ac','#ffd4fc','#ceffff','#fff'][i%4]
   glint.appendChild(strip)
 }
 veil.style.backgroundImage=sun.style.backgroundImage='url("'+img.beach+'")'
 const backdrop=document.createElement('div')
 backdrop.id='backdrop';backdrop.append(veil,sun)
 scene.append(backdrop,glint,stage);anchor.before(scene)
 for(const node of stage.children){
  const style=node.style
  for(const key of ['left','width']) style[key]=parseFloat(style[key])+'%'
  style.top=(parseFloat(style.top)/1.7)+'%'
  style.setProperty('--tilt',style.transform);style.transform=''
 }
 const clamp=(v,lo=0,hi=1)=>Math.max(lo,Math.min(hi,v))
 const ramp=x=>{x=clamp(x);return x*x*(3-2*x)}
 const box=(node,x,y,w,h)=>{Object.assign(node.style,{left:x+'px',top:y+'px',width:w+'px',height:h+'px'})}
 // The only background source is the same full-bleed beach. Reveal its colour
 // toward the stage and sea. Keep host chrome, editor and navigation legible.
 // Key the static matte by the window, not the conversation or actor motion.
 let litKey=''
 function setSunlight(rect,enabled){
    const [w,h]=rect.client,k=rect.scale,ed=rect.composer
    if(!enabled||!ed||rect.external||ed[0]<0||ed[2]>w||ed[2]-ed[0]<138*k){sun.hidden=true;return}
    const left=ed[0]-28*k, right=Math.max(ed[2]+23*k,rect.protectedRight)
    const offset=ed[0]+ed[2]-w
    const nav=offset>55*k?offset+22*k:0
    const span=left-nav
    const useLeft=offset>=-25*k && span>105*k && nav<.45*w
    const free=w-right
    if(!useLeft&&free<128*k){sun.hidden=true;return}
    sun.hidden=false
    const key=[w,h,k,left,right,nav].join('/')
    if(litKey===key)return
    const c=document.createElement('canvas')
    c.width=Math.ceil(w/8);c.height=Math.ceil(h/8)
    const g=c.getContext('2d'),a=g.createImageData(c.width,c.height)
    const bell=z=>Math.exp(-z*z)
    const bw=Math.max(w,h*1672/941),bh=bw*941/1672
    for(let j=0;j<c.height;j++){
      const y=(j+.5)*h/c.height,v=y/h
      const header=ramp((y-83*k)/(.16*h))
      if(!header)continue
      const concert=bell((v-.601)/.224), surf=bell((v-.856)/.118)
      const summer=bell((v-.585)/.221)
      // Project the stage's own LED panel through background-size:cover.
      // In a narrow gutter illuminate its lights only, not a vertical stripe.
      const panel=bell(((y+.52*(bh-h))/bh-.615)/.103)
      for(let i=0;i<c.width;i++){
        const x=(i+.5)*w/c.width
        let light=0
        if(useLeft && x<left && x>nav){
          const t=(left-x)/span
          if(nav>0){
            const origin=(x+.5*(bw-w))/bw
            light=.78*panel*bell((origin-.251)/.113)*Math.sin(Math.PI*t)**2
          }else{
            const rays=ramp(t/(.95-.36*concert+.1*surf))
            const palm=bell((v-.302+.18*x/w)/.132)
            light=rays*(.15+.54*concert+.23*palm+.095*surf)+.115*panel*ramp(1.8*t)
          }
        }else if(free>128*k && x>right){
          const t=(x-right)/free
          const sky=ramp(t/(1.025-.66*summer-.38*surf))
          const clouds=bell((v-.35+.19*t)/.16)
          light=sky*(.24+.635*summer+.48*surf+.244*clouds)
        }
        a.data[(j*c.width+i)*4+3]=Math.round(255*clamp(header*light))
      }
    }
    g.putImageData(a,0,0)
    sun.style.maskImage='url('+c.toDataURL('image/png')+')'
    litKey=key
 }
 // The composer already has an opaque native surface. Let it show through
 // instead of drawing the beach over small text in the entry field.
 let entryKey='',entryMatte=''
 function clearTyping(rect){
    const [w,h]=rect.client,k=rect.scale,c=rect.composer
    if(!c||c[1]<.48*h||c[3]<=c[1]||c[0]<0||c[2]>w||c[3]>h)return ''
    const key=[w,h,k,...c].join('/')
    if(key===entryKey)return entryMatte
    const a=document.createElement('canvas')
    a.width=Math.ceil(w/5);a.height=Math.ceil(h/5)
    const g=a.getContext('2d')
    g.scale(a.width/w,a.height/h)
    g.fillRect(0,0,w,h)
    const pad=13*k, x=c[0]-pad, y=c[1]-9*k
    const width=c[2]-c[0]+2*pad, height=Math.min(h-12*k,c[3]+51*k)-y
    if(height<22*k)return ''
    g.globalCompositeOperation='destination-out'
    g.fillStyle='rgba(0,0,0,.64)'
    g.beginPath();g.roundRect(x,y,width,height,18*k);g.fill()
    entryKey=key;entryMatte='url('+a.toDataURL('image/png')+')'
    return entryMatte
 }
 function mask(rect,daylight){
    const [w,h]=rect.client,[x,y,aw,ah]=rect.actor,k=rect.scale
    const m=rect.popup
    const clear=daylight&&!rect.external?clearTyping(rect):''
    backdrop.style.maskImage=clear||'none'
    scene.style.maskImage=m?'linear-gradient(black,black),linear-gradient(black,black)':'none'
    scene.style.maskSize=m?'100% 100%, '+(m[2]-m[0]+12*k)+'px '+(m[3]-m[1]+12*k)+'px':'100% 100%'
    scene.style.maskPosition=m?'0 0, '+(m[0]-6*k)+'px '+(m[1]-6*k)+'px':'0 0'
    scene.style.maskComposite='exclude';scene.style.maskRepeat='no-repeat'
    const data=rect.reading||[rect.protectedRight-10*k,0,h]
    const hide=[]
    const bounds=rect.starts
    const front=rect.front
    const featherX=front?clamp(aw*.031,9*k,16*k):clamp(aw*.059,14*k,31*k)
    const featherY=front?clamp(ah*.028,7*k,12*k):clamp(ah*.07,12*k,23*k)
    const pad=front?2*k:4*k
    for(let i=0;i<data.length;i+=3){
       const left=(bounds?.[i/3]||0)-pad
       const right=Math.min(rect.protectedRight,data[i]+pad)
       if(data[i]&&right+featherX>x&&left-featherX<x+aw&&data[i+1]-featherY-4*k<y+ah&&data[i+2]+featherY+4*k>y)
          hide.push([left,right,data[i+1]-pad,data[i+2]+pad])
    }
    if(rect.external||(!hide.length&&!front)){anchor.style.maskImage='none';return}
    // Distances are local to each occupied patch. Never extend a single
    // button into a column through the knees, hem or shoes below it.
    const c=document.createElement('canvas')
    c.width=Math.ceil(aw/3);c.height=Math.ceil(ah/3)
    const g=c.getContext('2d'),a=g.createImageData(c.width,c.height)
    const dx=aw/c.width,dy=ah/c.height,inner=daylight?6:16
    for(let n=3;n<a.data.length;n+=4)a.data[n]=255
    for(const [left,right,top,bottom] of hide){
       const i0=Math.max(0,Math.floor((left-featherX-x)/dx)),i1=Math.min(c.width,Math.ceil((right+featherX-x)/dx))
       const j0=Math.max(0,Math.floor((top-featherY-y)/dy)),j1=Math.min(c.height,Math.ceil((bottom+featherY-y)/dy))
       for(let j=j0;j<j1;j++){
          const py=y+(j+.5)*dy,ry=Math.max(0,top-py,py-bottom)/featherY
          for(let i=i0;i<i1;i++){
             const px=x+(i+.5)*dx,rx=Math.max(0,left-px,px-right)/featherX
             const at=(j*c.width+i)*4+3
             const f=ramp(Math.sqrt(rx*rx+ry*ry))
             a.data[at]=Math.min(a.data[at],Math.round(inner+(255-inner)*f))
          }
       }
    }
    g.putImageData(a,0,0)
    // A seated pose can extend behind the foreground input card. Punch out
    // the whole rounded surface, including its controls and lower toolbar.
    if(front){
       const [l,t,r,b]=front
       g.save();g.scale(1/dx,1/dy);g.globalCompositeOperation='destination-out'
       g.beginPath();g.roundRect(l-x-2,t-y-2,r-l+4,b-t+4,18*k);g.fill();g.restore()
    }
    anchor.style.maskImage='url('+c.toDataURL('image/png')+')'
    anchor.style.maskSize='100% 100%'
 }
 let previous='',placed=false,lastSeat=null,settle=null
 // Contract immediately to clear new text. Ease back from the previous
 // footprint only when the free margin grows. Never animate a hard cutoff.
 function reframe(cfg,rect){
    const [x,y,w,h]=rect.actor
    const before=lastSeat
    const canMove=cfg.active&&cfg.foreground&&cfg.pose==='signing'&&!rect.popup&&!rect.external&&
       !cfg.focus&&!cfg.reduced&&cfg.amount>0&&typeof anchor.animate==='function'
    lastSeat=canMove?rect:null
    if(!canMove||!before||String(rect.client)!==String(before.client)){
       settle?.cancel();settle=null;return
    }
    const [a,b,c,d]=before.actor
    if(x===a&&y===b&&w===c&&h===d)return
    settle?.cancel();settle=null
    if(rect.front||before.front||w<=c*1.055||Math.abs(a+c-x-w)>12*rect.scale||Math.abs(b+d-y-h)>22*rect.scale)return
    settle=anchor.animate([
       {transformOrigin:'0 0',transform:'translate('+(a-x)+'px,'+(b-y)+'px) scale('+(c/w)+','+(d/h)+')'},
       {transformOrigin:'0 0',transform:'none'}
    ],{duration:240,easing:'cubic-bezier(.2,.76,.23,1)'})
 }
 const player=SummerPlayer.mount(anchor,{launch:false,active:false,hi:true})
 const configure=player.configure
 player.configure=cfg=>{
    const rect=cfg.layout
    if(rect){
       const [w,h]=rect.client,[x,y,aw,ah]=rect.actor,k=rect.scale
       box(anchor,x,y,aw,ah);reframe(cfg,rect);placed=true
       const edge=rect.protectedRight
       const width=clamp(w-edge-14*k,1,Math.min(310*k,.255*h,Math.max(80*k,(y-75*k)/1.46)))
       scene.hidden=!cfg.scene||rect.external
       const day=cfg.daylight===true
       const id=day+JSON.stringify(rect)
       if(previous!==id){mask(rect,day);previous=id}
       if(!scene.hidden){
         const height=width*1.7
         const top=clamp((y-height)/2,61*k,.18*h)
         box(stage,edge+(w-edge-width)*.54,top,width,height)
         box(glint,edge,65*k,Math.max(0,w-edge),h-100*k)
         stage.hidden=!!rect.popup||width<89*k||y<top+.57*height||cfg.focus
         stage.lastElementChild.hidden=(y<top+height*.81)
         glint.hidden=!!rect.popup||cfg.focus
         const depth=clamp(cfg.depth/100)
         setSunlight(rect,day&&!cfg.focus&&depth>0)
         sun.style.opacity=String(.93*depth)
         // Screen the base with a single cyan sampled from the beach palette.
         // No black scrim, panel shadow or colour filter on the character.
         veil.classList.toggle('aqua',day&&!cfg.focus)
         veil.style.opacity=String((day?Math.min(.157,.177*depth):.096*depth)*(cfg.focus?.58:1))
         stage.style.opacity=String((day?.92:1)*depth);glint.style.opacity=String(.72*depth)
         scene.classList.toggle('still',!cfg.active||cfg.reduced||!cfg.foreground||cfg.amount===0||cfg.fps===15)
       }
       anchor.style.opacity=String(cfg.opacity/100)
    }else if(cfg.active===false){scene.hidden=true;placed=false;lastSeat=null;settle?.cancel();settle=null}
    anchor.hidden=!placed
    configure(cfg)
 }
 anchor.hidden=true
 window.Robin=player
})()
