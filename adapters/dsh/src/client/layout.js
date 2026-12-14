const ratio=FireflyGlass.views.wide[2]/FireflyGlass.views.wide[3];
const subject=FireflyGlass.views.safe[2]/FireflyGlass.views.wide[2];
const box=(left,top,right,bottom)=>({left,top,right,bottom});
const overlaps=(a,b)=>a.left<b.right&&a.right>b.left&&a.top<b.bottom&&a.bottom>b.top;
const inset=(b,n)=>box(b.left+n,b.top+n,b.right-n,b.bottom-n);
function dock({width,height,main,sidebar,rightbar,flow,blocks,hero=false},s) {
  let area=box(Math.max(0,main?.left||0,sidebar?.right||0),Math.max(42,main?.top||0),
    Math.min(width,main?.right||width,rightbar?.left??width),Math.min(height,main?.bottom||height));
  const covered=area.right-area.left<48||area.bottom-area.top<48;
  if(covered)area=box(0,0,width,height);
  const pad=Math.min(s.margin,(area.right-area.left)*.075,(area.bottom-area.top)*.075);
  const base=inset(area,pad);
  const target=Math.min(560,height*.54)*s.scale/100*ratio;
  // The wide 1650x1584 plate has an empty upper-left corner. In DSH's hero
  // phase reserve the two occupied strips separately. The CSS clip is a hard
  // guard even if a particle drifts across the reserved area.
  if(hero&&!covered) {
    let w=Math.min(target,base.right-base.left,(base.bottom-base.top)*ratio);
    for(const b of blocks){
      const right=base.right-b.right-8, below=(base.bottom-b.bottom-8)*ratio;
      if(b.left>=base.right||b.top>=base.bottom)continue;
      w=Math.min(w,Math.max(right/(1-.46),below),Math.max(right,below/(1-.22)));
    }
    if(w>=Math.min(110,target)) {
      const x=base.right-w,y=base.bottom-w/ratio;
      const corner=blocks.some(b=>overlaps(box(x,y,base.right,base.bottom),inset(b,-6)));
      return {x,y,w,h:w/ratio,corner,fade:0,quiet:false,area,covered};
    }
  }
  function solve(obstacles,protect=true) {
    let spaces=[base];
    for(const b of obstacles) {
      const cut=inset(b,-6);
      const next=new Map();
      for(const r of spaces) {
        const {left:l,top:t,right:x,bottom:y}=r;
        const options=overlaps(cut,r)?[box(l,t,cut.left,y),box(cut.right,t,x,y),
          box(l,t,x,cut.top),box(l,cut.bottom,x,y)]:[r];
        for(const v of options)if(v.right-v.left>=36 && v.bottom-v.top>=36)
          next.set([v.left,v.top,v.right,v.bottom].join(','),v);
      }
      spaces=[...next.values()].sort((a,b)=>size(b)-size(a)).slice(0,48);
    }
    function size(r){return Math.min(r.right-r.left,(r.bottom-r.top)*ratio,target)}
    let best;
    for(const r of spaces) {
      let w=size(r);
      const reading=protect&&flow&&overlaps(box(r.right-w,r.bottom-w/ratio,r.right,r.bottom),flow);
      if(reading) {
        // Keep the face, hands and glass outside the reading column, even at maximum zoom.
        const gutter=r.right-flow.right-4;
        w=Math.min(w,gutter/subject,gutter*(1.46*s.scale/100));
      }
      if(w<Math.min(protect?108:36,target))continue;
      const score=w-.42*(base.right-r.right)-.16*(base.bottom-r.bottom);
      if(!best||score>best.score)best={score,w,x:r.right-w,y:r.bottom-w/ratio};
    }
    return best;
  }
  const fit=covered?null:solve(blocks);
  // A filled, narrow viewport has no blank gutter. Keep a quiet, uncut silhouette.
  const best=fit||solve(blocks,false);
  const quiet=!fit;
  const w=quiet?Math.min(192,best?.w??target,(base.right-base.left)*.43,(base.bottom-base.top)*ratio):best.w;
  const x=best?best.x+best.w-w:base.right-w, y=best?best.y+(best.w-w)/ratio:base.bottom-w/ratio;
  const fade=flow&&overlaps(box(x,y,x+w,y+w/ratio),flow)?Math.min(.53,Math.max(0,(flow.right-x)/w)):0;
  return {x,y,w,h:w/ratio,fade,quiet,area,covered,hidden:!best||covered};
}

const selectors={
  main:'[data-conversation-content]:not([data-conversation-variant="embedded"])',
  sidebar:'[class*="_sidebarCol"], [data-sidebar-mask] + div, [data-sidebar-col]',
  rightbar:'[data-rightbar-col]', flow:'[data-chat-flow]',
  editor:'[data-composer-card], [data-composer-input], [data-composer-dock]',
  hero:'[class*="_heroWorkspaceRow"], [class*="_heroOptions"]',
  popup:'[data-menu-popup],[role="menu"],[role="listbox"],[role="dialog"],[role="alertdialog"],dialog[open],[data-approval-key],[data-question-panel],[data-composer-overlay],[data-conversation-composer-overlay],[data-radix-popper-content-wrapper]'
};
class DshLayoutAdapter {
  constructor(root,read,paint) {
    let pending=0, stopped=false, observed=new Set(), previous='';
    const schedule=()=>{
      if(!pending&&!stopped&&!document.hidden)pending=requestAnimationFrame(measure);
    };
    const resize=new ResizeObserver(schedule);
    const measure=()=>{
      pending=0;
      if(stopped||document.hidden)return;
      const next=new Set(), width=window.innerWidth,height=window.innerHeight;
      const rects=(scope,selector)=>{
        const out=[];
        for(const el of scope.querySelectorAll(selector)){
          if(root.contains(el))continue;
          next.add(el);
          const r=el.getBoundingClientRect();
          if(r.width>1&&r.height>1&&r.right>0&&r.bottom>0&&r.left<width&&r.top<height&&
            getComputedStyle(el).visibility!=='hidden')
            out.push({el,rect:box(r.left,r.top,r.right,r.bottom)});
        }
        return out;
      };
      const main=rects(document,selectors.main)[0];
      const scope=main?.el||document;
      const hero=main?.el.getAttribute('data-content-phase')==='hero';
      const flow=hero?null:rects(scope,selectors.flow)[0]?.rect;
      const popups=rects(document,selectors.popup).map(v=>v.rect);
      const editors=rects(scope,selectors.editor);
      const seat=rects(scope,'[data-composer-seat]');
      const blockers=hero&&editors.length?rects(scope,selectors.hero):seat;
      const blocks=[...editors,...blockers,...rects(document,'[data-shell-bottom]')].map(v=>v.rect).concat(popups);
      const sidebar=rects(document,selectors.sidebar)[0]?.rect;
      const rightbar=rects(document,selectors.rightbar)[0]?.rect;
      for(const el of observed)if(!next.has(el))resize.unobserve(el);
      for(const el of next)if(!observed.has(el))resize.observe(el);
      observed=next;
      const layout=dock({width,height,main:main?.rect,flow,blocks,hero,sidebar,rightbar},read());
      const dark=document.body.hasAttribute('data-ds-dark-theme')||document.documentElement.hasAttribute('data-ds-dark-theme');
      const key=JSON.stringify([layout,dark]);
      if(key!==previous){previous=key;paint(layout,dark);}
    };
    const mutations=new MutationObserver(records=>{
      if(records.some(m=>!root.contains(m.target)))schedule();
    });
    mutations.observe(document.documentElement,{childList:true,subtree:true,attributes:true,
      attributeFilter:['data-content-phase','data-ds-dark-theme','data-sidebar-collapsed','data-rightbar-collapsed',
        'data-rightbar-fullscreen','open','hidden','aria-hidden','class','style']});
    const events=[[window,'resize'],[document,'scroll'],[document,'transitionend'],[document,'visibilitychange']];
    for(const [el,k] of events)el.addEventListener(k,schedule,true);
    this.refresh=schedule;
    this.dispose=()=>{
      stopped=true;
      cancelAnimationFrame(pending);
      mutations.disconnect();resize.disconnect();observed.clear();
      for(const [el,k] of events)el.removeEventListener(k,schedule,true);
    };
    measure();
  }
}
