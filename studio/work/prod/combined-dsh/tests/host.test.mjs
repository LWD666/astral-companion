// No extraction, no profile reads. Only installed program code.
import { openSync, readSync, closeSync, readFileSync } from 'node:fs';
import assert from 'node:assert/strict';
import test, {after} from 'node:test';
import vm from 'node:vm';
import { pkg, fixture, load, store } from './fixture.mjs';
import * as host from '../dsh-firefly-companion/lib/index.js';

const fd=openSync(process.env.DSH_ASAR,'r');
after(()=>closeSync(fd));
function bytes(length,pos) {
  const b=Buffer.alloc(length);
  assert.equal(readSync(fd,b,0,length,pos),length);
  return b;
}
const header=bytes(16,0);
const offset=8+header.readUInt32LE(4);
const tree=JSON.parse(bytes(header.readUInt32LE(12),16));
function get(path) {
  const f=path.split('/').reduce((node,name)=>node.files[name],tree);
  return bytes(f.size,offset+Number(f.offset)).toString();
}
const lib=(name,file='lib/index.js')=>get('dsh/node_modules/@deepseek-ai/'+name+'/'+file);
test('ASAR DSH metadata parsers, Web client dependencies, slots, active session and event contracts',()=>{
  assert.equal(JSON.parse(get('package.json')).version,'0.4.0-rc.1');
  assert.equal(pkg.engines.dsh,'^0.4.0-rc.1');
  assert.equal(pkg.dsh.client.platform,'web');
  assert(pkg.dsh.client.inject.includes('@deepseek-ai/dsh-client-ui-session-status'));
  assert(lib('dsh-client-ui-session-status','lib/client.js').includes('uiSession:sessionStatus'));
  assert.equal(pkg.dsh.client.immediately,true);
  const source=lib('dsh-client-modules');
  const parsers=['optionalStringArray','parseDshClient','clientExportOf'].map(n=>{
    const start=source.indexOf('function '+n+'(');
    assert(start>=0);
    return source.slice(start,source.indexOf('\n}',start)+2);
  }).join('\n');
  const api=vm.runInNewContext(parsers+'\n;({parseDshClient,clientExportOf})');
  const result=api.parseDshClient(pkg.name,pkg.dsh.client);
  assert.deepEqual(JSON.parse(JSON.stringify(result)),pkg.dsh.client);
  assert.equal(api.clientExportOf(pkg.name,pkg.exports),'./lib/client.js');
  for(const name of pkg.dsh.client.inject){
    const meta=JSON.parse(get('dsh/node_modules/'+name+'/package.json'));
    assert.equal(meta.dsh.client.platform,'web');
    assert.equal(meta.name,name);
    assert.equal(pkg.peerDependencies[name],'^'+meta.version);
  }
  const ui=name=>lib('dsh-client-ui-'+name,'lib/client.js');
  assert(ui('layout').includes('"shell.overlay":{kind:`list`'));
  assert(ui('settings-general').includes('"settings.section":{kind:`list`'));
  assert(ui('theme').includes('overrideTokens(source,tokens)'));
  assert(ui('theme').includes('--dsw-specific-sidebar-nav-item-active'));
  assert(ui('session').includes('pendingInteractions={getSnapshot:'));
  assert(ui('session').includes('this.adapter={current:this.current'));
  const session=lib('dsh-api-session-controller','lib/client.js');
  for(const part of ['MutableSessionEventSource=class','kind:`append`,entries','eventSource:session.eventSource'])assert(session.includes(part),part);
  for(const part of ['event.data.reason.kind','event.data.chunk.type','assistant/live-chunk','turn/end'])assert(ui('chat').includes(part),part);
  for(const marker of ['data-sidebar-mask','data-rightbar-col','data-shell-overlay'])assert(ui('layout').includes(marker));
  for(const marker of ['data-conversation-content','data-composer-seat'])assert(ui('conversation').includes(marker));
  assert(lib('dsh-plugin-manager').includes('case "path":'));
});

test('installed Cordis 4.3.0 activates and disposes host and browser plugins with synthetic services',async()=>{
  assert.equal(JSON.parse(lib('cordis','package.json')).version,'4.3.0');
  const url=src=>'data:text/javascript;base64,'+Buffer.from(src).toString('base64');
  const source=lib('cordis').replace('"@deepseek-ai/cosmokit"',JSON.stringify(url(lib('cosmokit'))));
  const { Context }=await import(url(source));
  const root=new Context();
  const server=root.plugin(host);
  await server;
  const f=fixture(), env=load();
  const stops=env.client.inject.map(name=>root.provide(name,f.ctx[name]));
  const browser=root.plugin(env.client);
  await browser;
  assert.equal(f.slots.size,2);
  assert.equal(f.current.listeners.size,1);
  const model=f.model();
  model.configure({mode:'native'});
  assert.equal(f.layers.size,0);
  assert(f.hub().select('firefly'));
  assert.equal(f.model().read().mode,'night');
  assert.equal(f.layers.size,1);
  assert.equal(f.current.listeners.size,1);
  assert.equal(f.slots.size,2);
  await browser.dispose();
  assert.equal(f.layers.size+f.slots.size+f.current.listeners.size+f.status.listeners.size+f.list.listeners.size,0);
  for(const stop of stops.reverse())await stop();
  await server.dispose();
});

function nativeModule(name) {
  let registration;
  const seed={
    '@deepseek-ai/dsh-client-ui-slots/client':{standardHookPropName:key=>'use'+key[0].toUpperCase()+key.slice(1)},
    '@deepseek-ai/cordis':{Service:class {constructor(ctx){this.ctx=ctx;}}},
    '@deepseek-ai/dsh-client-store':{notifySubscribers:set=>{for(const fn of set)fn();},defineStore:()=>({})}
  };
  const window={__ModuleLoader__:{load:mod=>{registration=mod;}}};
  vm.runInNewContext(lib('dsh-client-ui-'+name,'lib/client.js'),{window});
  return registration.factory(key=>seed[key]??{});
}
test('ASAR UiSession and ThemeRuntime with synthetic bindings and theme settings',()=>{
  const {UiSession}=nativeModule('session');
  const {ThemeRuntime}=nativeModule('theme');
  const f=fixture(), env=load(), releases=[];
  const ctx={effect:fn=>releases.push(fn()),emit(){},inject(){},
    remote:{$on:()=>()=>{}},slots:{bindStoreScope(){}}};
  const owner={sessionId:'demo',session:{},ctx:{effect:fn=>fn()}};
  f.list.set({ids:[],byId:{},phase:'ready'});
  const retention=store({retainedBy:{mainView:1}});
  const sessions={list:f.list,retainInfo:()=>retention,binding:()=>owner};
  const ui=f.ctx.uiSession=new UiSession(ctx,sessions);
  const theme=f.ctx.theme=new ThemeRuntime(ctx,store({}));
  const key='--dsw-specific-sidebar-nav-item-active';
  const other=theme.overrideTokens('existing',{[key]:{dark:'#123456',light:'#123456'}});
  env.client.apply(f.ctx);
  const model=f.model();
  const names=[...new Set(uiThemeNames())];
  function uiThemeNames(){
    return lib('dsh-client-ui-theme','lib/client.js').match(/--dsw-[\w-]+/g)
      .filter(k=>!/^--dsw-(font-|radius-|corner-shape|focus-ring-width)/.test(k));
  }
  const registered=theme.getTheme().themes.filter(t=>t.id.startsWith('dsh-robin-'));
  assert.equal(registered.length,1);
  assert.equal(names.length,263);
  for(const item of registered)assert.deepEqual(Object.keys(item.tokens).sort(),names.sort());
  assert.equal(theme.getTheme().active.tokens['--dsw-alias-bg-base'],'#e9f6ff');
  model.configure({mode:'sunny'});
  assert.equal(theme.getTheme().active.tokens['--dsw-alias-bg-base'],'#e9f6ff');
  assert.equal(model.read().state,'unknown');
  f.list.set({ids:['demo'],byId:{demo:{id:'demo',retainedBy:{mainView:1},running:false}},phase:'ready'});
  assert.equal(model.read().state,'idle');
  f.list.set({ids:['demo'],byId:{demo:{id:'demo',retainedBy:{mainView:1},running:true}},phase:'ready'});
  assert.equal(model.read().state,'running');
  model.configure({mode:'native'});
  assert.equal(theme.getTheme().active.tokens[key],'#123456');
  assert.equal(theme.getTheme().themes.length,2);
  model.configure({mode:'sunny'});
  assert(f.hub().select('firefly'));
  assert(model.read().disposed);
  assert.equal(theme.getTheme().themes.filter(t=>t.id.startsWith('dsh-robin-')).length,0);
  const stars=theme.getTheme().themes.filter(t=>t.id.startsWith('dsh-firefly-'));
  assert.equal(stars.length,2);
  for(const item of stars)assert.deepEqual(Object.keys(item.tokens).sort(),names.sort());
  f.model().configure({mode:'dawn'});
  assert.equal(f.model().read().state,'running');
  assert(f.hub().select('robin'));
  assert.equal(theme.getTheme().themes.filter(t=>t.id.startsWith('dsh-firefly-')).length,0);
  assert.equal(theme.getTheme().active.tokens['--dsw-alias-bg-base'],'#e9f6ff');
  f.dispose();
  assert.equal(theme.getTheme().themes.length,2);
  assert.equal(theme.getTheme().active.tokens[key],'#123456');
  other();
  for(const off of releases.reverse())off();
  assert.equal(f.list.listeners.size,0);
});

test('original controller feed with live append, settle, prepend and rebaseline',()=>{
  const src=lib('dsh-api-session-controller','lib/client.js');
  const start=src.lastIndexOf('function leaf(',src.indexOf('var MutableSessionEventSource=class'));
  assert(start>0);
  const Feed=vm.runInNewContext(src.slice(start,src.indexOf('function resolvedClientTimeZone',start))+';MutableSessionEventSource',
    {_deepseek_ai_dsh_client_store:{notifySubscribers:set=>{for(const f of set)f()}}});
  const f=fixture(), env=load(), source=new Feed();
  f.ctx.sessions.binding=()=>({eventSource:source});
  env.client.apply(f.ctx);
  const state=()=>f.model().read().state;
  const entry=(type,data={})=>({type:'durable',event:{type,data:{turn:1,...data}}});
  source.append(entry('turn/start'));
  source.append(entry('assistant/live-chunk',{chunk:{type:'reasoning-delta'}}));
  assert.equal(state(),'thinking');
  source.prepend([entry('turn/end',{reason:{kind:'completed'}})],true);
  assert.equal(state(),'thinking');
  source.settleAssistant(1);
  assert.equal(state(),'thinking');
  source.append(entry('turn/end',{reason:{kind:'completed'}}));
  assert.equal(state(),'completed');
  source.replace([],false);
  assert.equal(state(),'idle');
  f.dispose();
  assert.equal(source.listeners.size,0);
});

// Guards against a fixture silently drifting away from the installed desktop.
const uiSource=name=>lib('dsh-client-ui-'+name,'lib/client.js');
test('installed client HMR detects one complete bundle swap and retires the watch on removal',()=>{
  const webManifest=lib('dsh-web-app','cordis.patch.yml');
  assert(webManifest.includes("name: '@deepseek-ai/dsh-client-hmr'"));
  const hmr=lib('dsh-client-hmr');
  const browser=lib('dsh-client-hmr','lib/client.js');
  assert(hmr.includes('pollIntervalMs: z.number().step(1).min(1).default(500)'));
  assert(browser.includes('entries.reload(frame.id,frame.rev)'));
  const start=hmr.indexOf('function bundleStat(path)');
  const end=hmr.indexOf('//#endregion',start);
  assert(start>0&&end>start);
  const baseline={path:'synthetic/client.js',size:10229285,mtimeMs:100,ctimeMs:100};
  const next={...baseline,size:readFileSync(new URL('../dsh-firefly-companion/lib/client.js',import.meta.url)).length,mtimeMs:200};
  let current=baseline,poll,stop,graphChange,removed=false;
  const events=[];
  const apply=vm.runInNewContext(hmr.slice(start,end)+'\n;apply',{
    statSync:path=>{assert.equal(path,baseline.path);return current;},
    setInterval:(fn,ms)=>{assert.equal(ms,500);poll=fn;return {unref(){}};},
    clearInterval:()=>{poll=null;}, PluginEvents:{}
  });
  apply({
    clientModules:{
      graph:()=>({entries:removed?[]:[{id:pkg.name}]}),
      artifactBaseline:()=>baseline,
      onGraphChanged:f=>{graphChange=f;return ()=>{graphChange=null;};},
      rebuilt:id=>events.push(id)
    },
    effect:f=>{stop=f();},plugin(){},logger:{warn(msg){throw msg;}}
  },{pollIntervalMs:500});
  poll();assert.deepEqual(events,[]);
  current=next;poll();poll();assert.deepEqual(events,[pkg.name]);
  removed=true;graphChange();current=baseline;poll();assert.equal(events.length,1);
  stop();assert.equal(poll,null);assert.equal(graphChange,null);
});
function containsAll(source,needles) {
  for(const needle of needles)assert.ok(source.includes(needle),needle);
}
test('plugins and schedules occupy the global main slot, distinct from conversation',()=>{
  containsAll(uiSource('layout'),['"data-global-panel":panelId!==null','entryKey:panelId??`conversation`']);
  containsAll(uiSource('conversation'),['"data-conversation-content"','"data-conversation-variant":props.variant','variant:`main`']);
  for(const [name,id] of [['plugin-manager','plugins'],['schedule','schedules']]){
    containsAll(uiSource(name),['const PANEL_ID=`'+id+'`','name:`main`,key:PANEL_ID']);
  }
  containsAll(uiSource('plugin-manager'),['"data-plugin-panel"','"data-plugin-header-part":`title`','"data-plugin-toolbar"','"data-plugin-bar"','"data-plugin-body"','"data-plugin-scroll-list"','"data-plugin-header-part":`tabs`','_pageBarWorkspace']);
  containsAll(uiSource('schedule'),['"data-testid":`task-manager-page`','_pageHeading','_creationActions']);
});
test('Windows preload mounts Shadow DOM menus and forwards computed caption colors to Electron',()=>{
  containsAll(get('lib/preload-app.cjs'),[
    'host.dataset.windowsMenu','host.attachShadow','root.dataset.windowsTitlebar',
    'background-color:var(--dsw-specific-sidebar-fill);color:var(--dsw-alias-label-primary)',
    'nativeColor(style.backgroundColor)','electron.ipcRenderer.send(DESKTOP_IPC.windowsAppearance',
    'observer.observe(document.head']);
  containsAll(get('lib/main.js'),['titleBarStyle: "hidden"','titleBarOverlay: {',
    'ipcMain.on(DESKTOP_IPC.windowsAppearance','mainWindow.setTitleBarOverlay({']);
  containsAll(uiSource('layout'),['[data-windows-titlebar] .mP3x-q_frame:before',
    'background:var(--dsw-specific-sidebar-fill);-webkit-app-region:drag',
    '.mP3x-q_centerCol{background:var(--dsw-alias-bg-base)','"data-shell-overlay":true']);
});
test('installed sidebar has a fade sibling above account and a separate settings launcher',()=>{
  const sidebar=uiSource('sidebar');
  containsAll(sidebar,['.wtg9ga_root{','"data-sidebar-scrollport":wide?',
    '.wtg9ga_scrollFade{inset-inline:0;background:linear-gradient(to bottom, transparent, var(--dsw-specific-sidebar-fill))',
    'SidebarRoot_module_css_default.footArea','sidebar.footer.action','sidebar.settings']);
  assert.match(sidebar,/\.scrollArea,"data-sidebar-scrollport".{1,5000}\.scrollFade,.{1,600}\.footArea,.{1,600}\.settingsArea,/);
  containsAll(uiSource('settings-general'),['.AnXs9G_triggerRow{','settings.launcher','sidebar.settings']);
  containsAll(uiSource('settings-account'),['._5Qcc8a_trigger[','"data-signed-out":!signedIn','settings.launcher']);
});
test('real session header, active underline and docked glass have matching DSH hooks',()=>{
  containsAll(uiSource('chat'),['"data-chat-group-key":','"data-chat-flow-kind":','data-message-bubble','data-chat-flow']);
  containsAll(uiSource('sidebar'),['[data-windows-titlebar] .wtg9ga_toggle{','position:fixed;left:12px']);
  containsAll(uiSource('conversation'),['.an3WzG_root{background:var(--dsw-alias-bg-base)',
    '.an3WzG_header{box-sizing:border-box;border-bottom:.5px solid var(--dsw-alias-border-l3)',
    'ConversationRoot_module_css_default.headerBlank),"data-window-drag":true',
    '"data-conversation-header-leading"','"data-conversation-header-corner"',
    '.an3WzG_tabs{','.an3WzG_tabActive:after{','"data-conversation-tabs"']);
  containsAll(uiSource('session-panel'),['._2ImnHa_panel{','"data-session-panel":owner.presentation']);
  containsAll(uiSource('dockkit'),['.qBtc6G_tabHost:not(.qBtc6G_float)','"data-dockkit-content":tab.id']);
  containsAll(uiSource('sidebar-right'),['"data-sidebar-right-panel":fullscreen?']);
  containsAll(uiSource('primitives'),['.AhNOcG_bannerWrap{','._4xPJAW_material{','"data-menu-material"']);
});
