const h=React.createElement;
function RobinSettings({model}) {
  const s=React.useSyncExternalStore(model.subscribe,model.read);
  const [notice,setNotice]=React.useState('');
  if(s.disposed)return null;
  const button=(label,onClick,on,name)=>h('button',{type:'button',onClick,'aria-label':name,'aria-pressed':on,
    style:{border:'1px solid var(--dsw-alias-border-l3,currentColor)',borderRadius:9,
      padding:'6px 12px',background:on?'var(--dsw-alias-button-primary-fill,#135cb2)':'transparent',
      color:on?'var(--dsw-alias-label-primary-foreground,white)':'inherit',cursor:'pointer'}},label);
  const row=(name,...children)=>h('div',{style:{display:'flex',gap:8,flexWrap:'wrap',alignItems:'center',
    margin:'12px 0'}},h('span',{style:{flex:'1 1 120px'}},name),...children);
  const toggle=(key,name)=>row(name,button(s[key]?'已开启':'已关闭',()=>model.configure({[key]:!s[key]}),s[key],name));
  const range=(name,key,min,max,unit='%')=>row(name,h('input',{type:'range',min,max,value:s[key],
    'aria-label':name,style:{accentColor:'var(--dsw-alias-brand-primary,#095db8)',width:'42%'},
    onChange:e=>model.configure({[key]:Number(e.target.value)})}),h('output',{style:{minWidth:52}},s[key]+unit));
  const copy=async()=>{
    try{await navigator.clipboard.writeText(JSON.stringify(model.report(),null,2));setNotice('已复制');}
    catch{setNotice('请展开诊断信息手动复制');}
  };
  const rows=[
    ['角色',s.ready?(s.gpu?'GPU 就绪':'已就绪'):(s.error?'启动失败':s.visible?'等待就绪':'已关闭')],
    ['当前会话',s.link?s.state:'未联动'],['订阅',s.events.join(' · ')||'无'],
    ['宿主 / 背景',(s.dark?'深色':'浅色')+' / '+s.sky],
    ['画幅',s.width+' px · '+({hidden:'避让中',normal:'全身',focus:'专注头像'}[s.dock]||'准备中')]
  ];
  return h('section',{style:{margin:'0 auto',padding:'14px 20px',maxWidth:660,lineHeight:1.6,overflowWrap:'anywhere'}},
    h('h2',{style:{fontSize:18,marginBottom:14}},'星轨伴行 · 知更鸟·晴歌'),
    toggle('visible','显示晴歌'),
    row('主题',button('晴日',()=>model.configure({mode:'sunny'}),s.mode==='sunny'),
      button('仅立绘（原生主题）',()=>model.configure({mode:'native'}),s.mode==='native')),
    s.mode==='native'?null:h(React.Fragment,null,
      toggle('scene','海滩舞台'),range('背景浓度','immersion',0,100),
      toggle('glass','毛玻璃'),range('毛玻璃强度','blur',0,32,' px')),
    row('常驻动作',...Object.entries(poses).map(([pose,name])=>button(name,()=>model.configure({pose}),s.pose===pose))),
    range('人物缩放','scale',45,150),range('边距','margin',0,64,' px'),range('动画幅度','amount',0,100),
    row('帧率',...[30,60].map(fps=>button(fps+' FPS',()=>model.configure({fps}),s.fps===fps))),
    toggle('link','AI 状态联动'),toggle('launch','启动时播放开屏'),
    row('预览',button('重播签名',()=>setNotice(model.request('sign'))),
      button('重播开屏',()=>setNotice(model.request('play')))),
    h('p',{role:'status',style:{minHeight:22}},notice),
    h('p',{style:{fontSize:13}},'晴歌会避开正文和弹窗。回到对话页，点一下人物即可签名。'),
    button('恢复默认',()=>{model.configure(defaults);setNotice('已恢复默认');}),
    h('p',{style:{fontSize:12,opacity:.82}},s.storageError?'本地存储不可用，设置暂时仅本次有效。':'仅在本机保存皮肤偏好。'),
    h('details',null,h('summary',{style:{cursor:'pointer'}},'诊断自检 · '+VERSION),
      h('dl',{style:{display:'grid',gridTemplateColumns:'minmax(110px,38%) 1fr',gap:6}},
        ...rows.flatMap(([name,value])=>[h('dt',{key:name},name),h('dd',{key:name+'Value',style:{margin:0}},value)])),
      button('复制诊断 JSON',copy),h('details',null,h('summary',null,'查看诊断 JSON'),
        h('pre',{style:{whiteSpace:'pre-wrap',userSelect:'text'}},JSON.stringify(model.report(),null,2)))));
}
function RobinOverlay({model}) {
  const s=React.useSyncExternalStore(model.subscribe,model.read);
  const ref=React.useRef(null);
  const shown=s.visible&&!s.disposed;
  React.useLayoutEffect(()=>{if(shown&&ref.current)return model.mount(ref.current);},[shown,model]);
  return shown?h('div',{ref,'data-robin':'overlay',
    style:{position:'fixed',inset:0,pointerEvents:'none',userSelect:'none',zIndex:1,overflow:'hidden'}}):null;
}
