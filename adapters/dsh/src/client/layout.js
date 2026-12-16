const ratio=FireflyGlass.views.wide[2]/FireflyGlass.views.wide[3];
const subject=FireflyGlass.views.safe[2]/FireflyGlass.views.wide[2];
const box=(left,top,right,bottom)=>({left,top,right,bottom});
const overlaps=(a,b)=>a.left<b.right&&a.right>b.left&&a.top<b.bottom&&a.bottom>b.top;
const inset=(b,n)=>box(b.left+n,b.top+n,b.right-n,b.bottom-n);
// Keep the focus portrait in the gap between the page heading and its actions.
// Never place it over the scrolling list, or reserve space by moving host controls.
function focusDock({panel,title,actions,obstacles},s) {
  if(!title||title.top<panel.top||title.bottom>panel.bottom)return;
  const cy=Math.round((title.top+title.bottom)/2);
  const right=Math.floor(Math.min(actions.left,panel.right)-Math.max(14,Math.min(24,s.margin)));
  const max=Math.min(72,Math.max(42,Math.round(66*s.scale/100)),right-title.right-12,
    2*(cy-panel.top-7),2*(panel.bottom-cy-7));
  for(let w=Math.floor(max/2)*2;w>=36;w-=2) {
    const x=right-w,y=cy-w/2;
    const badge=box(x,y,right,y+w);
    if(obstacles.every(r=>!overlaps(badge,inset(r,-6))))
      return {x,y,w,h:w,fade:0,quiet:false,focus:true,hidden:false};
  }
}
function dock({width,height,main,sidebar,rightbar,flow,blocks,hero=false,globalPanel=false,heading},s) {
  // shell.overlay outlives the main slot. A missing chat is not an empty window.
  if(globalPanel||!main)return (globalPanel&&heading&&focusDock(heading,s))||
    {x:0,y:0,w:0,h:0,fade:0,quiet:false,hidden:true};
  let area=box(Math.max(0,main.left,sidebar?.right||0),Math.max(42,main.top),
    Math.min(width,main.right,rightbar?.left??width),Math.min(height,main.bottom));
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
  main:'[data-conversation-content][data-conversation-variant="main"]',
  globalPanel:'[data-global-panel]:not([data-global-panel="false"])',
  taskPage:'[data-plugin-panel],[data-testid="task-manager-page"]',
  title:'[data-plugin-bar]:not([data-measuring]) [data-plugin-header-part="title"],[data-testid="task-manager-page"] [class$="_pageHeading"] > h1',
  actions:'[data-plugin-bar]:not([data-measuring]) [data-plugin-toolbar],[data-testid="task-manager-page"] [class$="_creationActions"]',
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
      // The global panel can become active before React removes the old chat.
      const global=rects(document,selectors.globalPanel)[0];
      const globalPanel=!!global;
      const main=rects(document,selectors.main).find(({el})=>!el.closest('[hidden],[inert],[aria-hidden="true"]'));
      const input={width,height,main:main?.rect,globalPanel};
      if(globalPanel) {
        const page=rects(global.el,selectors.taskPage)[0];
        if(page&&!page.el.closest('[hidden],[inert],[aria-hidden="true"]')) {
          const title=rects(global.el,selectors.title)[0];
          const actions=rects(global.el,selectors.actions)[0];
          if(title&&actions) {
            const r=page.rect;
            const panel=box(Math.max(0,r.left),Math.max(0,r.top),Math.min(width,r.right),Math.min(height,r.bottom));
            const head=title.el.closest('header')||title.el.parentElement;
            const parts=rects(head,'[data-plugin-header-part]:not([inert]),button,[role="tab"],[role="button"]');
            input.heading={panel,title:title.rect,actions:actions.rect,
              obstacles:[...parts,...rects(document,selectors.popup)].map(v=>v.rect)};
          }
        }
      } else if(main) {
        const scope=main.el;
        input.hero=scope.getAttribute('data-content-phase')==='hero';
        input.flow=input.hero?null:rects(scope,selectors.flow)[0]?.rect;
        const editors=rects(scope,selectors.editor);
        const blockers=rects(scope,input.hero&&editors.length?selectors.hero:'[data-composer-seat]');
        input.blocks=[...editors,...blockers,...rects(document,'[data-shell-bottom]'),
          ...rects(document,selectors.popup)].map(v=>v.rect);
        input.sidebar=rects(document,selectors.sidebar)[0]?.rect;
        input.rightbar=rects(document,selectors.rightbar)[0]?.rect;
      }
      for(const el of observed)if(!next.has(el))resize.unobserve(el);
      for(const el of next)if(!observed.has(el))resize.observe(el);
      observed=next;
      const layout=dock(input,read());
      const dark=document.body.hasAttribute('data-ds-dark-theme')||document.documentElement.hasAttribute('data-ds-dark-theme');
      const key=JSON.stringify([layout,dark]);
      if(key!==previous){previous=key;paint(layout,dark);}
    };
    const mutations=new MutationObserver(records=>{
      if(records.some(m=>!root.contains(m.target)))schedule();
    });
    mutations.observe(document.documentElement,{childList:true,subtree:true,attributes:true,
      attributeFilter:['data-global-panel','data-conversation-content','data-conversation-variant','inert',
        'data-plugin-panel','data-plugin-bar','data-testid','data-compact','data-natural','data-measuring',
        'data-content-phase','data-ds-dark-theme','data-sidebar-collapsed','data-rightbar-collapsed',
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
