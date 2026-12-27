// The stable Cordis entry owns precisely one active renderer and one settings slot.
const selectionKey='dsh-firefly-companion.active.v1';
const h=React.createElement;
const skins=Object.freeze([
  {id:'firefly',name:'流萤·末光',label:'星夜与黎明',create:makeFirefly},
  {id:'robin',name:'知更鸟·晴歌',label:'海边庆典',create:makeRobin}
]);

function createHub(ctx){
  const listeners=new Set(), fallback=new Map();
  let current, closed=false, busy=false;
  let initial='robin', storageError=false;
  try {
    const saved=window.localStorage.getItem(selectionKey);
    if(skins.some(s=>s.id===saved))initial=saved;
    else {
      // Preserve an existing user's choice even when no selection key exists yet.
      const raw=window.localStorage.getItem('dsh-firefly-companion.ui.v1');
      if(raw) {
        const previous=JSON.parse(raw);
        if(previous&&typeof previous==='object'&&!Array.isArray(previous)&&
          ['night','dawn','native'].includes(previous.mode))initial='firefly';
      }
    }
  } catch { storageError=true; }

  function activate(id, startup=false) {
    const entry=skins.find(item=>item.id===id);
    const skin=entry.create();
    const model=skin.createModel(ctx,fallback.get(id));
    // Switching the card must never interrupt an open settings page with an intro.
    if(!startup)model.consumeLaunch?.();
    return {id,model,skin,storageError,failed:false};
  }
  function release({id,model,skin}) {
    const state=model.read();
    if(state.storageError)fallback.set(id,{...skin.preferences(state),storageError:true});
    else fallback.delete(id);
    model.dispose();
  }

  current=activate(initial,true);
  return {
    subscribe(fn){if(!closed)listeners.add(fn);return ()=>listeners.delete(fn);},
    read:()=>current,
    select(id){
      if(closed||busy||current.id===id||!skins.some(s=>s.id===id))return false;
      busy=true;
      const prev=current.id;
      try {
        release(current);
        try {
          current=activate(id);
          try { window.localStorage.setItem(selectionKey,id); storageError=false; }
          catch { storageError=true; }
          current.storageError=storageError;
        } catch {
          current={...activate(prev),failed:true};
        }
        for(const fn of [...listeners])fn();
        return current.id===id;
      } finally { busy=false; }
    },
    dispose(){
      if(closed)return;
      closed=true;
      current.model.dispose();
      current=null;
      fallback.clear();
      for(const fn of [...listeners])fn();
      listeners.clear();
    }
  };
}

function SkinPicker({active,select}) {
  const card=entry=>{
    const isFirefly=entry.id==='firefly';
    const chosen=active.id===entry.id;
    const accent=isFirefly?'#85f1d6':'#ffe897';
    const bg=isFirefly
      ?'radial-gradient(ellipse at 96% 2%,#579aafba,transparent 67%),linear-gradient(116deg,#102a42ed,#244b65e6)'
      :'radial-gradient(ellipse at 100% 0%,#97ecffe0,transparent 55%),linear-gradient(116deg,#114464f2,#177baded)';
    const portrait=isFirefly?FireflyMark:summerAssets.signing;
    const crop=isFirefly?{width:'100%',height:'100%',objectFit:'cover'}:
      {width:'370%',maxWidth:'none',height:'auto',left:'-190%',top:'-6%'};
    return h('button',{key:entry.id,type:'button','data-skin':entry.id,
      'aria-label':entry.name,'aria-pressed':chosen,onClick:()=>select(entry.id),
      style:{position:'relative',display:'flex',gap:12,alignItems:'center',textAlign:'left',
        flex:'1 1 208px',minWidth:0,boxSizing:'border-box',borderRadius:16,padding:'15px 13px',
        background:bg,border:'1px solid '+(chosen?accent:'#d2eeff66'),cursor:'pointer',color:'#fff',
        boxShadow:chosen?'inset 0 0 0 1px '+accent+', 0 4px 12px #0b354d2b':'inset 0 1px #ffffff40',
        transition:'box-shadow .18s ease',font:'inherit',isolation:'isolate'}},
      h('span',{'aria-hidden':true,style:{display:'block',width:54,height:54,flex:'0 0 54px',
        position:'relative',borderRadius:'50%',background:isFirefly?'#203958':'linear-gradient(145deg,#fff,#8fdcff)',
        boxShadow:'0 0 0 1px #ffffff95,0 3px 10px #0b284d4a',overflow:'hidden'}},
        h('img',{alt:'',draggable:false,src:portrait,style:{position:'absolute',display:'block',
          pointerEvents:'none',...crop}})),
      h('span',{style:{display:'grid',gap:4,lineHeight:1.4,minWidth:0}},
        h('strong',{style:{fontWeight:600,fontSize:16,letterSpacing:'.01em',textShadow:'0 1px 3px #0818304a'}},entry.name),
        h('span',{style:{fontSize:12,color:chosen?accent:'#ebf6ff'}},chosen?'✓  使用中':entry.label)));
  };
  return h('div',{style:{padding:'18px 20px 0',margin:'0 auto',maxWidth:660}},
    h('div',{style:{padding:14,background:'linear-gradient(140deg,#d5f5ff2e,#a8dcff1a)',
      border:'1px solid #a5c7db72',borderRadius:22,backdropFilter:'blur(18px) saturate(135%)',
      boxShadow:'inset 0 1px #ffffff4d,0 7px 22px #0d3f6710'}},
      h('div',{role:'group','aria-label':'选择皮肤',style:{display:'flex',flexWrap:'wrap',gap:12}},
        ...skins.map(card)),
      h('div',{role:'status',style:{margin:'10px 4px 0',fontSize:13,lineHeight:1.55}},
        active.failed?'刚才没能切换，已恢复原来的皮肤。':
        active.storageError?'本机暂时无法保存选择，本次仍可切换。':
        '点击切换皮肤。两位角色的设置分别保存。')));
}
function CombinedSettings({hub}){
  const active=React.useSyncExternalStore(hub.subscribe,hub.read);
  if(!active)return null;
  return h('div',{'data-astral':'settings'},
    h(SkinPicker,{active,select:hub.select}),
    h(active.skin.Settings,{key:active.id,model:active.model}));
}
function CombinedOverlay({hub}){
  const active=React.useSyncExternalStore(hub.subscribe,hub.read);
  return active?h(active.skin.Overlay,{key:active.id,model:active.model}):null;
}
function apply(ctx) {
  ctx.effect(function* () {
    const hub=createHub(ctx);
    yield hub.dispose;
    for(const [name,Component] of [['shell.overlay',CombinedOverlay],['settings.section',CombinedSettings]]){
      const options={name,id:'firefly-companion',order:35};
      if(name==='settings.section')options.label='星轨伴行';
      yield ctx.slots.inject(name,()=>ctx.slots.register(options,()=>h(Component,{hub})));
    }
  },'dsh-firefly-companion: '+VERSION);
}
