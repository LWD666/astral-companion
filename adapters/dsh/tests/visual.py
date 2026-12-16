"""Offline Chromium render check on synthetic markup. Run from the plugin directory."""
import os, tempfile, json, struct, re
from io import BytesIO
from PIL import Image
from contextlib import chdir
from pathlib import Path
from playwright.sync_api import sync_playwright
from fusion import fusion_check, shell_check
root=Path(__file__).resolve().parents[1]
proof=root/'proof'
proof.mkdir(exist_ok=True)
def runtime():
    # Read program modules in memory. No extraction or profile access.
    with open(os.environ['DSH_ASAR'],'rb') as fd:
        _,size,_,length=struct.unpack('<IIII',fd.read(16))
        node=json.loads(fd.read(length))
        preload=node['files']['lib']['files']['preload-app.cjs']
        fd.seek(8+size+int(preload['offset']))
        src=fd.read(preload['size']).decode('utf8')
        # Execute the installed Shadow DOM and caption probe, with an inert IPC sink.
        yield """(()=>{
          const process={platform:'win32'}, DESKTOP_IPC={windowsAppearance:'caption'};
          const resolveDesktopLocale=()=>({messages:{menuBar:'菜单',application:'应用',edit:'编辑'}});
          const electron={ipcRenderer:{send:(key,...args)=>{window.captionIPC=args},invoke:async()=>{}}};
        """+src[src.index('function installWindowsMenu()'):src.index('//#endregion',src.index('function syncWindowsAppearance()'))]+"""
          syncWindowsAppearance();
        })()"""
        for name in 'dsh/node_modules/@deepseek-ai/'.strip('/').split('/'):
            node=node['files'][name]
        for module in ('theme','layout','sidebar','conversation','chat','primitives','session-panel','settings-general','settings-account','workspace','sidebar-right','dockkit','tool'):
            item=node['files']['dsh-client-ui-'+module]['files']['lib']['files']['client.js']
            fd.seek(8+size+int(item['offset']))
            yield fd.read(item['size']).decode('utf8')
        node=node['files']['dsh-client-ui-react']['files']['lib']
        for chunk in ('rolldown-runtime','react','react-dom','react-dom-client'):
            item=node['files']['client.'+chunk+'.js']
            fd.seek(8+size+int(item['offset']))
            yield fd.read(item['size']).decode('utf8')

setup=r"""()=>{
 const selected=/\/(AppFrame|ConversationRoot|SidebarRoot|ChatView|InputBar|UserMessageBubble|SessionPanel|SettingsRoot|AccountMenu|Rows|SidebarRight|dockkit|ToolRow|CodeBlock|MenuSurface)\.module\.css$/;
 // Count actual wing draw calls in the test page only.
 window.planes=new Set();
 const api=WebGL2RenderingContext.prototype;
 const plane=new WeakSet();
 const lookup=api.getUniformLocation,assign=api.uniform1f,draw=api.drawElements;
 api.getUniformLocation=function(program,name){
   const loc=lookup.call(this,program,name);
   if(loc&&name==='plane')plane.add(loc);
   return loc;
 };
 let index=null;
 api.uniform1f=function(loc,v){if(plane.has(loc))index=v;return assign.call(this,loc,v)};
 api.drawElements=function(...args){
   if(index!==null){planes.add(index);index=null}
   return draw.apply(this,args);
 };
 const wired=new Set();
 function present(_,snapshot){
   for(const key of wired)document.body.style.removeProperty(key);
   wired.clear();
   for(const [key,v] of Object.entries(snapshot.active.tokens)){
     document.body.style.setProperty(key,v);wired.add(key);
   }
 }
 const slots={},stops=[];
 const makeStore=value=>{
   const listeners=new Set();
   return {getSnapshot:()=>value,subscribe:f=>{listeners.add(f);return ()=>listeners.delete(f)},
      set:v=>{value=v;for(const fn of listeners)fn()}};
 };
 const source=makeStore({revision:0}), pending=makeStore(new Map());
 window.emit=(type,kind)=>source.set({revision:source.getSnapshot().revision+1,
   change:{kind:'append',entries:[{event:{type,data:{turn:1,reason:{kind},chunk:{type:kind}}}}]}});
 window.waiting=flag=>pending.set(flag?new Map([['test',{}]]):new Map());
 const ctx={uiSession:{adapter:{current:makeStore({key:'test'})},pendingInteractions:pending},
   sessions:{list:makeStore({byId:{test:{running:false}}}),binding:()=>({eventSource:source})},slots:{inject:(k,f)=>f(),register:(opt,fn)=>{slots[opt.name]=fn;return ()=>delete slots[opt.name]}},
   effect:f=>stops.push(...f())};
 const modules={};
 window.__ModuleLoader__={load(m){

  if(m.meta&&m.id!=='dsh-firefly-companion'){
    for(const [name,s] of Object.entries(m.meta().stylesheets)){
      if(!selected.test(name)&&!name.startsWith('src/styles/'))continue;
      const el=document.createElement('style');el.append(s.text({asset:()=> 'data:,'}));document.head.append(el);
    }
    if(m.id.endsWith('-theme')){
      const {ThemeRuntime}=m.factory(k=>k.endsWith('slots/client')?{standardHookPropName:key=>'use'+key}: {});
      ctx.theme=window.nativeTheme=new ThemeRuntime({emit:present,inject(){},effect:f=>f()},makeStore({}));
    }
    return;
  }
  if(m.chunk){modules['./'+m.chunk]=m.factory(k=>modules[k]);return}
  const React=modules['./client.react.js'], {createRoot}=modules['./client.react-dom-client.js'];
  window.reactVersion=React.version;
  m.factory(k=>{if(k!=='react')throw Error();return React}).apply(ctx);
  const screen=createRoot(root), settings=createRoot(panel);
  window.show=()=>{
    const overlay=slots['shell.overlay']();
    window.model=overlay.props.model;
    screen.render(overlay);settings.render(slots['settings.section']());
  };
  window.stopPlugin=()=>{for(const f of stops.reverse())f()};
  window.clean=()=>{screen.unmount();settings.unmount()};
 }};
}"""
with tempfile.TemporaryDirectory(dir=root,prefix='.fixture-browser-') as tmp:
    for k in ('TMP','TEMP','TMPDIR'): os.environ[k]=tmp
    with chdir(tmp), sync_playwright() as p:
        browser=p.chromium.launch(headless=True,args=['--use-angle=swiftshader','--enable-unsafe-swiftshader',
            '--disable-logging','--disable-background-networking','--disable-component-update','--disable-breakpad','--disable-crash-reporter'])
        print('Chromium',browser.version,flush=True)
        page=browser.new_page(viewport={'width':1600,'height':960},offline=True)
        requests=[]; errors=[]
        page.on('request',lambda r:None if r.url.startswith('file:') else requests.append(r.resource_type))
        page.on('pageerror',lambda e:(errors.append(e.name),print(e.message[:220],flush=True)))
        chunks=list(runtime())
        def boot():
            page.goto((root/'tests/shell.html').as_uri())
            page.evaluate(setup)
            for chunk in chunks: page.add_script_tag(content=chunk)
            # Positive control: the installed styles must actually paint these surfaces.
            assert page.evaluate("""()=>{
              const css=(s,p)=>getComputedStyle(document.querySelector(s),p);
              return css('.wtg9ga_scrollFade').backgroundImage.startsWith('linear-gradient') &&
                css('.an3WzG_header').borderBottomStyle==='solid' &&
                css('.mP3x-q_frame','::before').backgroundColor!=='rgba(0, 0, 0, 0)' &&
                captionIPC[1]!=='rgba(0, 0, 0, 0)';
            }""")
            page.add_script_tag(path=root/'lib/client.js')
            page.evaluate("show()")
            page.wait_for_function("model.read().webgl2==='ready'",timeout=25000)
        boot()
        print("DSH React",page.evaluate("reactVersion"),flush=True)
        report=lambda:page.evaluate("model.report()")
        def luminance(rgb):
            channels=[v/255 for v in rgb[:3]]
            return sum(w*(v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4)
                       for w,v in zip((.2126,.7152,.0722),channels))
        def audit_pixels(name,rect):
            im=Image.open(proof/(name+'.png'))
            assert im.size==(1600,960)
            assert page.evaluate('[0,1,2,3,4].every(i=>planes.has(i))')
            # Sample away from glyphs, shadows and rounded corners in this fixed fixture.
            checks=[('.wtg9ga_panelList',185,172),('.current',190,286),('.an3WzG_header',460,56),
                    ('[data-signed-out]',190,906),('.an3WzG_tab',305,96),('.dim',485,65)]
            if name=='empty-session':
                checks.extend([('h1',780,433),('[data-composer-input]',930,520)])
            else:
                checks.extend([('[data-chat-flow]',910,330),('[data-message-bubble]',1250,165),
                    ('[data-tool]',845,266),('[data-composer-input]',945,830),
                    ('[data-composer-input]::placeholder',945,830)])
                checks.extend((f'[data-code-block-content] pre span:nth-child({i})',910,493) for i in range(1,5))
            ratios=[]
            for sel,x,y in checks:
                color=page.evaluate("""s=>{const [key,pseudo]=s.split('::');
                  return getComputedStyle(document.querySelector(key),pseudo?'::'+pseudo:null).color}""",sel)
                fg=tuple(map(int,re.findall(r'[0-9]+',color)))
                a,b=sorted([luminance(im.getpixel((x,y))),luminance(fg)])
                ratios.append((round((b+.05)/(a+.05),2),sel))
            button=page.evaluate("""()=>{const c=getComputedStyle(document.querySelector('.send'));
              return [c.color,c.backgroundColor]}""")
            a,b=sorted(luminance(tuple(map(int,re.findall(r'[0-9]+',c)))) for c in button)
            ratios.append((round((b+.05)/(a+.05),2),'send'))
            print(name,'minimum contrast',min(ratios),flush=True)
            assert min(ratios)[0]>=4.5,ratios
            if name!='empty-session':
                page.evaluate('model.configure({immersion:0})')
                page.wait_for_timeout(200)
                flat=Image.open(BytesIO(page.screenshot()))
                page.evaluate('model.configure({immersion:78})')
                changes=[]
                for x,y in [(150,781),(1430,25),(344,500),(382,899),(1380,299),(1140,855)]:
                    changes.append(sum(abs(i-j) for i,j in zip(im.getpixel((x,y)),flat.getpixel((x,y)))))
                print(name,'sky RGB deltas',changes,flush=True)
                assert min(changes)>0,changes
            else:
                # Compare the actor and its open left wing area against the same sky.
                page.evaluate("root.style.visibility='hidden';root.style.opacity='0'")
                bare=Image.open(BytesIO(page.screenshot()))
                page.evaluate("root.style.cssText=''")
                def diff(x,y):
                    return max(abs(i-j) for i,j in zip(im.getpixel((x,y)),bare.getpixel((x,y))))
                x,y,w,h=(int(rect[k]) for k in ('x','y','width','height'))
                left=sum(diff(i,j)>18 for i in range(x,x+int(w*.46),2) for j in range(y,y+h,2))
                print('wing area changed pixels (2px grid)',left,flush=True)
                assert left>300
                assert max(diff(i,j) for i in range(x,1332,2) for j in range(y,600,2))<5
        def shot(name):
            page.evaluate('planes.clear()')
            page.wait_for_timeout(550)
            rect=page.locator('#root canvas').last.bounding_box()
            assert rect and rect['width']>32
            assert page.evaluate("""()=>{
              const a=root.querySelector('canvas').getBoundingClientRect();
              const clipped=root.querySelector('canvas').style.clipPath.startsWith('polygon');
              for(const item of document.querySelectorAll('[data-shell-bottom],[data-composer-card],[data-composer-input]')){
                const b=item.getBoundingClientRect();
                if(a.left>=b.right||a.top>=b.bottom||a.bottom<=b.top||a.right<=b.left)continue;
                if(!clipped||b.bottom>a.top+a.height*.22||b.right>a.left+a.width*.46)return false;
              }
              return true;
            }"""
            ),rect
            page.screenshot(path=proof/(name+'.png'))
            print(name,rect,flush=True)
            if name in ('night','dawn','empty-session'):audit_pixels(name,rect)
            return rect
        def click(label):page.get_by_role('button',name=label,exact=True).click(timeout=4000)
        def panel_click(label):
            page.evaluate("panel.className='show'")
            click(label)
            page.evaluate("panel.className=''")
        def inspect(mode):
            page.wait_for_function("model.read().sky==='"+mode+"'")
            rect=shot(mode)
            fusion_check(page,mode)
            shell_check(page,mode)
            surfaces=page.evaluate("""()=>{
              const box=document.createElement('div');
              box.style.cssText='position:fixed;left:0;top:0;width:320px';
              box.innerHTML=`<aside class="_2ImnHa_panel" data-session-panel="overlay"></aside>
                <div class="_4xPJAW_surface" role="menu" data-menu-material="translucent"><div class="_4xPJAW_material"></div></div>
                <div role="listbox"></div><div data-global-panel></div><div data-dockkit-float></div>
                <div role="dialog" data-shortcut-modal="sidebar" class="wtg9ga_root"></div>`;
              document.body.append(box);
              const result=[...box.children,panel,document.querySelector('[data-dockkit-content]')].map(el=>{
                const c=getComputedStyle(el);
                return {color:c.color, bg:c.backgroundColor, blur:c.backdropFilter, glow:c.boxShadow};
              });
              box.remove();
              return result;
            }""")
            ratios=[]
            for surface in surfaces:
                rgb,alpha=surface['bg'].rsplit(', ',1)
                alpha=float(alpha[:-1])
                assert .9<=alpha<1 and 'blur(' in surface['blur'] and surface['glow']!='none',surface
                # Bound contrast even against a white (night) or black (dawn) underlay.
                base=255 if mode=='night' else 0
                vals=lambda s:list(map(int,re.findall(r'[0-9]+',s)))
                bg=[v*alpha+base*(1-alpha) for v in vals(rgb)]
                a,b=sorted([luminance(bg),luminance(vals(surface['color']))])
                ratios.append(round((b+.05)/(a+.05),2))
            print(mode,len(surfaces),'overlay surfaces',alpha,'min contrast bound',min(ratios),flush=True)
            assert min(ratios)>=4.5
            assert page.evaluate("""()=>{
                const css=(s,p)=>getComputedStyle(document.querySelector(s))[p];
                const alpha=s=>css(s,'backgroundColor').split(',')[3]?.replace(')','')||1;
                const sky=document.querySelector('[data-firefly=sky]').getBoundingClientRect();
                return sky.width===innerWidth&&sky.height===innerHeight&&
                  ['.mP3x-q_centerCol','.an3WzG_root','.mP3x-q_frame'].every(s=>+alpha(s)===0)&&
                  ['[data-composer-card]','[data-tool]','[data-message-bubble]','.sample']
                    .every(s=>alpha(s)>0&&alpha(s)<1&&css(s,'backdropFilter').includes('blur'))&&
                  alpha('#panel')>=.9&&nativeTheme.getTheme().themes.length===4;
            }""")
            return rect
        first=inspect('night')
        assert first['width']>300
        # DSH's shell overlay persists while the main slot is replaced.
        # Exercise both mutation orders, including a stale chat in the panel.
        page.evaluate("""()=>{
          window.host=document.querySelector('.mP3x-q_mainPanel');
          window.chat=host.querySelector('[data-conversation-content]');
          window.actor=root.querySelector('canvas');
          window.original=Array.from(host.childNodes);
          host.setAttribute('data-global-panel','true');
        }""")
        paused="""model.read().dock==='hidden' && model.read().width===0 &&
          model.read().webgl2==='paused' && getComputedStyle(actor).visibility==='hidden'"""
        resumed="""actor===root.querySelector('canvas') && model.read().width>100 &&
          model.read().webgl2==='ready' && getComputedStyle(actor).visibility==='visible'"""
        page.wait_for_function(paused,timeout=3000)
        for name,w,h in [('plugins',1500,1224),('schedules',1492,1232)]:
            page.set_viewport_size({'width':w,'height':h})
            page.evaluate("""name=>{
              const control=document.createElement('button');
              control.id='panel-control';
              control.textContent=name==='plugins'?'语音输入':'每周回顾';
              control.style.cssText='position:absolute;right:9%;bottom:19%;padding:18px';
              control.onclick=()=>control.setAttribute('aria-pressed','true');
              host.replaceChildren(control);
              if(name==='schedules')host.removeAttribute('data-global-panel');
            }""",name)
            page.locator('#panel-control').click(timeout=3000)
            assert page.locator('#panel-control').get_attribute('aria-pressed')=='true'
            page.evaluate("planes.clear()")
            page.wait_for_timeout(150)
            assert page.evaluate(paused) and page.evaluate("!planes.size && model.read().sky==='night'")
        page.set_viewport_size({'width':1600,'height':960})
        # Simulate the two real header shapes. The list starts directly below
        # the action row; moving any part of the canvas down would cover it.
        for name in ['plugins','schedules']:
            page.evaluate("""name=>{
              const plugin=name==='plugins';
              host.setAttribute('data-global-panel','true');
              const title=plugin?'data-plugin-header-part="title"':'';
              const area=plugin?'data-plugin-panel':'data-testid="task-manager-page"';
              const tools=plugin?'data-plugin-toolbar':'class="stub_creationActions"';
              host.innerHTML=`<section ${area} style="height:100%">
                <div data-plugin-bar data-natural>
                  <header class="stub_pageHeading" style="display:flex;align-items:center;justify-content:space-between;height:92px;padding:0 32px">
                    <h1 ${title} style="display:block;margin:0">Task page</h1>
                    <div ${tools}><button id="tools">Options</button></div>
                  </header>
                </div><button id="list-row">Task row</button></section>`;
            }""",name)
            focus="""model.read().dock==='focus' && actor.style.borderRadius==='50%' &&
              model.read().width>=36 && model.read().width<=72 && model.read().webgl2==='ready'"""
            page.wait_for_function(focus,timeout=4000)
            assert page.evaluate("""()=>{
              const a=actor.getBoundingClientRect();
              return a.width===a.height && a.right<document.querySelector('#tools').getBoundingClientRect().left &&
                a.bottom<document.querySelector('#list-row').getBoundingClientRect().top &&
                getComputedStyle(host).backgroundImage.includes('linear-gradient') &&
                getComputedStyle(host.firstElementChild).backgroundColor==='rgba(0, 0, 0, 0)';
            }""")
            page.evaluate("""()=>{
              const r=actor.getBoundingClientRect(), d=document.createElement('div');
              d.id='interruption';d.setAttribute('role','menu');
              d.style.cssText='position:fixed;inset:0';document.body.append(d);
            }""")
            page.wait_for_function(paused,timeout=3000)
            page.evaluate("document.querySelector('#interruption').remove()")
            page.wait_for_function(focus,timeout=3000)
        page.evaluate("host.removeAttribute('data-global-panel');chat.dataset.conversationVariant='embedded';host.replaceChildren(...original)")
        page.wait_for_timeout(100)
        assert page.evaluate(paused)
        page.evaluate("chat.dataset.conversationVariant='main'")
        page.wait_for_function(resumed,timeout=3000)
        for attr in ['inert','aria-hidden','hidden','data-global-panel']:
            page.evaluate("key=>host.setAttribute(key,'true')",attr)
            page.wait_for_function(paused,timeout=3000)
            page.evaluate("key=>host.removeAttribute(key)",attr)
            page.wait_for_function(resumed,timeout=3000)
        print('PASS global panels, missing or embedded chat, controls and restored animation',flush=True)
        page.evaluate("""() => {
          document.querySelector('[data-phase]').dataset.phase='hero';
          document.querySelector('[data-conversation-content]').dataset.contentPhase='hero';
          caption.innerText='新会话';
        }""")
        empty=shot('empty-session')
        assert empty['width']>=first['width']*.95
        page.evaluate("""() => {
          document.querySelector('[data-phase]').dataset.phase='active';
          document.querySelector('[data-conversation-content]').dataset.contentPhase='active';
          caption.innerText='星河观测计划';
        }""")
        panel_click('流萤·黎明')
        inspect('dawn')
        page.evaluate("emit('turn/start');emit('assistant/live-chunk','reasoning-delta')")
        assert report()['state']=='thinking'
        page.wait_for_timeout(520)
        page.evaluate("emit('assistant/live-chunk','text-delta')")
        assert report()['state']=='responding'
        page.wait_for_timeout(520)
        page.evaluate("emit('tool/call')")
        assert report()['state']=='tool'
        page.evaluate("waiting(true)")
        assert report()['state']=='waiting'
        page.evaluate("""()=>{
          const card=document.createElement('aside');
          card.className='_2ImnHa_panel';card.dataset.sessionPanel='overlay';
          card.innerHTML='<b>环境</b><div data-session-panel-row data-session-panel-exec-host>本地工作区　·　Windows</div>';
          document.querySelector('[data-conversation-content]').append(card);
        }""")
        shot('waiting')
        page.evaluate("document.querySelector('[data-session-panel]').remove()")
        page.evaluate("waiting(false);emit('turn/end','completed')")
        assert report()['state']=='completed'
        page.wait_for_function("model.read().state==='idle'")
        assert page.evaluate("root.querySelector('canvas:last-child').getContext('webgl2').getError()")==0
        assert first['width']>250
        page.evaluate("document.querySelector('[data-chat-flow]').style.cssText='height:420px;overflow:auto;flex:none'")
        page.mouse.move(950,280)
        page.mouse.wheel(0,150)
        page.wait_for_function("document.querySelector('[data-chat-flow]').scrollTop>0",timeout=5000)
        page.evaluate("document.querySelector('[data-chat-flow]').style.cssText=''")
        line=page.locator('[data-code-block-content] pre').bounding_box()
        page.mouse.move(line['x']+5,line['y']+10)
        page.mouse.down()
        page.mouse.move(line['x']+120,line['y']+10,steps=8)
        page.mouse.up()
        assert page.evaluate("!getSelection().isCollapsed")
        page.evaluate("getSelection().removeAllRanges();document.body.setAttribute('data-ds-dark-theme','')")
        panel_click('流萤·星夜（推荐）')
        page.wait_for_function("model.read().sky==='night'")
        page.evaluate("""()=>{const b=document.createElement('button');b.onclick=()=>b.remove();document.body.append(b);
         b.style.width='52px';b.style.height='50px'}""")
        page.locator('body > button').click(timeout=3000)
        assert page.locator('body > button').count()==0
        page.locator('[data-composer-input]').fill('TEST')
        assert page.locator('[data-composer-input]').input_value()=='TEST'
        page.evaluate("document.body.style.setProperty('--right','360px');document.querySelector('[data-sidebar-right-panel]').setAttribute('data-sidebar-right-open','')")
        r=shot('rightbar')
        assert r['x']+r['width']<=1240
        page.evaluate("""()=>{let a=document.createElement('article');a.style.right='360px';a.setAttribute('role','dialog');document.body.append(a)}""")
        pop=shot('popup')
        assert page.evaluate("""()=>['article','[role=menu]','[data-approval-key]'].every(s=>{
          const e=document.querySelector('article');
          if(s==='[role=menu]')e.setAttribute('role','menu');
          if(s==='[data-approval-key]'){e.removeAttribute('role');e.setAttribute('data-approval-key','test')}
          return parseFloat(getComputedStyle(e).backgroundColor.split(',')[3])>=.90;
        })""")
        assert pop['x']+pop['width']<=935 or pop['y']+pop['height']<=450
        page.evaluate("""()=>{document.querySelector('article').remove();document.querySelector('[data-sidebar-right-panel]').removeAttribute('data-sidebar-right-open');document.body.style.setProperty('--right','0px');
            document.body.style.setProperty('--left','0px');model.configure({scene:false})}""")
        page.set_viewport_size({'width':430,'height':900})
        shot('narrow')
        assert report()['sky']=='off'
        page.evaluate("window.ext=root.querySelector('canvas:last-child').getContext('webgl2').getExtension('WEBGL_lose_context');ext.loseContext()")
        page.wait_for_function("model.read().webgl2==='lost'")
        page.wait_for_timeout(350)
        page.evaluate("ext.restoreContext()")
        page.wait_for_function("model.read().restores===1")
        assert report()['webgl2']=='ready'
        page.set_viewport_size({'width':1600,'height':960})
        page.evaluate("document.body.style.removeProperty('--left');panel.className='show'")
        click('恢复默认')
        page.screenshot(path=proof/'settings.png')
        click('60 FPS')
        click('流萤·黎明')
        assert report()['fps']==60 and report()['mode']=='dawn'
        page.get_by_role('button',name='毛玻璃',exact=True).click()
        page.evaluate("model.configure({blur:9,immersion:61,margin:22,scale:103,amount:90,link:false})")
        assert page.evaluate("getComputedStyle(document.querySelector('[data-composer-card]')).backdropFilter")== "none"
        page.evaluate("stopPlugin();clean()")
        assert page.locator('[data-firefly]').count()==0
        assert page.evaluate("nativeTheme.getTheme().themes.length===2&&Object.keys(nativeTheme.getTheme().active.tokens).length===0")
        boot()
        page.wait_for_function("model.read().sky==='dawn'")
        for k,v in dict(fps=60,mode='dawn',glass=False,blur=9,immersion=61,margin=22,scale=103,amount=90,link=False).items():
            assert report()[k]==v,k
        assert page.evaluate("localStorage.length===1")
        panel_click('仅立绘（原生主题）')
        assert page.locator('[data-firefly]').count()==0 and report()['sky']=='off'
        assert page.evaluate("getComputedStyle(document.querySelector('#app')).backgroundColor==='rgb(255, 255, 255)'")
        page.evaluate("panel.className='show'")
        click('恢复默认')
        assert report()['mode']=='night' and report()['fps']==30
        page.locator('#panel button').first.click()
        page.wait_for_function("!root.querySelector('canvas')")
        assert report()['webgl2']=='off' and page.locator('[data-firefly]').count()==0
        page.locator('#panel button').first.click()
        page.wait_for_function("model.read().webgl2==='ready'")
        assert page.locator('canvas').count()==2
        page.evaluate("stopPlugin();clean()")
        assert page.locator('canvas,[data-firefly]').count()==0
        assert page.evaluate("captionIPC[1]!=='rgba(0, 0, 0, 0)'")
        assert not errors and not requests,(errors,requests)
        print('PASS theme, persistence, layout, input, context restore, cleanup, 0 external requests')
        browser.close()
