const h=React.createElement;
function FireflySettings({model}) {
  const s=React.useSyncExternalStore(model.subscribe,model.read);
  const [notice,setNotice]=React.useState('');
  if(s.disposed)return null;
  const button=(label,onClick,on,name)=>h('button',{type:'button',onClick,'aria-label':name,'aria-pressed':on,
    style:{border:'1px solid var(--dsw-alias-border-l3,currentColor)',borderRadius:9,
      padding:'6px 12px',background:on?'var(--dsw-alias-button-primary-fill,#11766f)':'transparent',
      color:on?'var(--dsw-alias-label-primary-foreground,white)':'inherit',cursor:'pointer'}},label);
  const row=(name,...children)=>h('div',{style:{display:'flex',gap:8,flexWrap:'wrap',alignItems:'center',
    margin:'12px 0'}},h('span',{style:{flex:'1 1 100px'}},name),...children);
  const toggle=(key,name)=>row(name,button(s[key]?'已开启':'已关闭',()=>model.configure({[key]:!s[key]}),s[key],name));
  const range=(name,key,min,max,unit='%')=>row(name,h('input',{type:'range',min,max,value:s[key],
    'aria-label':name,style:{accentColor:'var(--dsw-alias-brand-primary,#249b8e)',width:'42%'},
    onChange:e=>model.configure({[key]:Number(e.target.value)})}),h('output',{style:{minWidth:52}},s[key]+unit));
  const copy=async()=>{
    try{await navigator.clipboard.writeText(JSON.stringify(model.report(),null,2));setNotice('已复制');}
    catch{setNotice('请展开下方 JSON 手动复制');}
  };
  const rows=[
    ['WebGL 2',s.webgl2],['纹理上限',s.maxTextureSize??'—'],['丢失 / 恢复',s.losses+' / '+s.restores],
    ['实测 / 目标 FPS',s.measured+' / '+s.fps],['当前会话',s.link?s.state:'未联动'],
    ['订阅',s.events.join(' · ')||'无'],['宿主 / 星空',(s.dark?'深色':'浅色')+' / '+s.sky],
    ['画布宽度',s.dock==='hidden'?'暂时隐藏，留白充足时自动恢复':s.width+' px · '+(s.dock==='focus'?'专注头像':s.dock==='compact'?'窄屏退让':'正常')]
  ];
  return h('section',{style:{margin:'0 auto',padding:'14px 20px',maxWidth:660,lineHeight:1.6,overflowWrap:'anywhere'}},
    h('h2',{style:{fontSize:18,display:'flex',gap:10,alignItems:'center'}},
      h('img',{src:FireflyMark,width:34,height:34,alt:''}),'星轨伴行 · 流萤'),
    toggle('visible','显示流萤'),
    row('主题',...['night','dawn','native'].map((mode,i)=>button(['流萤·星夜（推荐）','流萤·黎明','仅立绘（原生主题）'][i],()=>model.configure({mode}),s.mode===mode))),
    s.mode==='native'?h('p',null,'跟随 DSH 原生主题，保留人物与动画。'):h(React.Fragment,null,
      toggle('scene','星空背景'),range('背景沉浸度','immersion',0,100),
      toggle('glass','毛玻璃'),range('毛玻璃强度','blur',0,32,' px')),
    range('人物缩放','scale',45,150),range('边距','margin',0,64,' px'),range('动画幅度','amount',0,130),
    toggle('link','AI 状态联动'),row('帧率',...[30,60].map(fps=>button(fps+' FPS',()=>model.configure({fps}),s.fps===fps))),
    button('恢复默认',()=>model.configure(defaults)),
    h('p',{style:{fontSize:12,opacity:.82}},s.storageError?'本地存储不可用，设置暂时仅本次有效。':'仅在本机保存皮肤偏好。失焦降至 12 FPS，隐藏时暂停。'),
    h('details',{open:true},h('summary',{style:{cursor:'pointer'}},'诊断自检 · '+VERSION),
      h('dl',{style:{display:'grid',gridTemplateColumns:'minmax(110px,38%) 1fr',gap:6}},
        ...rows.flatMap(([name,value])=>[h('dt',{key:name},name),h('dd',{key:name+'Value',style:{margin:0}},value)])),
      button('复制诊断 JSON',copy),h('span',{role:'status'},' '+notice),
      h('details',null,h('summary',null,'查看诊断 JSON'),
        h('pre',{style:{whiteSpace:'pre-wrap',userSelect:'text'}},JSON.stringify(model.report(),null,2)))));
}
function FireflyOverlay({model}) {
  const s=React.useSyncExternalStore(model.subscribe,model.read);
  const ref=React.useRef(null);
  const shown=s.visible&&!s.disposed;
  React.useLayoutEffect(()=>{if(shown&&ref.current)return model.mount(ref.current);},[shown,model]);
  return shown?h('div',{ref,'aria-hidden':true,inert:'',
    style:{position:'fixed',inset:0,pointerEvents:'none',userSelect:'none',zIndex:1,overflow:'hidden'}}):null;
}
