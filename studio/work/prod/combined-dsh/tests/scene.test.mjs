import {fixture, load, read} from './fixture.mjs';
import assert from 'node:assert/strict';
import test from 'node:test';

// The production player is parsed and registered in host.test. Replace only the
// rendering boundary here to exercise the DSH scene without an Electron window.
function setup({reduced=false,stored}={}) {
  const calls=[], controls={};
  const source=read('lib/client.js').replace(/\/\/ BEGIN shared player[\s\S]*?\/\/ END shared player/, 'const SummerPlayer=window.renderBoundary;');
  const f=fixture(), env=load(null,{source,getComputedStyle:()=>({visibility:'visible'}),
    matchMedia:()=>({matches:reduced,addEventListener(){},removeEventListener(){}}),
    localStorage:{getItem:k=>k==='dsh-robin-companion.ui.v1'?JSON.stringify(stored):null,setItem(){}},
    renderBoundary:{assets:{beach:'synthetic',balls:'synthetic'},mount(el,opt){
      const api={ready:false,configure(v){Object.assign(opt,v);},
        sign:()=>calls.push('sign'),play:()=>calls.push('play'),destroy:()=>calls.push('destroy')};
      Object.assign(controls,{el,opt,ready:()=>{api.ready=true;opt.onStatus({ready:true,gpu:true});}});
      return api;
    }}
  });
  let modal=false;
  const main={getBoundingClientRect:()=>({left:200,top:60,width:1300,height:840,right:1500,bottom:900}),
    getAttribute:()=>'hero',closest:()=>null,querySelectorAll:()=>[]};
  env.document.querySelectorAll=sel=>{
    if(sel.startsWith('[data-conversation-content]'))return [main];
    if(modal&&sel.startsWith('[data-menu-popup]'))return [main];
    return [];
  };
  const pop=v=>{modal=v;env.dispatch(env.winEvents,'resize');env.tick(50);};
  env.client.apply(f.ctx);
  const model=f.model();
  const overlay=()=>env.render(f,'shell.overlay');
  const el=overlay();
  assert(!('inert' in el.props));
  assert.equal(el.props.style.pointerEvents,'none');
  assert.equal(controls.el.style.pointerEvents,'none');
  assert.equal(parseFloat(controls.el.style.width)/parseFloat(controls.el.style.height),1.5);
  return {calls,controls,pop,f,model,env,overlay};
}
test('automatic intro once, real-time poses, explicit replay, hide and release',()=>{
  const {controls,calls,f,model,env,overlay}=setup();
  controls.ready();
  assert.deepEqual(calls,['play']);
  for(const [state,pose] of [['running','listen'],['tool','listen'],['responding','song2'],['waiting','idle'],['completed','signing']]){
    model.update({state});assert.equal(controls.opt.pose,pose);
  }
  assert.deepEqual(calls,['play']); // successful turns must not write a signature
  model.configure({fps:60,pose:'idle',link:false});
  assert.equal(controls.opt.fps,60);
  assert.equal(controls.opt.pose,'idle');
  model.request('sign');model.request('play');model.request('invalid');
  assert.deepEqual(calls,['play','sign','play']);
  model.configure({visible:false});
  assert.equal(f.layers.size,0);
  assert.equal(env.observers.size,0);
  model.configure({visible:true});overlay();controls.ready();
  assert.deepEqual(calls,['play','sign','play','destroy']);
  f.dispose();env.unmount();
  assert.equal(calls.filter(x=>x==='destroy').length,2);
  assert.equal(env.observers.size+env.winEvents.size+env.docEvents.size+env.frames.size,0);
});
test('obstructed actor queues only one explicit signature until the dialog is gone',()=>{
  const {controls,calls,pop,f,model}=setup({stored:{launch:false}});
  controls.ready();pop(true);
  assert(!controls.opt.active);
  assert.equal(model.read().dock,'hidden');
  model.request('sign');model.request('sign');
  assert.deepEqual(calls,[]);
  pop(false);
  assert.deepEqual(calls,['sign']);
  assert(controls.opt.active);
  model.configure({mode:'native'});
  assert.equal(model.read().sky,'off');
  assert.equal(f.layers.size,0);
  f.dispose();
});
test('reduced motion honors intro opt-out even on replay',()=>{
  const {controls,calls,f,model}=setup({reduced:true});
  controls.ready();model.request('play');
  assert.deepEqual(calls,[]);
  assert(controls.opt.reduced);
  f.dispose();
});
test('switch removes beach, festival and actor, drops delayed signature and stale ready callback',()=>{
  const {controls,calls,pop,f,model,env,overlay}=setup();
  assert.deepEqual([...env.nodes].map(n=>n['data-robin']).sort(),['actor','beach','festival']);
  pop(true);model.request('sign');
  const stale=controls.ready;
  assert(f.hub().select('firefly'));
  assert.equal(env.nodes.size,0);
  assert.equal(env.observers.size+env.frames.size+env.docEvents.size+env.winEvents.size,0);
  assert(model.read().disposed);
  stale();assert.deepEqual(calls,['destroy']);assert(!model.read().ready);
  pop(false);f.hub().select('robin');overlay();controls.ready();
  assert.equal(env.nodes.size,3);assert.deepEqual(calls,['destroy']);
  f.model().request('play');assert.deepEqual(calls,['destroy','play']);
  f.model().configure({scene:false});assert.equal(env.nodes.size,1);
  f.dispose();assert.equal(env.nodes.size,0);
  assert.deepEqual(calls,['destroy','play','destroy']);
});
