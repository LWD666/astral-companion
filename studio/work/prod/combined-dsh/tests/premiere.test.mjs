import {read} from './fixture.mjs';
import {createHash} from 'node:crypto';
import vm from 'node:vm';
import assert from 'node:assert/strict';
import test from 'node:test';

// Compile only the public movie layer from the packed DSH entry. No access to
// the user's DOM or external services. Native rendering is checked separately.
const client=read('lib/client.js');
const start=client.indexOf('function premiere(');
const end=client.indexOf('\n}',start)+2;
assert(start>0 && end>start);
const script=client.slice(start,end);
const prefix='data:video/mp4;base64,';
const payload=script.indexOf(prefix)+prefix.length;
const bytes=Buffer.from(script.slice(payload,script.indexOf("'",payload)),'base64');
test('Robin · embeds exactly one verified silent MP4 in the DSH entry',()=>{
  assert.equal(client.indexOf(prefix),client.lastIndexOf(prefix));
  assert.equal(createHash('sha256').update(bytes).digest('hex'),'23bbb0b6e5d3a599b78bd49e9994902388a0602cab8f4600d65dbda5409ebbb2');
  assert.equal(bytes.toString('ascii',4,8),'ftyp');
  assert.ok(!bytes.includes('soun'));
  assert.ok(bytes.includes('vide'));
});
const minimal=script.slice(0,payload)+'AQ=='+script.slice(script.indexOf("'",payload));
const webStart=client.indexOf('function embeddedPremiere(')
const webEnd=client.indexOf('function mount(root,options={})',webStart)
assert(webStart>0&&webEnd>webStart)
const webGlue=client.slice(webStart,webEnd)
test('Robin · full viewport uses centered cover and an opaque backing until fade',()=>{
  const pane={root:{style:{}},video:{style:{}}},host={},options={}
  const mount=vm.runInNewContext(webGlue+';embeddedPremiere',{premiere:(parent,opt)=>{
    assert.equal(parent,host);assert.equal(opt,options);return pane
  }})
  assert.equal(mount(host,options),pane)
  assert.equal(pane.video.style.objectFit,'cover')
  assert.equal(pane.video.style.objectPosition,'50% 50%')
  assert.equal(pane.root.style.background,'#071528')
})
test('Robin · only the obscured rig is throttled and the normal rate resumes after skip or finish',()=>{
  const rate=vm.runInNewContext(webGlue+';drawingRate')
  for(const fps of [30,60]){
    assert.equal(rate({independent:true},fps,false),15)
    assert.equal(rate(null,fps,false),fps)
    assert.equal(rate(null,fps,true),12)
    assert.equal(rate({independent:false},fps,false),60)
  }
})
function fixture({native=false,block=false,resources={}}={}) {
  let now=50,timer,callback,warmed=0,plays=0,cancelled=0,removeCount=0;
  const finishes=[],animations=[];
  const createElement=tag=>({
    style:{},dataset:{},setAttribute(){},append(){},appendChild(){},removeAttribute(k){delete this[k]},
    remove(){removeCount++},load(){},pause(){},duration:7,videoWidth:1920,readyState:0,currentTime:0,
    play(){plays++;return block?Promise.reject(Error('no play')):Promise.resolve()},
    requestVideoFrameCallback(f){callback=f;return 42},cancelVideoFrameCallback(id){assert.equal(id,42);callback=null},
    getVideoPlaybackQuality(){return {totalVideoFrames:420,droppedVideoFrames:0}},
    animate(data,options){animations.push({data,options});return {cancel(){cancelled++}}}
  });
  const startMovie=vm.runInNewContext('('+minimal+')',{
    ...resources,document:{createElement},performance:{now:()=>now},
    setTimeout(f){timer=f;return 7},clearTimeout(){timer=null}
  });
  const api=startMovie(createElement('body'),{native,onWarm(){warmed++},finish(...a){finishes.push(a)}});
  const video=api.video;
  return {api,video,finishes,animations,timeout(){timer()},load(){video.readyState=3;video.onloadeddata();video.oncanplay()},
    frame(t){now+=17;video.currentTime=t;callback(now,{mediaTime:t})},
    report(){return {warmed,plays,cancelled,removeCount,stopped:!timer&&!callback}}};
}
test('Robin · waits for a decoded frame, warms once, crossfades and releases the surface',()=>{
  const f=fixture();const {api,video}=f;
  assert.equal(api.present(),false);video.oncanplay();assert.equal(api.ready,false);
  video.readyState=2;video.onloadeddata();assert.equal(api.ready,false);
  assert.equal(video.muted,true);assert.equal(video.defaultMuted,true);assert.equal(video.loop,false);
  f.load();assert.equal(f.report().plays,1);assert.equal(api.present(),false);
  f.frame(4.55);assert.equal(f.report().warmed,0);
  f.frame(5.2);assert.equal(f.report().warmed,0);f.frame(5.9);video.ontimeupdate();f.frame(6.40);f.frame(6.90);
  assert.equal(f.animations.length,1);assert.equal(f.animations[0].data.at(-1).opacity,0);
  assert.ok(f.animations[0].options.duration>500&&f.animations[0].options.duration<650);
  const finish=video.onended;finish();finish();api.destroy();
  assert.equal(f.finishes.length,1);assert.equal(f.finishes[0][0],'done');
  assert.equal(f.finishes[0][1].total,420);assert.equal(api.playing,false);
  assert.deepEqual(f.report(),{warmed:1,plays:1,cancelled:1,removeCount:1,stopped:true});
});
test('Robin · abort and skip cancel scheduled callbacks even before first paint',()=>{
  for(const ready of [true,false]){
    const f=fixture();const late=f.video.onloadeddata;
    if(ready)f.load();f.api.destroy();late();f.api.destroy();
    assert.equal(f.api.present(),false);assert.equal(f.finishes.length,0);
    assert.equal(f.report().removeCount,1);assert.equal(f.report().stopped,true);
    assert.equal(f.video.src,undefined);assert.equal(f.api.playing,false);
  }
});
test('Robin · timeout, bad data or rejected autoplay cannot cover the editor',async()=>{
  for(const reason of ['timeout','decode','blocked']){
    const f=fixture({block:true});
    if(reason==='timeout')f.timeout();else if(reason==='decode')f.video.onerror();else {f.load();await Promise.resolve();await Promise.resolve()}
    assert.equal(f.finishes.length,1);assert.equal(f.finishes[0][0],reason);
    assert.equal(f.report().removeCount,1);assert.equal(f.report().stopped,true);
  }
});
test('Robin · native mode waits for position and reports waits separately from frame drops',()=>{
  const f=fixture({native:true});f.load();
  assert.equal(f.report().plays,0);assert.equal(f.api.present(),true);assert.equal(f.api.present(),false);
  f.video.onwaiting();f.frame(1);f.video.onwaiting();f.frame(6.6);f.video.onended();
  const q=f.finishes[0][1];assert.equal(q.stalls,1);assert.equal(q.dropped,0);
  assert.equal(q.warm,true);assert.equal(q.fading,true);
});
test('Robin · local video buffer released after skip, completion, or fallback to embedded bytes',()=>{
  for(const route of ['skip','done','fallback']){
    const calls=[];
    const resources={
      Uint8Array:{fromBase64:s=>Buffer.from(s,'base64')},Blob,
      URL:{createObjectURL(blob){assert.equal(blob.type,'video/mp4');assert.equal(blob.size,1);return 'blob:film'},
        revokeObjectURL(s){calls.push(s)}}
    };
    const f=fixture({resources});assert.equal(f.video.src,'blob:film');
    if(route==='fallback'){f.video.onerror();assert.equal(f.video.src,prefix+'AQ==')}
    if(route!=='skip'){f.load();f.video.onended()}
    f.api.destroy();f.api.destroy();
    assert.deepEqual(calls,['blob:film']);
  }
});
test('Robin · play on a stable surface, bound the wait and cancel a skipped first frame',()=>{
  for(const route of ['ready','timeout','skip']){
    let raf;
    const f=fixture({resources:{
      requestAnimationFrame(fn){raf=fn;return 999},
      cancelAnimationFrame(id){assert.equal(id,999);raf=null}
    }});
    f.load();assert.equal(f.report().plays,0);
    if(route==='skip'){f.api.destroy();assert.equal(raf,null);continue}
    raf(186);assert.equal(f.report().plays,0);
    if(route==='ready'){
      f.video.readyState=4;
      for(let i=1;i<=7;i++)raf(186+17*i);
    }else raf(1410);
    assert.equal(f.report().plays,1);f.api.destroy();
  }
});
