import {readFileSync} from 'node:fs';
import {read} from './fixture.mjs';
import vm from 'node:vm';
import assert from 'node:assert/strict';
import test from 'node:test';
const {box,dock,overlaps}=vm.runInNewContext(readFileSync(new URL('../../dshbuild/src/layout.js',import.meta.url),'utf8')+'\n;({box,dock,overlaps})');
const base={width:1600,height:960,main:box(200,50,1600,960),sidebar:box(0,0,200,960),
  flow:box(500,50,1300,960),blocks:[box(200,820,1600,960)]};
function layout(data={},settings={}) {
  const d={...base,...data};
  const r=dock(d,{scale:100,margin:12,...settings});
  assert(r.w>0&&r.h>0&&r.x>=0&&r.y>=0);
  assert(Math.abs(r.w/r.h-3/2)<1e-6);
  const area=box(r.x,r.y,r.x+r.w,r.y+r.h);
  assert(area.right<=d.width+.01&&area.bottom<=d.height+.01);
  return {...r,rect:area};
}
for (const mode of ['sunny','native']) test(mode+' protects subject, editor and left column',()=>{
  const r=layout({},{mode,scale:150});
  assert(!r.quiet&&!overlaps(r.rect,base.blocks[0])&&!overlaps(r.rect,base.sidebar));
  assert(r.rect.right-790/1650*r.w>=base.flow.right);
  if(mode==='native')assert(!overlaps(r.rect,base.flow));
  else {
    assert(r.w>500&&r.fade>0);
    assert(r.x+r.fade>=base.flow.right);
    assert(r.x+r.w*.57>base.flow.right);
  }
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
test('compact chat and full modal preserve existing layout rules',()=>{
  const d={width:380,height:640,main:box(0,0,380,640),sidebar:null,flow:box(12,0,370,620),blocks:[box(0,510,380,640)]};
  const r=layout(d);
  assert(r.hidden);
  assert(layout({...d,blocks:[box(0,0,380,640)]}).hidden);
  assert(!layout({...d,flow:null,blocks:[]}).quiet);
});
test('unknown pages and stale chats cannot host a full-length actor',()=>{
  for(const [width,height] of [[1500,1224],[1492,1232],[430,900]]) {
    for(const state of [{main:null},{globalPanel:true,main:box(0,0,width,height)}]) {
      const result=dock({width,height,...state},{scale:150,margin:0});
      assert.equal(result.hidden,true);
      assert.equal(result.w,0);
      assert.equal(result.h,0);
    }
  }
});
const heading={panel:box(250,40,1500,920),title:box(300,70,420,98),
  actions:box(1240,68,1450,102),obstacles:[]};
function focus(overrides={},settings={}) {
  return dock({...base,globalPanel:true,heading:{...heading,...overrides}},
    {scale:100,margin:12,...settings});
}
test('focus badge stays between title and toolbar regardless of chat zoom',()=>{
  for(const scale of [45,80,100,150]) {
    const r=focus({},{scale});
    assert(r.focus&&!r.hidden&&r.w===r.h&&r.w>=36&&r.w<=72);
    assert(r.x+r.w<heading.actions.left && r.x>heading.title.right);
    assert(r.y>=heading.panel.top+6);
  }
});
test('scrolled, crowded or obstructed headers never fall back to the list',()=>{
  for(const bad of [{title:box(310,4,420,30)},{actions:box(450,68,530,102)},
      {obstacles:[box(1120,38,1300,112)]},{title:null}])assert(focus(bad).hidden);
  assert(focus({obstacles:[box(1150,110,1400,300)]}).w<focus().w);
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
test('sunny actor expands in a wide conversation without covering hard controls',()=>{
  for(const width of [1280,1536,1600,1920,2440])for(const scale of [65,100,130,150]){
    const right=width*.82,editor=box(360,747,width-22,940);
    const flow=box(230,60,right,846);
    const r=layout({width,main:box(220,50,width,960),flow,blocks:[editor]},{mode:'sunny',scale});
    assert(!r.hidden&&!overlaps(r.rect,editor));
    if(r.fade){assert(r.x+r.fade>=right);assert(r.x+.57*r.w>right);}
    assert(r.rect.left>=220);
  }
});
test('no part of the click zone can overlap a menu or a composer in sunny mode',()=>{
 const modal=box(1280,400,1600,890),input=box(200,825,1600,940);
 const r=layout({blocks:[modal,input]},{mode:'sunny'});
 assert(r.hidden||[modal,input].every(b=>!overlaps(b,r.rect)));
 const busy=layout({flow:box(220,48,1555,946),blocks:[input]},{mode:'sunny'});
 assert(busy.hidden);
});

const doc={createRange:()=>({
  selectNodeContents(el){this.node=el},
  getBoundingClientRect(){return this.node.label},
  getClientRects(){return this.node.lines}
})};
const scope={document:doc};
const {seatLines,panelHeading,seatMask}=vm.runInNewContext(
  ['layout','scene'].map(file=>readFileSync(new URL('../../dshbuild/src/'+file+'.js',import.meta.url),'utf8')).join('\n')+
  '\n;({seatLines,panelHeading,seatMask})',scope);
function stage(open=true,top=780,obstacles=[]){
  const l=open?280:0,cx=(l+1536)/2;
  const card=box(cx-418,top,cx+418,900);
  const input={width:1536,height:912,main:box(l,80,1536,912),sidebar:box(0,0,l,912),
    flow:box(cx-410,80,cx+410,900),seat:{card,obstacles},blocks:[box(l,top,1536,912),card,...obstacles]};
  return {actor:layout(input,{mode:'sunny'}),card,input};
}
test('0.4 sidebar open and closed keep face and signature clear of the rounded composer',()=>{
  for(const open of [true,false]){
    const {actor:r,card}=stage(open);
    assert(r.w>=(open?420:690)&&r.rect.bottom===900&&r.x+r.hitInset>=card.right);
    assert(r.x+r.w*.62>card.right&&r.y+r.h*.32<card.top);
    assert(r.cut.top<=card.top-r.y&&r.cut.right>=card.right-r.x);
    const paint=seatMask(r);
    assert(paint.clipPath.startsWith('path(')&&paint.mask==='none');
  }
});
test('0.4 multiline composer lifts the seated character without changing zoom',()=>{
  for(const open of [true,false]){
    const {actor:normal}=stage(open);
    for(const top of [768,720,676,605,500]){
      const {actor:r}=stage(open,top);
      assert.equal(r.w,normal.w);
      assert(r.y<=normal.y&&r.y+r.h*.49<=top);
    }
  }
});
test('0.4 seat never renders over a menu, right editor, native mode or hero card',()=>{
  const menu=box(1320,600,1536,912);
  const {actor:r}=stage(true,780,[menu]);assert(!r.cut&&!overlaps(menu,r.rect));
  const {input,card}=stage();
  assert(!layout(input,{mode:'native'}).cut);
  assert(!layout({...input,hero:true},{mode:'sunny'}).cut);
  const rightbar=box(1152,40,1536,912);
  const p=layout({...input,rightbar},{mode:'sunny'});
  assert(!p.cut&&p.rect.right<=rightbar.left&&!overlaps(card,p.rect));
});
test('0.4 scrollback masks actual lines and controls without erasing the entire group',()=>{
  const {actor:r,card}=stage();
  let reads=0;
  const rows=Array.from({length:240},(_,i)=>{
    const top=650+(i-51)*80;
    return {getBoundingClientRect(){reads++;return {...box(498,top,1318,top+64),width:820,height:64}},
      lines:[{...box(498,top,1230,top+22),width:732,height:22}],
      querySelectorAll:()=>[{getBoundingClientRect:()=>box(1110,top+44,1290,top+62)}]};
  });
  const flow={querySelectorAll:q=>q==='[data-chat-flow-kind]'?rows:[],getBoundingClientRect:()=>box(498,0,1318,912)};
  const bands=seatLines(flow,r,card);
  assert(reads<60&&bands.length>=4&&!bands.some(([y,b])=>b-y>=r.h));
  const paint=seatMask({...r,bands});
  assert(paint.mask.includes('transparent 138px')&&paint.mask.includes('transparent 198px')&&paint.mask.includes('black,black'));
});
test('0.4 sticky title uses the glyph range and supports tabs and crowded toolbars',()=>{
  const entry=(rect,el={})=>({rect,el});
  const host={},head={},title=entry(box(296,50,1270,82),{label:{right:330,width:34}});
  const page=entry(box(280,40,1536,912),host);
  let tabs=[],tools=entry(box(1309,50,1520,82));
  function measure(){
    const data=panelHeading(page,(el,q)=>el===host?[entry(box(280,40,1536,92),head)]:el!==head?[]:
      q.includes('tabs')?tabs:q.includes('title')?[title]:q.includes('toolbar')?[tools]:[tools,...tabs],1536,912);
    return dock({globalPanel:true,heading:data},{margin:12,scale:100});
  }
  assert.equal(measure().w,38);
  tabs=[entry(box(296,50,438,82)),entry(box(445,50,556,82))];
  assert.equal(measure().w,38);
  tools=entry(box(574,50,1520,82));
  assert(measure().hidden);
});
test('Robin spans the caption, navigation and plugin page with one soft scene',()=>{
  const js=read('lib/client.js'), start=js.lastIndexOf('function skinCSS('), end=js.indexOf('class RobinTheme',start);
  assert(start>=0 && end>start);
  const skin=vm.runInNewContext(js.slice(start,end)+';skinCSS');
  const render=(glass,blur)=>skin({mode:'sunny',glass,blur});
  const css=render(true,16);
  assert.match(css,/--robin-soft:blur\(3\.52px\)/);
  assert.match(render(false,16),/--robin-soft:none/);
  assert.match(render(true,0),/--robin-soft:none/);
  assert.match(css,/mask-composite:intersect/);
  assert.match(css,/\[data-plugin-body\]\[data-robin-scrolled\]/);
  assert.doesNotMatch(css,/_sidebarCol[^{}\n]*::before|#f9fdffb8/);
});

