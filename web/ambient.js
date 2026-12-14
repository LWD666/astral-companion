/* Offline-only WebView2 composition surface. No framebuffer readback, no desktop capture.
   Only window, editor, transient menu and right margin geometry arrive here. A
   continuous field preserves fine edges of the wings as the conversation scrolls. */
(()=>{
 'use strict';
 const clamp=(x,a,b)=>Math.min(b,Math.max(a,x));
 const image=(w,h)=>{
   const unit=4,c=document.createElement('canvas');
   c.width=Math.ceil(w/unit);c.height=Math.ceil(h/unit);
   const g=c.getContext('2d');
   g.scale(c.width/w,c.height/h);
   return [g,()=>c.toDataURL('image/png')];
 };
 const mask=(g,a,b,stops,w,h)=>{
   const t=g.createLinearGradient(a,0,b,0);
   for(let [x,v] of stops)t.addColorStop(clamp((x-a)/(b-a),0,1),'rgba(0,0,0,'+v+')');
   g.fillStyle=t;g.fillRect(a,0,w,h);
 };
 // Signed distance to a rounded box. The fully protected interior blends into the
 // wing continuously over the surrounding margin. Inputs are physical pixels.
 function fade(px,py,box,r,soft){
   const [l,t,bx,by]=box;
   const dx=Math.abs(px-(l+bx)/2)-(bx-l)/2+r;
   const dy=Math.abs(py-(t+by)/2)-(by-t)/2+r;
   const d=Math.hypot(Math.max(0,dx),Math.max(0,dy))+Math.min(Math.max(dx,dy),0)-r;
   return smooth(d/soft);
 }
 function smooth(t){t=clamp(t,0,1);return t*t*(3-2*t)}
 function veil(g,rect,edge,editor,k,scale){
   const [x,y,aw,ah]=rect.actor;
   const w=g.canvas.width,h=g.canvas.height, pixels=g.createImageData(w,h);
   const m=rect.popup;
   for(let ix=0;ix<w;ix++){
     const px=x+(ix+.5)*aw/w;
     // Keep a faint continuous silhouette across the reading column. The
     // bright part of the wing starts outside the rightmost measured control.
     const a=scale || (.145+.855*smooth((px-edge)/(47*k)));
     for(let iy=0;iy<h;iy++){
       const py=y+(iy+.5)*ah/h;
       let v=fade(px,py,editor,22*k,46*k);
       if(m&&m.length===4)v*=fade(px,py,m,0,23*k);
       pixels.data[4*(iy*w+ix)+3]=Math.round(255*a*v);
     }
   }
   g.putImageData(pixels,0,0);
 }
 // The host text must remain untouched by both the sky and the character.
 // The two gradients add outside the rectangle and are both zero inside.
 // CSS resolves them synchronously, without replacing either image mask.
 function protectPanel(parent,panel,k){
   if(!panel){parent.style.maskImage='none';return}
   const [l,t,r,b]=panel, pad=Math.ceil(12*k), feather=Math.ceil(36*k);
   const axis=(direction,start,end)=>
     'linear-gradient(to '+direction+',#000 '+(start-pad-feather)+'px,transparent '+(start-pad)+
     'px,transparent '+(end+pad)+'px,#000 '+(end+pad+feather)+'px)';
   parent.style.maskImage=axis('right',l,r)+','+axis('bottom',t,b);
 }
 const wall=document.createElement('div');
 let key='',color='',skyMask='',panelKey='',revision=0;
 // Leave the current mask in place until its replacement is decoded.
 // Switching twice during decode must never restore the older page.
 async function replaceMask(surface,url,version){
   const next=new Image();
   next.src=url;
   try{await next.decode()}catch{
     // The preload is optional. Let CSS decode the canvas PNG directly.
   }
   if(revision!==version)return;
   surface.style.maskImage='url("'+url+'")';
   surface.style.maskSize='100% 100%';
 }
 function draw(rect,s,dark){
   if(!rect)return;
   const [w,h]=rect.client,[x,y,aw,ah]=rect.actor,[l,t,right,bottom]=rect.composer;
   const k=rect.scale,outer=rect.protectedRight,layout=JSON.stringify([rect.client,rect.actor,rect.composer,outer,k,rect.external,rect.popup,s.scene,s.depth,s.mode,dark]);
   const panel=rect.external?null:rect.panel, protection=JSON.stringify([panel,k]);
   if(panelKey!==protection){
     protectPanel(document.getElementById('scene').parentElement,panel,k);
     panelKey=protection;
   }
   if(key===layout)return;
   const surface=document.getElementById('scene'),actor=document.getElementById('actor');
   key=layout;revision++;
   Object.assign(surface.style,{position:'absolute',display:'block',left:x+'px',top:y+'px',width:aw+'px',height:ah+'px',right:'auto',bottom:'auto'});
   // The Windows controller uses physical pixels at rasterization scale 1.
   Object.assign(actor.style,{width:'100%',height:'100%',background:'none',border:'none',borderRadius:s.mode==='focus'?'50%':'0'});
   if(!wall.isConnected){
     wall.id='sky-layer';wall.setAttribute('aria-hidden','true');
     surface.before(wall);
     Object.assign(wall.style,{position:'absolute',inset:0,pointerEvents:'none',transform:'translateZ(0)',contain:'strict',borderRadius:'9px',backgroundPosition:'right center',backgroundSize:'cover',backgroundRepeat:'no-repeat'});
   }
   wall.hidden=!s.scene||rect.external;
   const night=dark?'night':'dawn';
   if(color!==night&&!wall.hidden){
     color=night;
     wall.style.backgroundImage='linear-gradient('+(dark?'#15376760,#12467d0a 55%,#30588431':'#dbf8ff25,#d7ebfc17')+'),url('+AstralSky[night]+')';
     wall.style.filter=dark?'saturate(1.16) brightness(1.29)':'saturate(1.15)';
   }
   if(rect.external){surface.style.maskImage='none';return}
   // The background depends only on the host size and scale. Switching
   // conversations must not change its brightness or replace its mask.
   const skyKey=[w,h,k].join('/');
   if(!wall.hidden&&skyMask!==skyKey){
     skyMask=skyKey;
     const left=w*.394,side=w*.164,right=w*.756,edge=w*.765;
     const [g,uri]=image(w,h);
     mask(g,0,w,[[0,.23],[Math.max(0,side-65*k),.21],[side+31*k,.32],
        [(side+left)*.5,.425],[left+10*k,.25],[Math.min(right,left+135*k),.148],
        [Math.max(left,right-150*k),.148],[right-30*k,.16],[edge,.175],[edge+83*k,.64],[w,.89]],w,h);
     // A quiet top bar, lower weight on the navigation and reading columns.
     g.globalCompositeOperation='destination-in';
     const f=g.createLinearGradient(0,0,0,h);
     for(let [u,v] of [[0,.32],[.045,.49],[.18,.94],[.42,1],[.91,1],[1,.77]])
       f.addColorStop(u,'rgba(0,0,0,'+v+')');
     g.fillStyle=f;g.fillRect(0,0,w,h);
     wall.style.maskImage='url("'+uri()+'")';wall.style.maskSize='100% 100%';
   }
   wall.style.opacity=String(s.depth*.01*(s.mode==='focus'?.54:1));
   const edge=clamp(outer,0,w);
   const editor=[l-16*k,t-18*k,right+16*k,Math.max(t+91*k,bottom+49*k)];
   const [g,uri]=image(aw,ah);
   veil(g,rect,edge,editor,k,s.mode==='focus'?1:0);
   replaceMask(surface,uri(),revision);
 }
 globalThis.AstralAmbient={draw};
})();
