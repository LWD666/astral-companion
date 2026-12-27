import assert from 'node:assert/strict';
import test from 'node:test';
import {fixture, load, read, pkg, store} from './fixture.mjs';
import * as server from '../dsh-firefly-companion/lib/index.js';

test('Bundle, Cordis patch and lazy client exports', () => {
  assert.equal(pkg.name,'dsh-firefly-companion');
  assert.equal(pkg.version,'3.2.1-rc.1');
  assert.equal(pkg.main,'lib/index.js');
  assert.equal(pkg.exports['.'].default,'./'+pkg.main);
  assert.equal(pkg.exports['./client'].default,'./lib/client.js');
  assert.equal(pkg.dsh.bundle.patch,'./cordis.patch.yml');
  assert.match(read(pkg.dsh.bundle.patch),/^- insert:\s+- id: firefly-companion\s+name: 'dsh-firefly-companion'\s*$/);
  assert.equal(server.name,pkg.name);
  assert.deepEqual(server.inject,[]);
  server.apply(Object.freeze({}));
  const {client}=load();
  assert.deepEqual([...client.inject],['slots','theme','uiSession','uiSession.sessionStatus','sessions']);
  assert.equal(typeof client.apply,'function');
});

function setup(){
  const f=fixture(), a=store({revision:0}), b=store({revision:0});
  const pending=f.ctx.uiSession.pendingInteractions=store(new Map());
  f.status.set(new Map([['A',{running:false}],['B',{running:false}]]));
  const timers=new Map();
  let now=0, serial=0, reads=0;
  const env=load(null,{performance:{now:()=>now},clearTimeout:key=>timers.delete(key),
    setTimeout:(fn,ms)=>{timers.set(++serial,{fn,due:now+ms});return serial;}});
  const advance=ms=>{now+=ms;for(const [k,v] of timers)if(v.due<=now){timers.delete(k);v.fn();}};
  f.ctx.sessions.binding=id=>({eventSource:id==='A'?a:b});
  env.client.apply(f.ctx);
  const model=f.model();
  const trap=()=>{reads++;throw Error('Sensitive access')};
  function emit(type,turn=1,kind,feed=a,op='append'){
    const event={type,get text(){return trap()},get data(){
      if(['user/message','assistant/message','system/message'].includes(type))return trap();
      return {turn,get arguments(){return trap()},get error(){return trap()},get message(){return trap()},
        chunk:{type:kind,get text(){return trap()},get argumentsDelta(){return trap()}},
        reason:{kind,get message(){return trap()}}};
    }};
    feed.set({get entries(){return trap()},revision:feed.getSnapshot().revision+1,
      change:{kind:op,get entries(){if(op!=='append')return trap();return [{event}]}}});
  }
  function dispose(){
    f.dispose();model.dispose();
    for(const s of [f.status,f.list,f.current,pending,a,b])assert.equal(s.listeners.size,0);
    assert.equal(timers.size+f.slots.size+env.requests()+reads,0);
  }
  return {...f,env,model,emit,a,b,pending,advance,dispose,state:()=>model.report().state};
}
test('live phases, waiting priority, completion pulse and idle',()=>{
  const {state,emit,pending,status,advance,dispose}=setup();
  assert.equal(state(),'idle');
  status.set(new Map([['A',{running:true}]]));
  emit('turn/start');
  assert.equal(state(),'running');
  for(const [kind,want] of [['reasoning-delta','thinking'],['text-delta','responding'],['tool-call-delta','tool']]){
    emit('assistant/live-chunk',1,kind);assert.equal(state(),want);
  }
  emit('tool/call');assert.equal(state(),'tool');
  for(const kind of ['approval','question','plan-review']){
    pending.set(new Map([['A',{kind}]]));assert.equal(state(),'waiting');
    emit('tool/result');assert.equal(state(),'waiting');
    pending.set(new Map());assert.equal(state(),'running');
  }
  emit('assistant/message');assert.equal(state(),'running');
  emit('turn/end',1,'completed');assert.equal(state(),'completed');
  status.set(new Map([['A',{running:false}]]));assert.equal(state(),'completed');
  advance(1000);assert.equal(state(),'idle');
  emit('turn/end',1,'completed');assert.equal(state(),'idle');
  dispose();
});
for(const reason of ['aborted','error','blocked','max-tokens','interrupted','unrecognized'])
  test(reason+' cannot trigger success or be overridden by a duplicate end',()=>{
    const {state,emit,advance,dispose}=setup();
    emit('turn/start');emit('turn/end',1,reason);
    emit('turn/end',1,'completed');
    assert.equal(state(),reason==='aborted'?'aborted':reason==='unrecognized'?'idle':'error');
    advance(1000);assert.equal(state(),'idle');dispose();
  });
test('background events, stale callback, history, reconnect and turn mismatch',()=>{
  const {state,emit,a,b,current,dispose}=setup();
  emit('turn/start');emit('turn/end',3,'completed');assert.equal(state(),'running');
  const stale=[...a.listeners][0];
  current.set({key:'B'});
  assert.equal(a.listeners.size,0);
  emit('turn/end',1,'completed');stale();
  emit('turn/end',1,'completed',b);
  assert.equal(state(),'idle');
  current.set({key:'A'});
  emit('turn/start',2);
  emit('turn/end',2,'completed',a,'prepend');assert.equal(state(),'running');
  emit('turn/end',2,'completed',a,'replace');assert.equal(state(),'idle');
  emit('turn/end',2,'completed');assert.equal(state(),'idle');
  dispose();
});
test('no completion from running flag, idle timeout or late end after relinking',()=>{
  const {state,emit,status,advance,model,dispose}=setup();
  const run=running=>status.set(new Map([['A',{running}]]));
  run(true);run(false);assert.equal(state(),'idle');
  run(true);emit('turn/start');run(false);advance(2000);
  emit('turn/end',1,'completed');assert.equal(state(),'idle');
  emit('turn/start',2);model.configure({link:false});model.configure({link:true});
  emit('turn/end',2,'completed');assert.equal(state(),'idle');dispose();
});
test('unique mainView fallback, ambiguous selection, absent services',()=>{
  const f=fixture(),env=load();f.ctx.uiSession={};
  f.ctx.sessions.binding=()=>{throw Error('absent')};
  env.client.apply(f.ctx);
  const row={id:'A',running:true,retainedBy:{mainView:1}};
  f.list.set({byId:{A:row}});assert.equal(f.model().read().state,'running');
  f.list.set({byId:{A:row,B:{...row,id:'B'}}});assert.equal(f.model().read().state,'unknown');
  f.dispose();
});
test('settings, default reset, disable, clipboard allowlist, forbidden getters',async()=>{
  const {env,model,emit,current,status,dispose,...f}=setup();
  const buttons=node=>!node?.children?[]:node.type==='button'?[node]:node.children.flatMap(buttons);
  const click=label=>buttons(env.render(f)).find(b=>b.children[0]===label).props.onClick();
  for(const type of ['user/message','assistant/message','system/message'])emit(type);
  emit('turn/start');emit('assistant/live-chunk',1,'text-delta');emit('tool/call');
  const sensitive='SYNTHETIC-TEST-KEY';
  current.set({key:sensitive});
  status.set(new Map([[sensitive,{running:true,pendingInteraction:new Proxy({},{get(){throw Error('details')}})}]]));
  assert.equal(model.read().state,'waiting');
  click('60 FPS');click('晴日');assert.equal(model.read().fps,60);assert.equal(model.read().mode,'sunny');
  click('已开启');assert.equal(env.render(f,'shell.overlay'),null);
  assert.equal(current.listeners.size,0);
  click('恢复默认');assert.equal(model.read().fps,30);assert(model.read().visible);
  await click('复制诊断 JSON');
  assert.equal(env.copied(),JSON.stringify(model.report(),null,2));
  assert(!env.copied().includes(sensitive));
  assert.deepEqual(Object.keys(model.report()).sort(), 'amount blur dark dock events fps glass gpu immersion launch link margin mode pose ready scale scene sky state version visible waiting width'.split(' '));
  dispose();
});
test('runtime free of network, history, content, logging and unrelated storage APIs',()=>{
  // The shared player writes its own literal SVG and CSS into new DOM nodes.
  // Keep the blanket ban on remote URLs and all reads of the host's text.
  const src=(read('lib/index.js')+read('lib/client.js')).replace(/data:image\/[a-zA-Z0-9+.-]+;base64,[A-Za-z0-9+/=]+/g,'')
    .replaceAll('http://www.w3.org/2000/svg','').replaceAll('http://www.w3.org/1999/xlink','')
    .replaceAll('.explain .text{','')
    .replace('d.innerHTML=inkShape.replaceAll','')
    .replace('css.textContent=movieCSS+','')
    .replace("btn.textContent='跳过  ›'","")
    .replace('shell.innerHTML=backdrop()','')
    .replace('el.innerHTML=\x60<div class="art panorama ','');
  assert(!/\b(fetch|WebSocket|XMLHttpRequest|WebTransport|RTCPeerConnection|sendBeacon|Worker|console|sessionStorage|indexedDB|eval|import|postMessage|cookie|innerHTML|textContent|innerText|argumentsDelta|credentials)\b|https?:|wss?:|\.text\b|ctx\.remote\b/i.test(src));
  assert.equal((src.match(/require\(/g)||[]).length,1);
  assert(!pkg.dependencies);
});

test('only valid UI preferences persist across new factories, including native mode',()=>{
  let raw='{invalid';
  const localStorage={getItem:k=>{if(k.startsWith('dsh-firefly-companion.'))return null;assert.equal(k,'dsh-robin-companion.ui.v1');return raw;},
    setItem:(k,v)=>{assert.equal(k,'dsh-robin-companion.ui.v1');raw=v;}};
  const start=()=>{const f=fixture();load(null,{localStorage}).client.apply(f.ctx);return f;};
  const f=start();
  assert.equal(f.model().read().mode,'sunny');
  const config={launch:true,pose:'signing',mode:'native',visible:true,scene:false,glass:false,blur:9,immersion:72,amount:0,link:false,fps:60,scale:121,margin:15};
  f.model().configure({...config,state:'sensitive',session:'sensitive'});
  assert.deepEqual(JSON.parse(raw),config);
  assert.equal(f.layers.size,0);
  f.dispose();
  const g=start();
  for(const [k,v] of Object.entries(config))assert.equal(g.model().read()[k],v);
  assert.equal(g.layers.size+g.current.listeners.size,0);
  g.model().configure({mode:'invalid',margin:-3,blur:1000,scale:NaN,link:'true',fps:144});
  assert.deepEqual(JSON.parse(raw),{...config,margin:0,blur:32});
  g.dispose();
});
test('blocked storage never prevents skin switching or teardown',()=>{
  const f=fixture();
  load(null,{localStorage:{getItem(){throw Error()},setItem(){throw Error()}}}).client.apply(f.ctx);
  f.model().configure({mode:'sunny'});
  assert(f.model().read().storageError);
  assert.equal(f.layers.size,1);
  f.dispose();assert.equal(f.layers.size,0);
});
