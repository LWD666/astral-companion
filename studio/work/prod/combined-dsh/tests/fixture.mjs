import { readFileSync } from 'node:fs';
import assert from 'node:assert/strict';
import vm from 'node:vm';
export const read = name => readFileSync(new URL('../dsh-firefly-companion/' + name, import.meta.url), 'utf8');
export const pkg = JSON.parse(read('package.json'));
export function store(value) {
  const listeners = new Set();
  return { listeners, getSnapshot:()=>value,
    subscribe(fn) { listeners.add(fn); return ()=>listeners.delete(fn); },
    set(next) { value=next; for (const fn of listeners) fn(); } };
}
export function fixture() {
  const slots = new Map(), remote = new Map(), layers = new Map(), stops = [], options=new Map();
  const current = store({key:'A'}), status = store(new Map([['A',{running:false}]]));
  const list = store({byId:{}});
  function add(map,key,value) {
    assert(!map.has(key));
    map.set(key,value);
    return ()=>map.delete(key);
  }
  const ctx = {
    uiSession:{adapter:{current},sessionStatus:status}, sessions:{list},
    remote:{$on:(name,fn)=>add(remote,name,fn)},
    slots:{inject:(_,fn)=>fn(), register:(opts,fn)=>{options.set(opts.name,opts);return add(slots,opts.name,fn);}},
    theme:{register:()=>()=>{},overrideTokens:(id,tokens)=>{layers.set(id,tokens);return ()=>{if(layers.get(id)===tokens)layers.delete(id);};}},
    effect(fn) { stops.push(...fn()); }
  };
  // DSH 0.3.0-rc.1 provides the status table as the separate service
  // `uiSession.sessionStatus`, so the plugin declares it in inject.
  ctx['uiSession.sessionStatus'] = status;
  const dispose = ()=>{ for (const stop of stops.splice(0).reverse()) stop(); };
  const hub=()=>slots.get('settings.section')().props.hub;
  const model = ()=>hub().read().model;
  return { ctx, current, status, list, slots, remote, layers, dispose, model, hub, options };
}

export function load(gl = null,extra = {}) {
  const frames = new Map(), docEvents = new Map(), canvasEvents = new Map();
  let serial = 0, requests = 0, copied, registered, canvas, mounted, cleanup;
  const winEvents=new Map(), observers=new Set(), mediaEvents=new Map(), nodes=new Set();
  const listeners = map => ({
    addEventListener(k,f){if(!map.has(k))map.set(k,new Set());map.get(k).add(f);},
    removeEventListener(k,f){const set=map.get(k);set?.delete(f);if(!set?.size)map.delete(k);}
  });
  const dispatch=(map,k,e)=>{for(const fn of map.get(k)||[])fn(e);};
  const scope={hasAttribute:()=>false,prepend(el){nodes.add(el);}};
  const head={appendChild(){}};
  const document = { ...listeners(docEvents), head,hidden:false, hasFocus:()=>true,body:scope,documentElement:scope,
    querySelectorAll:()=>[],createElement(tag) {
    if(tag==='style')return {setAttribute(){},replaceChildren(){},remove(){}};
    assert(['canvas','div','img','i'].includes(tag));
    return canvas = { tag, after(el){nodes.add(el)}, appendChild(el){el.parent=this},contains(){return false;},...listeners(canvasEvents), setAttribute(k,v){this[k]=v;},style:{setProperty(k,v){this[k]=v}},clientWidth:420,clientHeight:400,
      getContext:type=>type==='2d'?{drawImage(){},createLinearGradient:()=>({addColorStop(){}}),fillRect(){}}:gl,
      remove(){nodes.delete(this);mounted=nodes.size>0;} };
  }};
  class Observer {
    constructor(fn){this.fn=fn;observers.add(this)}
    observe(){} unobserve(){} disconnect(){observers.delete(this)}
  }
  let bitmaps=0;
  async function createImageBitmap(blob) {
    const data=Buffer.from(await blob.arrayBuffer());
    bitmaps++;
    const webp=data.toString('ascii',12,16);
    const [width,height]=webp==='VP8X'?[data.readUIntLE(24,3)+1,data.readUIntLE(27,3)+1]:
      webp==='VP8 '?[data.readUInt16LE(26),data.readUInt16LE(28)]:[data.readUInt32BE(16),data.readUInt32BE(20)];
    return {width,height,close(){bitmaps--;}};
  }
  const React = {
    createElement:(type,props,...children)=>({type,props,children}),
    useState:v=>[v,()=>{}], useSyncExternalStore:(_,read)=>read(),
    useRef:()=>({current:{appendChild(el){nodes.add(el);mounted=true;},contains:()=>false}}),
    useLayoutEffect:fn=>{ cleanup=fn(); }
  };
  const blocked = function(){ requests++; throw Error('Network forbidden'); };
  let now=0;
  const window = { ...listeners(winEvents), innerWidth:1500,innerHeight:900,devicePixelRatio:1,
    matchMedia:()=>({...listeners(mediaEvents),matches:false}),
    ResizeObserver:Observer,MutationObserver:Observer,createImageBitmap,fetch:blocked, XMLHttpRequest:blocked, WebSocket:blocked, EventSource:blocked,
    navigator:{sendBeacon:blocked,clipboard:{writeText:async v=>{copied=v;}}},
    requestAnimationFrame:fn=>{frames.set(++serial,fn);return serial;},
    cancelAnimationFrame:id=>frames.delete(id), document,
    __ModuleLoader__:{load(mod){ assert(!registered); registered=mod; }} };
  Object.assign(window,{setTimeout,clearTimeout,performance:{now:()=>now},atob,Blob});
  Object.assign(window,extra);
  window.window = window;
  vm.runInNewContext(extra.source??read('lib/client.js'),window,{codeGeneration:{strings:false,wasm:false}});
  assert.equal(registered.id,pkg.name);
  const client = registered.factory(name=>{assert.equal(name,'react');return React;});
  const unwrap=n=>typeof n?.type==='function'?unwrap(n.type(n.props)):n?.children?{...n,children:n.children.map(unwrap)}:n;
  const render = (f,name='settings.section')=>unwrap(f.slots.get(name)());
  const tick = time=>{now=time;const pending=[...frames.values()];frames.clear();for(const fn of pending)fn(time);};
  return { client, render, tick, frames, document, docEvents, canvasEvents, nodes,
    winEvents,dispatch,observers,mediaEvents,bitmaps:()=>bitmaps,
    canvas:()=>canvas, mounted:()=>mounted, unmount:()=>cleanup?.(),
    copied:()=>copied, requests:()=>requests };
}
