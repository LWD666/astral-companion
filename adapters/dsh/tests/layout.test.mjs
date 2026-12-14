import {assets} from '../tools/skin.mjs';
import {read} from './fixture.mjs';
import vm from 'node:vm';
import assert from 'node:assert/strict';
import test from 'node:test';
const {box,dock,overlaps}=vm.runInNewContext(assets.join('\n')+'\n'+read('src/client/layout.js')+'\n;({box,dock,overlaps})');
const base={width:1600,height:960,main:box(200,50,1600,960),sidebar:box(0,0,200,960),
  flow:box(500,50,1300,960),blocks:[box(200,820,1600,960)]};
function layout(data={},settings={}) {
  const d={...base,...data};
  const r=dock(d,{scale:100,margin:12,...settings});
  assert(r.w>0&&r.h>0&&r.x>=0&&r.y>=0);
  assert(Math.abs(r.w/r.h-1650/1584)<1e-6);
  const area=box(r.x,r.y,r.x+r.w,r.y+r.h);
  assert(area.right<=d.width+.01&&area.bottom<=d.height+.01);
  return {...r,rect:area};
}
for (const mode of ['dawn','night','native']) test(mode+' protects subject, editor and left column',()=>{
  const r=layout({},{mode,scale:150});
  assert(!r.quiet&&!overlaps(r.rect,base.blocks[0])&&!overlaps(r.rect,base.sidebar));
  assert(r.rect.right-790/1650*r.w>=base.flow.right);
  assert(r.fade>0&&r.fade<.53);
});
test('right auxiliary panel and expanded composer change scale without clipping',()=>{
  const rightbar=box(1180,0,1600,960),editor=box(200,550,1180,960);
  const r=layout({rightbar,flow:box(380,48,1030,960),blocks:[editor]});
  assert(!overlaps(r.rect,rightbar)&&!overlaps(r.rect,editor)&&r.w<layout().w);
});
test('menu and approval displace without hiding the actor',()=>{
  const blocks=[...base.blocks,box(1220,440,1600,810),box(860,720,1450,920)];
  const r=layout({blocks});
  assert(blocks.every(b=>!overlaps(r.rect,b)));
  assert(r.w>100);
});
test('compact viewport, full overlay and absent markers retain the complete view',()=>{
  const d={width:380,height:640,main:null,sidebar:null,flow:box(12,0,370,620),blocks:[box(0,510,380,640)]};
  const r=layout(d);
  assert(r.quiet&&r.rect.bottom<510&&r.w>100);
  assert(layout({...d,blocks:[box(0,0,380,640)]}).quiet);
  assert(!layout({...d,flow:null,blocks:[]}).quiet);
});
test('zoom and margin apply in a clear viewport',()=>{
  const r=layout({flow:null},{margin:33,scale:50});
  assert.equal(r.rect.right,1567);
  assert(r.w<layout({flow:null}).w);
});

test('hero uses free corner below centered controls and protects the separate bottom row',()=>{
  for(const width of [1280,1440,1600,1920]){
    const center=(width+200)/2;
    const blocks=[box(center-400,427,center+400,596),box(0,934,width,960)];
    const r=layout({hero:true,width,main:box(200,80,width,934),blocks});
    assert(r.w>=(width<1440?330:width<1600?370:410)&&!r.fade&&!r.quiet);
    const occupied=r.corner?[box(r.x+.46*r.w,r.y,r.rect.right,r.rect.bottom),
      box(r.x,r.y+.22*r.h,r.rect.right,r.rect.bottom)]:[r.rect];
    assert(blocks.every(b=>occupied.every(a=>!overlaps(a,b))));
  }
});
test('no safe space hides the actor until a modal closes',()=>{
  assert(layout({hero:true,blocks:[box(0,0,1600,960)]}).hidden);
});
