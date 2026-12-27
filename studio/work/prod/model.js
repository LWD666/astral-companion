const {smooth}=SummerRig,clamp=x=>Math.max(0,Math.min(1,x))
const traceD='M172 231 C122 206 23 163 32 98 C38 52 85 50 132 114 C125 65 149 20 178 24 C232 24 190 166 172 231'
let instance=0
function autograph(wrap){
 const key='sr'+(++instance)+'-',d=document.createElement('div')
 d.innerHTML=inkShape.replaceAll('id="','id="'+key).replaceAll('href="#','href="#'+key).replaceAll('url(#','url(#'+key)
 const svg=d.firstChild;wrap.append(svg)
 Object.assign(svg.style,{position:'absolute',display:'block',overflow:'visible',width:'36.2%',left:'58.457%',top:'39.19%',pointerEvents:'none',filter:'drop-shadow(0 1px 2px #6a178246)'})
 const find=s=>svg.querySelector('#'+key+s)
 const ns='http://www.w3.org/2000/svg',mk=(p,tag,attrs)=>{const o=document.createElementNS(ns,tag);for(const a in attrs)o.setAttribute(a,attrs[a]);p.append(o);return o}
 const trace=mk(svg,'path',{d:traceD,stroke:'url(#'+key+'rose)','stroke-width':10,'stroke-linecap':'round',fill:'none'})
 const halo=trace.cloneNode(true);trace.before(halo);halo.setAttribute('stroke','#fffd');halo.setAttribute('stroke-width',14)
 const heart=find('heart'),sign=find('name'),touch=find('touch')
 svg.append(touch)
 const stars=Array.from({length:9},()=>mk(svg,'use',{href:'#'+key+'star'}))
 const len=trace.getTotalLength(),pts=Array.from({length:361},(_,i)=>trace.getPointAtLength(len*i/360))
 const pen=mk(svg,'circle',{r:5,fill:'white'})
 function stroke(id){
  const def=find(id),paths=def.getAttribute('d').match(/M[^M]+/g)
  const uses=[...sign.querySelectorAll('use')].filter(u=>u.getAttribute('xlink:href')==='#'+key+id)
  const strokes=uses.map(u=>{
    const group=document.createElementNS(ns,'g')
    for(const attr of u.attributes)if(!attr.name.endsWith('href'))group.setAttribute(attr.name,attr.value)
    u.replaceWith(group)
    return paths.map(d=>mk(group,'path',{d}))
  })
  const lengths=strokes[0].map(el=>el.getTotalLength()),total=lengths.reduce((n,v)=>n+v,0)
  return p=>{
    let rem=total*p,pt
    lengths.forEach((length,j)=>{
      const n=Math.max(0,Math.min(length,rem))
      if(rem>=0)pt=strokes[0][j].getPointAtLength(n)
      for(const row of strokes){let el=row[j];el.style.strokeDasharray=n+' '+(length+2);el.style.visibility=n<.01?'hidden':'visible'}
      rem-=length
    })
    return pt||{x:0,y:0}
  }
 }
 const first=stroke('robin'),second=stroke('tail'),spark=sign.lastElementChild
 let cache=''
 return (a,b,c,opacity,burst)=>{
  const pt=pts[Math.round(a*360)]
  const token=[a,b,c,opacity,burst].join('/')
  if(token!==cache){
   cache=token
   svg.style.opacity=opacity
   for(const shape of [trace,halo]){
    shape.style.strokeDasharray=(a*len)+' '+(len+5)
    shape.style.opacity=a>0&&a<1?1:0
   }
   heart.style.opacity=smooth(.95,1,a)
   sign.style.opacity=b>0?1:0
   spark.style.opacity=smooth(.8,1,b)
   touch.setAttribute('transform',`translate(${pt.x} ${pt.y}) rotate(12) scale(${1+burst*.86})`)
   touch.style.opacity=a>0?1:0
   let R=first(b),S=second(c),head=c>0?S:R
   pen.setAttribute('transform',sign.getAttribute('transform'))
   pen.setAttribute('cx',head.x);pen.setAttribute('cy',head.y);pen.style.opacity=(b>0&&c<1)?1:0
   for(let i=0;i<stars.length;i++){
    const theta=i*2.4,r=(i%2?75:127)*(1-burst)
    stars[i].setAttribute('transform',`translate(${172+Math.cos(theta)*r} ${231+Math.sin(theta)*r}) scale(${burst*(.32+.21*(i%3))})`)
    stars[i].style.opacity=burst
   }
  }
  return [1060+(pt.x-172)*.9424,623+(pt.y-231)*.9424]
 }
}
function element(parent,tag,style={}){
 const el=document.createElement(tag);Object.assign(el.style,style);parent.append(el);return el
}
const fill={position:'absolute',inset:'0',width:'100%',height:'100%',display:'block',pointerEvents:'none'}
function actor(wrap,images,hi=false){
 const layer=element(wrap,'div',fill)
 const c=element(layer,'canvas',fill)
 c.width=hi?1536:960;c.height=hi?1024:640
 let rig=SummerRig.create(c,images.signing),write=autograph(layer),broken=false
 const lost=e=>{e.preventDefault();broken=true},back=()=>{rig=SummerRig.create(c,images.signing);broken=false}
 c.addEventListener('webglcontextlost',lost);c.addEventListener('webglcontextrestored',back)
 return {layer,rig,draw(t,elapsed,amp=1,look=[0,0],intro=false,finished=false){
  const u=elapsed,st=finished||u<0
  let a=st||(!intro&&u<.14)?1:smooth(.19,1.24,u),b=st||(!intro&&u<.14)?1:smooth(1.25,2.11,u),d=st||(!intro&&u<.14)?1:smooth(1.89,2.62,u),alpha=st?1:1-smooth(0,.14,u)
  if(intro){a=smooth(.34,.70,u);b=smooth(.70,1.13,u);d=smooth(1.04,1.28,u)}
  const touch=intro?smooth(.29,.41,u):st?0:smooth(.06,.19,u)*(1-smooth(2.66,3.11,u))
  const burst=st?0:1-smooth(0,intro?.26:.52,Math.abs(u-(intro?.70:1.24)))
  const tip=write(a,b,d,(!intro&&u>=0&&u<.14)?alpha:1,burst)
  // Repeatable entrance, then random-looking asymmetric blinking on a 13.7 s clock.
  const cycle=t%13.7
  let blink=0;for(const m of [2.68,6.15,6.56,11.48])blink=Math.max(blink,1-smooth(.020,.119,Math.abs(cycle-m)))
  if(!st)blink=intro?0:(1-smooth(.01,.14,Math.abs(u-.18)))
  const kick=st?0:intro?smooth(.32,.51,u)*(1-smooth(.78,1.6,u)):smooth(.02,.35,u)*(1-smooth(1.22,2.75,u))
  if(!broken)rig.draw({t,tip,contact:touch,amt:amp,blink:blink*Math.min(1,amp*2),look,kick})
 },destroy(){
 c.removeEventListener('webglcontextlost',lost);c.removeEventListener('webglcontextrestored',back);rig.destroy();layer.remove()
 }}
}
function singer(wrap,images,k,hi){
 const canvas=element(wrap,'canvas',{...fill,objectFit:'contain'})
 canvas.width=hi?900:548;canvas.height=Math.round(canvas.width*images[k].naturalHeight/images[k].naturalWidth)
 const mesh=SummerHoop.create(canvas,images[k],k,images)
 return {layer:canvas,draw:(t,a)=>mesh.draw(t,a),destroy(){mesh.destroy();if(mesh.mode==='webgl2')canvas.getContext('webgl2')?.getExtension('WEBGL_lose_context')?.loseContext();canvas.remove()}}
}
