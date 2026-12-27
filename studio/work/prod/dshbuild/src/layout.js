const ratio=1.5;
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
// 0.4 puts the header inside a sticky workspace bar. Its title stretches
// across the grid, or becomes visually hidden when the marketplace adds tabs.
// Measure only the visible title/controls. Never inspect their text.
function panelHeading(page,rects,width,height) {
  const {el,rect:r}=page;
  const panel=box(Math.max(0,r.left),Math.max(0,r.top),Math.min(width,r.right),Math.min(height,r.bottom));
  const popup=rects(document,selectors.popup).map(v=>v.rect);
  const bar=rects(el,'[data-plugin-body] > [data-plugin-bar]')[0];
  if(bar){
    const head=bar.el;
    const tabs=rects(head,'[data-plugin-header-part="tabs"] :is(button,[role=tab])');
    const tools=rects(head,'[data-plugin-toolbar]')[0];
    const title=rects(head,'[data-plugin-header-part="title"]')[0];
    const controls=rects(head,'button,[role=button],[role=tab],input,select,a[href],[role=searchbox]');
    const b=bar.rect;
    panel.top=Math.max(panel.top,b.top-4);
    panel.bottom=Math.min(panel.bottom,b.bottom+4);
    let heading;
    if(tabs.length){
      heading=box(Math.min(...tabs.map(t=>t.rect.left)),Math.min(...tabs.map(t=>t.rect.top)),
        Math.max(...tabs.map(t=>t.rect.right)),Math.max(...tabs.map(t=>t.rect.bottom)));
    }else if(title){
      const range=document.createRange();
      range.selectNodeContents(title.el);
      const text=range.getBoundingClientRect();
      if(!text.width||text.width>title.rect.right-title.rect.left+1)return;
      heading=box(title.rect.left,title.rect.top,Math.ceil(text.right),title.rect.bottom);
    }
    if(!heading)return;
    const right=tools?.rect.left??Math.min(panel.right-8,...controls.map(o=>o.rect)
      .filter(c=>c.left>heading.right).map(c=>c.left));
    return {panel,title:heading,actions:{left:right},obstacles:[...controls.map(o=>o.rect),...popup]};
  }
  const title=rects(el,selectors.title)[0],actions=rects(el,selectors.actions)[0];
  if(!title||!actions)return;
  const head=title.el.closest('header')||title.el.parentElement;
  const parts=rects(head,'[data-plugin-header-part]:not([inert]),button,[role="tab"],[role="button"]');
  return {panel,title:title.rect,actions:actions.rect,obstacles:[...parts.map(o=>o.rect),...popup]};
}
// Fit the seated portrait to the gutter. Only the lower left of the art
// may run behind the rounded composer. Menus/panels are always hard stops.
function sunnySeat(base,flow,seat,target) {
  if(!seat||!flow||!Number.isFinite(flow.right))return;
  const {card,obstacles}=seat;
  const edge=Math.max(card.right,flow.right)+8;
  const lane=base.right-edge;
  if(lane<76||card.left>flow.right||card.bottom<base.bottom-68)return;
  const w=Math.floor(Math.min(target,lane/.445,base.right-base.left,(base.bottom-base.top)*ratio));
  if(w<148)return;
  const h=w/ratio,x=base.right-w;
  // Keep zoom constant as the editor grows. Lift only enough to show the face.
  const y=Math.min(base.bottom-h,card.top-h*.5);
  if(y<base.top||card.left>x||obstacles.some(b=>overlaps(inset(b,-6),box(x,y,base.right,y+h))))return;
  return {x,y,w,h,quiet:false,hidden:false,fade:0,hitInset:Math.max(0,edge-x),
    cut:{top:Math.max(0,Math.floor(card.top-y)-2),right:Math.max(0,Math.ceil(card.right-x)+2),
         radius:Math.min(22,Math.max(0,Math.floor((card.bottom-card.top)/4)))}};
}

// Geometry only: never read chat content, attributes carrying ids, or form values.
// Limit work per frame. When a row is too large to measure, protect its whole box.
function seatLines(flow,layout,card) {
  const {x,y,h,hitInset}=layout, end=y+h;
  const bands=[];
  const add=r=>{
    if(r.bottom<=y-7||r.top>=end+7||r.right<x-4)return;
    const top=Math.max(0,Math.floor(r.top-y)-5),bottom=Math.min(Math.ceil(h),Math.ceil(r.bottom-y)+5);
    if(bottom>top)bands.push([top,bottom,Math.min(hitInset,Math.ceil(r.right-x)+6)]);
  };
  // A group can cover several screens. Prefer the leaf message boxes, so
  // the group wrapper does not hide the same area again after line fitting.
  let rows=flow.querySelectorAll('[data-chat-flow-kind]');
  if(!rows.length)rows=flow.querySelectorAll('[data-chat-group-key]');
  if(!rows.length)add(flow.getBoundingClientRect());
  const range=document.createRange(),limit=Math.min(card.top,end)+6;
  let start=0,stop=rows.length;
  // DSH renders chat in flow order. Skip newer offscreen rows on scrollback.
  while(stop-start>48){
    const mid=(start+stop)>>1,r=rows[mid].getBoundingClientRect();
    if(r.height&&r.top>limit)stop=mid;
    else if(r.height&&r.bottom<y-7)start=mid+1;
    else break;
  }
  let visited=0;
  for(let i=stop-1;i>=start;i--){
    const row=rows[i],r=row.getBoundingClientRect();
    if(!r.width||!r.height||r.top>limit||r.right<x-4)continue;
    if(r.bottom<y-7)break;
    if(++visited>48){add(flow.getBoundingClientRect());break}
    if(r.height>h*3||row.childElementCount>48||bands.length>96){add(r);continue}
    range.selectNodeContents(row);
    const rects=range.getClientRects();
    if(!rects.length||rects.length>240){add(r);continue}
    for(const c of rects)if(c.width&&c.height&&(c.width<r.width-1||c.height<42))add(c);
    // Full-width text, code blocks, tools and controls should remain readable.
    for(const el of row.querySelectorAll('button,pre,table,img,video,[data-message-bubble],[data-tool],a,[role=button]'))add(el.getBoundingClientRect());
  }
  return bands;
}
function dock({width,height,main,sidebar,rightbar,flow,blocks,seat,hero=false,globalPanel=false,heading},s) {
  // shell.overlay outlives the main slot. A missing chat is not an empty window.
  if(globalPanel||!main)return (globalPanel&&heading&&focusDock(heading,s))||
    {x:0,y:0,w:0,h:0,fade:0,quiet:false,hidden:true};
  let area=box(Math.max(0,main.left,sidebar?.right||0),Math.max(42,main.top),
    Math.min(width,main.right,rightbar?.left??width),Math.min(height,main.bottom));
  const covered=area.right-area.left<48||area.bottom-area.top<48;
  if(covered)area=box(0,0,width,height);
  const pad=Math.min(s.margin,(area.right-area.left)*.075,(area.bottom-area.top)*.075);
  const base=inset(area,pad);

  // The composer, menus and other panels are hard boundaries. The sunny
  // illustration may extend behind the text margin, with the face and hit
  // area beyond it. Only the projected illustration receives a feather.
  const target=Math.min(804,height*.77,width*.465)*s.scale/100;
  if(!covered&&!hero&&s.mode==='sunny') {
    const placed=sunnySeat(base,flow,seat,target);
    if(placed)return placed;
  }
  function solve(obstacles,edge) {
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
      if(edge)w=Math.min(w,(r.right-edge)/.495);

      if(w<Math.min(110,target))continue;
      if(r.right<base.left+(base.right-base.left)*.58)continue;
      const score=w-.42*(base.right-r.right)-.16*(base.bottom-r.bottom);
      if(!best||score>best.score)best={score,w,x:r.right-w,y:r.bottom-w/ratio};
    }
    return best;
  }

  let best=covered?null:solve(!hero && flow ? [flow,...blocks] : blocks);
  let fade=0;
  if(!covered && !hero && flow && s.mode==='sunny' && flow.right+74<base.right) {
    const projected=solve(blocks,flow.right+7);
    if(projected&&(!best||projected.w>best.w*1.035)){
      best=projected;
      if(overlaps(flow,box(best.x,best.y,best.x+best.w,best.y+best.w/ratio)))
        fade=Math.min(best.w*.505,Math.max(0,flow.right+7-best.x));
    }
  }
  if(!best)return {x:0,y:0,w:1.5,h:1,quiet:true,hidden:true};
  return {x:best.x,y:best.y,w:best.w,h:best.w/ratio,quiet:false,hidden:false,fade};
}
const selectors={
  main:'[data-conversation-content][data-conversation-variant="main"]',
  globalPanel:'[data-global-panel]:not([data-global-panel="false"])',
  taskPage:'[data-plugin-panel],[data-testid="task-manager-page"]',
  title:'[data-plugin-bar]:not([data-measuring]) [data-plugin-header-part="title"],[data-testid="task-manager-page"] [class$="_pageHeading"] > h1',
  actions:'[data-plugin-bar]:not([data-measuring]) [data-plugin-toolbar],[data-testid="task-manager-page"] [class$="_creationActions"]',
  sidebar:'[class*="_sidebarCol"], [data-sidebar-mask] + div, [data-sidebar-col]',
  rightbar:'[data-rightbar-col]', flow:'[data-chat-flow]:not([data-step-process-content])',
  editor:'[data-composer-card], [data-composer-input], [data-composer-dock]',
  hero:'[class*="_heroWorkspaceRow"], [class*="_heroOptions"],[class*="_heroTitle"],[class*="_heroExamples"]',
  popup:'[data-menu-popup],[role="menu"],[role="listbox"],[role="dialog"],[role="alertdialog"],dialog[open],[data-approval-key],[data-menu-material],[data-shortcut-modal],[data-session-panel="overlay"],[data-dockkit-float],[data-question-panel],[data-composer-overlay],[data-conversation-composer-overlay],[data-radix-popper-content-wrapper]'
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
          input.heading=panelHeading(page,rects,width,height);
        }
      } else if(main) {
        const scope=main.el;
        input.hero=scope.getAttribute('data-content-phase')==='hero';
        const column=input.hero?null:rects(scope,selectors.flow)[0];
        input.flow=column?.rect;
        const card=column&&rects(scope,'[data-composer-card]')[0];
        const editors=rects(scope,selectors.editor);
        const blockers=rects(scope,input.hero&&editors.length?selectors.hero:'[data-composer-seat]');
        const hard=[...rects(document,'[data-shell-bottom]'),...rects(document,selectors.popup)];
        input.blocks=[...editors,...blockers,...hard].map(v=>v.rect);
        if(card){
          const docked=rects(scope,'[data-composer-dock],[data-queue-dock],[data-composer-seat] :is(button,[role="button"])');
          const outside=docked.filter(d=>!card.el.contains(d.el));
          input.seat={card:card.rect,column:column.el,obstacles:[...outside,...hard].map(v=>v.rect)};
        }
        input.sidebar=rects(document,selectors.sidebar)[0]?.rect;
        input.rightbar=rects(document,selectors.rightbar)[0]?.rect;
      }
      for(const el of observed)if(!next.has(el))resize.unobserve(el);
      for(const el of next)if(!observed.has(el))resize.observe(el);
      observed=next;
      const layout=dock(input,read());
      if(layout.cut)layout.bands=seatLines(input.seat.column,layout,input.seat.card);
      const dark=document.body.hasAttribute('data-ds-dark-theme')||document.documentElement.hasAttribute('data-ds-dark-theme');
      const key=JSON.stringify([layout,dark]);
      if(key!==previous){previous=key;paint(layout,dark);}
    };
    const mutations=new MutationObserver(records=>{
      if(records.some(m=>!root.contains(m.target)))schedule();
    });
    mutations.observe(document.documentElement,{childList:true,subtree:true,characterData:true,attributes:true,
      attributeFilter:['data-global-panel','data-composer-card','data-chat-flow','data-chat-flow-kind','data-session-panel','data-queue-dock','data-conversation-content','data-conversation-variant','inert',
        'data-plugin-panel','data-plugin-bar','data-plugin-body','data-plugin-header-part','aria-selected','data-testid','data-compact','data-natural','data-measuring',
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
