const inject = ['slots','theme','uiSession','uiSession.sessionStatus','sessions'];
const defaults = Object.freeze({
  visible:true, scene:true, mode:'sunny', immersion:78, glass:true, blur:16,
  scale:100, margin:12, amount:100, link:true, fps:30, launch:true, pose:'signing'
});
const prefKey='dsh-robin-companion.ui.v1';
const limits={immersion:[0,100],blur:[0,32],scale:[45,150],margin:[0,64],amount:[0,100]};
const poses = Object.freeze({signing:'镜前签名',idle:'待机',listen:'听海',song2:'举麦'});
function preferences(input) {
  const result={};
  for(const key of Object.keys(defaults)) {
    const v=input?.[key];
    if(key==='mode'){if(['sunny','native'].includes(v))result.mode=v;}
    else if(key==='fps'){if(v===30||v===60)result.fps=v;}
    else if(key==='pose'){if(Object.hasOwn(poses,v))result.pose=v;}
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
  const theme=new RobinTheme(ctx.theme);
  let state={...defaults,...loadPreferences(),ready:false,gpu:false,events:[],state:'unknown',
    waiting:false,sky:'off',width:0,dock:'hidden',dark:false};
  const listeners=new Set();
  let scene,adapter,launchAllowed=state.visible&&state.launch;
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
  function unmount() {
    const old=scene;
    scene=null;
    old?.destroy();
  }
  const model={
    read:()=>state, update,
    configure(input) {
      if(state.disposed)return;
      const patch=preferences(input);
      const next={...state,...patch};
      theme.sync(next);
      try{
        window.localStorage.setItem(prefKey,JSON.stringify(preferences(next)));
        patch.storageError=false;
      }catch{patch.storageError=true;}
      const reconnect=next.visible!==state.visible||next.link!==state.link;
      if(!next.visible||!next.launch)launchAllowed=false;
      if(!next.visible)unmount();
      update(patch);
      if(reconnect)connect();
    },
    subscribe(fn){if(!state.disposed)listeners.add(fn);return ()=>listeners.delete(fn);},
    report(){
      const {ready,gpu,events,waiting,sky,width,dock,dark}=state;
      return {version:VERSION,...preferences(state),ready,gpu,events:[...events],
        state:state.state,waiting,sky,width,dock,dark};
    },
    consumeLaunch() {
      const allowed=launchAllowed;
      launchAllowed=false;
      return allowed;
    },
    request(action) {
      return !state.disposed&&state.visible&&scene ? scene.request(action) : '请先开启晴歌';
    },
    mount(el){
      if(state.disposed||!state.visible)return;
      unmount();
      const resource=mountScene(el,model);
      scene=resource;
      return ()=>{if(scene===resource)unmount();};
    },
    dispose(){
      if(state.disposed)return;
      adapter?.dispose();adapter=null;unmount();theme.dispose();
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
    for(const [name,Component] of [['shell.overlay',RobinOverlay],['settings.section',RobinSettings]]){
      const options={name,id:'robin-companion',order:36};
      if(name==='settings.section')options.label='星轨伴行 · 晴歌';
      yield ctx.slots.inject(name,()=>ctx.slots.register(options,()=>h(Component,{model})));
    }
  },'dsh-robin-companion: '+VERSION);
}
