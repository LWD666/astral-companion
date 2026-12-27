import {fixture,load,read} from './fixture.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
const FF='dsh-firefly-companion.ui.v1', RB='dsh-robin-companion.ui.v1', ACTIVE='dsh-firefly-companion.active.v1';
function start(initial={},denied=false){
  const data=new Map(Object.entries(initial)),writes=[];
  const localStorage={getItem(key){
    if(denied)throw Error('blocked');
    assert([FF,RB,ACTIVE].includes(key));
    return data.get(key)??null;
  },setItem(k,v){
    if(denied)throw Error('blocked');
    assert([FF,RB,ACTIVE].includes(k));
    writes.push(k);data.set(k,v);
  }};
  const f=fixture(), env=load(null,{localStorage});
  env.client.apply(f.ctx);
  const hub=f.hub();
  const pick=name=>{
    const search=n=>n?.type==='button'&&n.props?.['aria-label']===name?n:
       n?.children?.map(search).find(Boolean);
    const btn=search(env.render(f));
    assert(btn,'missing button '+name);
    return btn;
  };
  return {data,env,hub,f,pick,writes};
}
test('one label and overlay, old Firefly preferred, independent saved settings and reset',()=>{
  const prev=JSON.stringify({mode:'dawn',fps:60,scale:108,margin:47,amount:130,link:false});
  const other=JSON.stringify({mode:'sunny',scale:61,pose:'listen',launch:true});
  const {f,hub,pick,writes,data}=start({[FF]:prev,[RB]:other});
  assert.equal(f.options.size,2);
  assert.equal(f.options.get('settings.section').label,'星轨伴行');
  assert([...f.options.values()].every(row=>row.id==='firefly-companion'));
  assert.equal(hub.read().id,'firefly');
  assert.equal(pick('流萤·末光').props['aria-pressed'],true);
  assert.equal(pick('知更鸟·晴歌').props['aria-pressed'],false);
  const orig=f.model();
  assert.equal(orig.read().amount,130);assert.equal(orig.read().mode,'dawn');
  assert.equal(orig.read().fps,60);assert.equal(orig.read().scale,108);
  assert.deepEqual(writes,[]);
  pick('知更鸟·晴歌').props.onClick();
  assert(orig.read().disposed);
  assert.equal(f.model().read().pose,'listen');
  assert.equal(f.model().read().scale,61);
  assert(!f.model().consumeLaunch());
  assert.deepEqual(writes,[ACTIVE]);
  assert.equal(data.get(ACTIVE),'robin');
  assert.equal(data.get(FF),prev);
  orig.configure({mode:'night'});assert.equal(data.get(FF),prev);
  f.model().configure({pose:'song2',launch:false,scale:143,amount:130});
  assert.equal(f.model().read().amount,100);
  const robin=data.get(RB);
  assert.equal(data.get(FF),prev);
  pick('流萤·末光').props.onClick();
  assert.equal(f.model().read().margin,47);
  f.model().configure({margin:26});
  assert.equal(data.get(RB),robin);
  assert.equal(JSON.parse(data.get(FF)).margin,26);
  hub.select('robin');
  assert.equal(f.model().read().pose,'song2');assert.equal(f.model().read().launch,false);
  f.dispose();
  const after=start(Object.fromEntries(data));
  assert.equal(after.hub.read().id,'robin');
  assert.equal(after.f.model().read().pose,'song2');
  assert.equal(after.f.model().read().launch,false);
  after.f.dispose();
});
test('new installations, bad selection and corrupt legacy storage remain usable',()=>{
  for(const values of [{},{[FF]:'{invalid',[ACTIVE]:'non-skin'},{[ACTIVE]:'robin',[FF]:'{"mode":"night"}'}]){
    const {f,hub,writes}=start(values);
    assert.equal(hub.read().id,'robin');
    assert(f.model().consumeLaunch());assert(!f.model().consumeLaunch());
    assert(!hub.select('robin'));assert(!hub.select('__proto__'));assert(!hub.select(null));
    assert.deepEqual(writes,[]);f.dispose();
  }
});
test('blocked storage preserves per-character preferences until disposal',()=>{
  const {f,hub,writes}=start({},true);
  f.model().configure({fps:60,pose:'idle'});
  assert(hub.select('firefly'));
  f.model().configure({mode:'dawn',visible:false,amount:128});
  assert.equal(f.layers.size,0);
  assert(hub.select('robin'));assert(hub.read().storageError);
  assert.equal(f.model().read().fps,60);
  assert.equal(f.model().read().pose,'idle');
  assert.equal(f.model().read().visible,true);
  assert(hub.select('firefly'));assert.equal(f.model().read().amount,128);
  assert.equal(f.model().read().visible,false);assert.equal(f.layers.size,0);
  assert.deepEqual(writes,[]);f.dispose();
});
test('late callbacks, no duplicate active themes, listeners, slots or network across 24 switches',()=>{
  const {f,hub,env,writes}=start();
  const events=[];const stop=hub.subscribe(()=>events.push(hub.read()?.id));
  for(let i=0;i<24;i++){
    const old=f.model(),to=i%2?'robin':'firefly';
    assert(hub.select(to));assert(old.read().disposed);
    assert(!hub.select(to));assert.equal(f.layers.size,1);
    assert.equal(f.current.listeners.size,1);assert.equal(f.status.listeners.size,1);
    assert.equal(f.list.listeners.size,1);assert.equal(f.slots.size,2);
    assert.equal([...f.layers.keys()][0],'dsh-'+to+'-companion');
    const state=f.model().read();old.update({state:'never'});
    assert.equal(f.model().read(),state);assert.equal(env.requests(),0);
  }
  assert.equal(events.length,24);assert.equal(writes.length,24);
  stop();f.dispose();f.dispose();hub.dispose();
  assert.equal(f.layers.size+f.current.listeners.size+f.status.listeners.size+f.slots.size,0);
  assert(!hub.select('firefly'));assert.equal(hub.read(),null);
});
test('failed skin startup restores prior skin and never persists failed selection',()=>{
  const {f,hub,writes}=start();
  const override=f.ctx.theme.overrideTokens;
  f.ctx.theme.overrideTokens=(id,tokens)=>{
    if(id==='dsh-firefly-companion')throw Error('synthetic theme rejection');
    return override(id,tokens);
  };
  assert(!hub.select('firefly'));assert(hub.read().failed);
  assert.equal(hub.read().id,'robin');assert.equal(f.current.listeners.size,1);
  assert.deepEqual([...f.layers.keys()],['dsh-robin-companion']);assert.deepEqual(writes,[]);
  f.ctx.theme.overrideTokens=override;
  assert(hub.select('firefly'));f.dispose();assert.equal(f.layers.size,0);
});
test('both skin adapters, summer party and shared assets are in one static loader',()=>{
  const source=read('lib/client.js');
  for(const token of ['window.__ModuleLoader__.load(','require("react")','function apply(ctx) {','function makeFirefly()','function makeRobin()','const SummerPlayer=','const FireflyAtlas=','const summerAssets=']){
    assert.equal(source.split(token).length,2,token);
  }
  assert(source.includes('--robin-balls'));assert(source.includes('SummerPlayer.assets.balls'));
  assert(source.includes('data-robin'));assert(source.includes('FireflyMotion'));
  assert(source.includes('"signing":"data:image/'));assert(source.includes('"balls":"data:image/'));
});
