/* Settings are stored only by the controlling surface. No page data. */
(()=> {
  'use strict';
  const defaults=Object.freeze({visible:true,figure:true,scene:true,depth:88,mode:'companion',size:100,opacity:100,amount:100,
    anchor:'bottom',offset:0,lights:true,particles:true,fps:60,theme:'auto',hourglass:true});
  const choices={mode:['companion','focus','gallery'],anchor:['top','center','bottom'],
    fps:[30,60],theme:['auto','light','dark']};
  const ranges={depth:[10,100],size:[45,150],opacity:[20,100],amount:[0,130],offset:[0,110]};
  function normalize(input) {
    const out={...defaults};
    for (let [key,value] of Object.entries(input||{})) {
      if(!Object.hasOwn(defaults,key))continue;
      if(choices[key]) {if(choices[key].includes(value)) out[key]=value}
      else if(ranges[key] && Number.isFinite(value)) out[key]=Math.round(Math.min(ranges[key][1],Math.max(ranges[key][0],value)));
      else if(typeof value==='boolean' && typeof defaults[key]==='boolean')out[key]=value;
    }
    return out;
  }
  const themes={auto:'跟随页面',light:'浅色',dark:'深色'};
  function panel(el,data,onChange,{gallery=true,desktop=false}={}) {
    const $=id=>el.querySelector('[data-key="'+id+'"]');
    const btn=(s,t)=>'<button type="button" data-act="'+s+'">'+t+'</button>';
    const row=(id,t)=>'<label class="flip"><span>'+t+'</span><input role="switch" type="checkbox" data-key="'+id+'"></label>';
    const range=(id,t,unit='%')=>'<label class="scale"><span>'+t+'</span><input type="range" min="'+ranges[id][0]+'" max="'+ranges[id][1]+'" data-key="'+id+'"><output data-val="'+id+'" data-unit="'+unit+'"></output></label>';
    const drop=(id,t,map)=>'<label class="flip"><span>'+t+'</span><select data-key="'+id+'">'+Object.entries(map).map(([k,v])=>'<option value="'+k+'">'+v+'</option>').join('')+'</select></label>';
    el.innerHTML='<header><img width="36" height="36" src="mark.png" alt=""><div><b>星轨伴行</b><small>ASTRAL COMPANION</small></div>'+row('visible',desktop?'显示':'启用')+'</header>'+
      '<nav>'+btn('companion','陪伴')+btn('focus','专注')+(gallery?btn('gallery','欣赏'):'')+'</nav>'+
      (desktop?'':'<section class="mix"><div class="switchPair">'+row('figure','角色')+row('scene','背景')+'</div>'+range('depth','背景浓度')+'</section>')+
      '<section>'+(globalThis.AstralGlass?row('hourglass','沙漏与星砂'):'')+range('size','角色大小')+range('opacity','不透明度')+range('amount','动作幅度')+'</section>'+
      '<section>'+drop('anchor','停靠位置',{top:'右上',center:'右侧居中',bottom:'右下'})+range('offset','距右侧',' px')+drop('theme','主题',themes)+'</section>'+
      '<section class="split">'+row('lights','微光')+row('particles','星尘')+drop('fps','帧率',{30:'30',60:'60'})+'</section>'+
      '<footer>'+btn('reset','默认设置')+btn('off',desktop?'隐藏角色':'恢复原界面')+'</footer><div class="hint" aria-live="polite"></div>';
    let state;
    function update(s) {
      state=normalize(s);
      for (const k of Object.keys(defaults)) {
        const input=$(k); if(!input)continue;
        if(input.type==='checkbox') input.checked=state[k];else input.value=state[k];
        let out=el.querySelector('[data-val="'+k+'"]');if(out) out.value=state[k]+out.dataset.unit;
      }
      for(const b of el.querySelectorAll('nav button')) b.setAttribute('aria-pressed',String(state.mode===b.dataset.act));
      el.dataset.theme=state.theme;
      el.querySelector('.hint').textContent=!state.visible?(desktop?'已隐藏。打开“显示”即可恢复。':'已恢复原界面。打开“启用”即可恢复皮肤。'):
         matchMedia('(prefers-reduced-motion: reduce)').matches?'已遵循系统的减少动态效果设置。':
         desktop?'设置仅保存在这台电脑上。':'空间不足时自动收起，设置仅保存在本机。';
    }
    const send=next=>{update(next); onChange({...state})};
    el.addEventListener('input',e=>{
      const target=e.target, k=target.dataset.key;
      if(k)send({...state,[k]:target.type==='checkbox'?target.checked:
        (target.type==='range'||k==='fps')?Number(target.value):target.value});
    });
    el.addEventListener('click',e=>{
      const k=e.target.dataset.act;
      if(k==='reset')send(defaults);
      else if(k==='off')send({...state,visible:false,mode:'companion'});
      else if(choices.mode.includes(k))send({...state,mode:k,visible:true,figure:true});
    });
    update(data);return update;
  }
  globalThis.AstralSettings=Object.freeze({defaults,normalize,panel});
})();
