import {fixture,load,read} from './fixture.mjs';
import {readFileSync} from 'node:fs';
import {createHash} from 'node:crypto';
import test from 'node:test';
import assert from 'node:assert/strict';
import vm from 'node:vm';
const merged=read('lib/client.js');
const ff=merged.slice(merged.indexOf('const FireflyRig='),merged.indexOf('return {createModel, preferences, Overlay:FireflyOverlay'));
const {rig,glass,Motion}=vm.runInNewContext(ff+
  '\n;({rig:FireflyRig,glass:FireflyGlass,Motion:FireflyMotion})',{React:{createElement(){}}});
test('all five shared assets match their pins and embedded bytes',()=>{
  const skin=readFileSync(new URL('../src/firefly.js',import.meta.url));
  assert.equal(createHash('sha256').update(skin).digest('hex'),'ad52109839954d6045c332106d1bb2df651b6645f0d72c14193124cfaf69e207');
  const lines=skin.toString().split('\n').filter(s=>/^const Firefly(Rig|Atlas|Sky|Glass|Mark)=/.test(s));
  assert.equal(lines.length,5);
  for(const line of lines)assert(merged.includes(line));
  assert.deepEqual([...glass.views.safe],[309,-45,790,1584]);
  assert.equal((lines.join('\n').match(/data:image\/(webp|png);base64,/g)||[]).length,6);
});
test('54 rig meshes and registered hourglass and wings are inside their textures',()=>{
  assert.equal(rig.parts.length,54);
  const inside=([x,y,w,h],[a,b])=>assert(x>=0&&y>=0&&x+w<=a&&y+h<=b&&w>0&&h>0);
  for(const p of rig.parts){
    assert.equal(p.flex.length,(p.mesh[0]+1)*(p.mesh[1]+1));
    inside([...p.uv,...p.rect.slice(2)],rig.atlas);
  }
  assert.equal(glass.parts.length,6);
  for(const p of glass.parts)inside(p.atlas,glass.resolution);
  assert.equal(glass.wings.layers.map(p=>p.name).join(','),'indigo,sapphire,opal,aurora,silk,bank,flowers');
  for(const p of glass.wings.layers)inside(p.atlas,glass.wings.resolution);
});
test('120 Hz invariance, blink and independent moving parts',()=>{
  const run=fps=>{
    const m=new Motion(rig,123);let steps=0, blink=false;
    const spring=m.springs.bind(m);m.springs=t=>{steps++;spring(t);};
    for(let i=0;i<fps*6;i++){m.tick(1/fps,{amount:100,lights:true});blink||=m.blink>.6;}
    assert.equal(steps,720);assert(blink);
    assert(m.waves.every(Number.isFinite));
    for(const id of ['bang_right','skirt_front','locks_near']){
      const i=rig.parts.findIndex(p=>p.id===id);
      assert(Math.abs(m.waves[i*4])>0,id);
    }
    return m;
  };
  assert.deepEqual(run(30).waves,run(60).waves);
});
test('phase-specific rates, smooth spread, waiting halo and exclusive success pulse',()=>{
  const m=new Motion(rig,123);
  function run(phase,n=30){for(let i=0;i<n;i++)m.tick(1/60,{amount:100,phase,lights:true});}
  run('thinking');assert(m.sand>.75&&m.air>.52);
  run('responding',1);assert(m.response[5]<.3);
  run('responding');assert(m.response[5]>.8);
  run('waiting');assert(m.halo>.08);
  for(const phase of ['tool','error','aborted','idle']){run(phase);assert.equal(m.flash,0);}
  run('completed',24);assert(m.flash>.9);
  run('idle');assert.equal(m.flash,0);
});
function graphics(fail=false){
  const live=new Set(), counts={frames:0,draws:0,releases:0};
  const gl={counts,live,MAX_TEXTURE_SIZE:17,NO_ERROR:0,getParameter:()=>8192,getError:()=>0,
    getShaderParameter:()=>!fail,getProgramParameter:()=>true,getUniformLocation:()=>1,
    drawArrays(){counts.draws++},drawElements(){counts.draws++},clear(){counts.frames++},
    getExtension:()=>({loseContext(){counts.releases++}})};
  for(const kind of ['Buffer','Texture','VertexArray','Program','Shader']){
    gl['create'+kind]=()=>{const o={kind};live.add(o);return o;};
    gl['delete'+kind]=o=>{assert.equal(o.kind,kind);assert(live.delete(o));};
  }
  return new Proxy(gl,{get:(g,k)=>g[k]??(k===k.toUpperCase()?1:()=>{})});
}
const settle=()=>new Promise(resolve=>setImmediate(resolve));
async function mounted(gl,options={},extra={}){
  const f=fixture(),env=load(gl,{getComputedStyle:()=>({visibility:'visible'}),...extra});
  const main={getBoundingClientRect:()=>({left:0,top:48,right:1500,bottom:900,width:1500,height:852}),
    querySelectorAll:()=>[],getAttribute:()=>'active',closest:()=>null};
  let panel=false,chat=true;
  env.document.querySelectorAll=selector=>
    selector.startsWith('[data-global-panel]')&&panel||selector.startsWith('[data-conversation-content]')&&chat?[main]:[];
  env.navigate=(showChat,showPanel)=>{
    chat=showChat;panel=showPanel;env.dispatch(env.winEvents,'resize');
  };
  env.client.apply(f.ctx);f.hub().select('firefly');const model=f.model();model.configure(options);
  const view=env.render(f,'shell.overlay');
  assert.equal(view.props.style.pointerEvents,'none');assert.equal(env.canvas().style.pointerEvents,'none');
  const dispose=async()=>{
    f.dispose();env.unmount();await settle();
    for(const set of [env.frames,env.winEvents,env.docEvents,env.canvasEvents,env.mediaEvents,env.observers,
      f.current.listeners,f.list.listeners,f.slots,f.status.listeners])assert.equal(set.size,0);
    assert.equal(env.bitmaps()+env.requests(),0);
    assert(!env.mounted());
    if(gl){assert.equal(gl.live.size,0);assert.equal(gl.counts.releases,1);}
  };
  for(let i=0;i<20&&model.read().webgl2==='loading';i++)await settle();
  return {env,model,dispose,f};
}
test('leaving chat stops drawing and returning resumes the same canvas',async()=>{
  const gl=graphics(),{env,model,dispose}=await mounted(gl,{scene:false});
  const canvas=env.canvas();
  let now=0;
  for(const [chat,panel] of [[true,true],[false,true],[false,false]]){
    env.navigate(chat,panel);env.tick(now+=100);
    assert.equal(canvas.style.visibility,'hidden');
    assert.equal(model.report().dock,'hidden');
    assert.equal(model.report().webgl2,'paused');
    assert.equal(model.report().width,0);
    const n=gl.counts.frames;
    model.configure({fps:60,scale:150});
    env.tick(now+=100);env.tick(now+=100);
    assert.equal(gl.counts.frames,n);
    assert.equal(env.frames.size,0);
    env.navigate(true,false);env.tick(now+=100);
    assert.equal(env.canvas(),canvas);
    assert.equal(canvas.style.visibility,'visible');
    assert.equal(model.report().webgl2,'ready');
    assert(gl.counts.frames>n);
  }
  await dispose();
});
test('30 and 60 FPS scheduling on 60/75/144 Hz, background throttle, hidden pause',async()=>{
  const gl=graphics(),{env,model,dispose}=await mounted(gl);
  assert.equal(model.read().webgl2,'ready');assert.equal(env.bitmaps(),0);
  let offset=0;
  for(const hz of [60,75,144])for(const fps of [30,60]){
    model.configure({fps});
    const before=gl.counts.frames;
    for(let i=0;i<hz*2;i++)env.tick(offset+i*1000/hz);
    offset+=2000;
    assert.equal(gl.counts.frames-before,2*fps);
    assert(Math.abs(model.read().measured-fps)<=1);
  }
  env.document.hasFocus=()=>false;
  env.dispatch(env.winEvents,'blur');const n=gl.counts.frames;
  for(let i=0;i<60;i++)env.tick(offset+i*1000/60);
  assert.equal(gl.counts.frames-n,12);
  env.document.hidden=true;env.dispatch(env.docEvents,'visibilitychange');
  assert.equal(env.frames.size,0);assert.equal(model.read().webgl2,'paused');
  env.document.hidden=false;env.dispatch(env.docEvents,'visibilitychange');env.tick(offset+2100);
  assert.equal(env.frames.size,1);
  model.configure({amount:0});assert.equal(env.frames.size,0);
  assert.equal(model.read().webgl2,'still');await dispose();
});
test('context loss and restoration reclaim all graphics objects and subscriptions',async()=>{
  const gl=graphics(),{env,model,dispose}=await mounted(gl);
  assert.equal(gl.live.size,13);
  let prevented=false;
  env.dispatch(env.canvasEvents,'webglcontextlost',{preventDefault(){prevented=true;}});
  assert(prevented);assert.equal(gl.live.size+env.frames.size,0);
  assert.equal(model.report().webgl2,'lost');
  env.dispatch(env.canvasEvents,'webglcontextrestored');
  for(let i=0;i<20&&!model.report().restores;i++)await settle();
  assert.equal(model.report().restores,1);assert.equal(model.report().losses,1);
  // Per frame: bank + five vanes + three rig batches + six hourglass
  // plates + grains + stars. The independent flower draw must stay absent.
  assert.equal(gl.counts.frames,2);
  assert.equal(gl.counts.draws,2*(1+5+3+6+1+1));await dispose();
});
test('unavailable WebGL, small texture, failed shaders and decode errors release partially mounted scene',async()=>{
  for(const gl of [null,Object.assign(graphics(),{getParameter:()=>1024}),graphics(true),graphics()]){
    const extra=gl&&!gl.live.size&&gl.getParameter()===8192&&gl.getShaderParameter()?{createImageBitmap:async()=>{throw Error()}}:{};
    const {model,dispose}=await mounted(gl,{},extra);
    assert.equal(model.read().webgl2,gl?'failed':'unavailable');await dispose();
  }
});
test('dispose during pending decode closes late bitmaps and ignores callbacks',async()=>{
  const pending=[];let closed=0;
  const {dispose,model}=await mounted(graphics(),{},{createImageBitmap:()=>new Promise(r=>pending.push(r))});
  assert.equal(pending.length,2);await dispose();
  for(const resolve of pending)resolve({close(){closed++}});
  await settle();assert.equal(closed,2);assert.equal(model.read().webgl2,'off');
});
test('switch reclaims the original WebGL renderer before drawing the next skin',async()=>{
  const gl=graphics(), {env,f,model,dispose}=await mounted(gl);
  assert.equal(gl.live.size,13);
  assert(f.hub().select('robin'));
  assert(model.read().disposed);
  assert.equal(gl.live.size,0);
  assert.equal(env.frames.size+env.nodes.size+env.mediaEvents.size+env.observers.size+env.canvasEvents.size,0);
  assert.equal(f.hub().read().id,'robin');
  await dispose();
});
