// DSH 0.3.0-rc.1: ctx.uiSession.sessionStatus is a separate Cordis service
// (`uiSession.sessionStatus`), so reading it through the uiSession proxy without
// this inject throws `cannot get property "uiSession.sessionStatus" without inject`
// and the whole client entry fails to activate.
const inject = ['slots','theme','uiSession','uiSession.sessionStatus','sessions'];
const defaults=Object.freeze({visible:true,scene:true,mode:'night',immersion:78,glass:true,blur:16,
  scale:100,margin:12,amount:100,link:true,fps:30});
const prefKey='dsh-firefly-companion.ui.v1';
const limits={immersion:[0,100],blur:[0,32],scale:[45,150],margin:[0,64],amount:[0,130]};
function preferences(input) {
  const result={};
  for(const key of Object.keys(defaults)) {
    const v=input?.[key];
    if(key==='mode'){if(['night','dawn','native'].includes(v))result.mode=v;}
    else if(key==='fps'){if(v===30||v===60)result.fps=v;}
    else if(limits[key]){
      const [lo,hi]=limits[key];
      if(Number.isFinite(v))result[key]=Math.max(lo,Math.min(hi,Math.round(v)));
    } else if(typeof v==='boolean')result[key]=v;
  }
  return result;
}
function loadPreferences(){
  try{return preferences(JSON.parse(window.localStorage.getItem(prefKey)));}
  catch{return {storageError:true};}
}
function createModel(ctx) {
  const theme=new FireflyTheme(ctx.theme);
  let state={...defaults,...loadPreferences(),webgl2:'off',maxTextureSize:null,measured:0,losses:0,restores:0,
    events:[],state:'unknown',waiting:false,sky:'off',width:0,dock:'normal',dark:false};
  const listeners=new Set();
  let stop,adapter;
  const update=patch=>{
    if(state.disposed||Object.keys(patch).every(k=>state[k]===patch[k]))return;
    state={...state,...patch};
    for(const listener of [...listeners])listener();
  };
  const connect=()=>{
    adapter?.dispose();adapter=null;
    if(state.visible&&state.link)adapter=new DshSessionAdapter(ctx,update);
    else update({events:[],state:'idle',waiting:false});
  };
  const model={
    read:()=>state, update,
    configure(patch) {
      if(state.disposed)return;
      patch=preferences(patch);
      const next={...state,...patch};
      theme.sync(next);
      try{
        window.localStorage.setItem(prefKey,JSON.stringify(preferences(next)));
        patch.storageError=false;
      }catch{patch.storageError=true;}
      const reconnect=['visible','link'].some(k=>k in patch&&patch[k]!==state[k]);
      if(patch.visible===false)stop?.();
      update(patch);
      if(reconnect)connect();
    },
    subscribe(fn){if(!state.disposed)listeners.add(fn);return ()=>listeners.delete(fn);},
    report(){
      const {visible,scene,mode,immersion,glass,blur,scale,margin,amount,link,fps,webgl2,maxTextureSize,measured,
        losses,restores,events,waiting,sky,width,dock,dark}=state;
      return {version:VERSION,visible,scene,mode,immersion,glass,blur,scale,margin,amount,link,fps,webgl2,maxTextureSize,
        measured,losses,restores,events:[...events],state:state.state,waiting,sky,width,dock,dark};
    },
    mount(el){
      if(state.disposed||!state.visible)return;
      stop?.();
      const cleanup=mountScene(el,model);
      stop=cleanup;
      return ()=>{if(stop===cleanup)stop=null;cleanup();};
    },
    dispose(){
      if(state.disposed)return;
      adapter?.dispose();adapter=null;stop?.();stop=null;
      theme.dispose();
      update({disposed:true,visible:false});
      listeners.clear();
    }
  };
  theme.sync(state);
  connect();
  return model;
}

function apply(ctx) {
  ctx.effect(function* () {
    const model=createModel(ctx);
    yield model.dispose;
    for(const [name,Component] of [['shell.overlay',FireflyOverlay],['settings.section',FireflySettings]]){
      const options={name,id:'firefly-companion',order:35};
      if(name==='settings.section')options.label='星轨伴行';
      yield ctx.slots.inject(name,()=>ctx.slots.register(options,()=>h(Component,{model})));
    }
  },'dsh-firefly-companion: '+VERSION);
}
