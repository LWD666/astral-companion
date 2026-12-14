// DSH 0.3 design-platform. Keep type, font scaling, radii and control sizes native.
function fireflyPalette(night) {
  const tokens={};
  const add=(value,names)=>{for(const key of names.split(/\s+/))tokens['--dsw-'+key]=value;};
  const pair=(dark,light,keys)=>add(night?dark:light,keys);
  const alias=(dark,light,keys)=>pair(dark,light,keys.split(' ').map(k=>'alias-'+k).join(' '));
  const ramp=(family,steps,colors)=>steps.split(' ').forEach((k,i)=>add('#'+colors.split(' ')[i],'static-'+family+'-'+k));
  ramp('amber','100 400 500 600 900','fff1d5 ffd38a edae52 97591b 372818');
  ramp('blue','50 50p 75 100 300 400 450 500 600 800 900 950','edfaff e6f6ff dff3ff cceaff 95dafa 63c7ed 43abda 1884b6 126592 184973 15385a 102643');
  ramp('deepseek','50 100 200 300 400 450 500 600 700-delete 800 900','e4faf8 c8f3f0 a7e9e5 82e4d9 58cabf 23afa8 078484 036b76 15506b 193d57 152841');
  ramp('green','100 400 500 500-a08 500-a12 900','d7faeb 72edbd 169d72 169d7214 169d721f 133737');
  ramp('red','50 100 400 400-a12 500 600 600-a08 900','fff1f4 ffdae2 ff8799 ff87991f de4564 b32748 b3274814 511831');
  ramp('violet','400 600','c1afff 6142ae');
  ramp('neutral','00 50 100 150 200 250 300 400 500 550 600 700 800 850 900 1000',
    'ffffff f6fafe f0f5fd e7eef8 dce5f1 d3dfed c7d4e6 9dacc5 798ca7 607696 4a617f 344762 22314a 1b2941 101a30 080e1d');
  ramp('neutral-bluish','00 50 55 60 75 90 100 150 200 300 310 400 500 600 700 750 800 850 875 900 950 1000',
    'f8fbff f3f9ff f0f7ff edf5ff e9f2fe e5effc e0eafa dbe7f6 d0dff1 c5d5ee bfcee4 a0b5d2 8096b8 586f91 415979 344968 263856 1d2c49 17233c 131e35 0f172a 0b1120');

  const ink=night?'#eff6ff':'#142442',sub=night?'#cbdcf2':'#304766',muted=night?'#b7cae5':'#405673';
  const accent=night?'#78e8d4':'#006578',gold=night?'#ffda94':'#804710';
  const base=night?'#0b1120':'#e3edfc',layer=night?'#0f172a':'#eff6ff';
  const popup=night?'#101d34ef':'#f1f7ffef',card=night?'#13243dcc':'#f2f8ffd6';
  const selected=night?'#235064':'#b8e8ef',line=night?'#78e8d44d':'#21678d4d';
  const a=(value,keys)=>alias(value,value,keys);
  a(base,'bg-base bg-presentation-stage illustration-background');
  a(layer,'bg-layer-1 bg-document-preview illustration-inset');
  alias('#182844','#e7f1ff','bg-layer-2 bg-module-platform bg-multi-select illustration-surface interactive-bg-hover-solid');
  alias('#223757','#d7e5fa','bg-layer-3 illustration-backing button-floating-hover tooltip-key-bg');
  a(popup,'bg-overlay settings-card-fill hovercard-bg button-elevated-fill button-floating-fill toast-bg tooltip-bg menu-group-header-fill');
  add(popup,'specific-menu menu-surface-fill specific-tip specific-login-input');
  add(card,'specific-selector specific-input-major');
  a(card,'card-fill card-tile-fill turn-trigger-bg markdown-code-segment-unselected');
  alias('#07152bde','#eff7ffeb','markdown-code-block');
  alias('#1d3251e6','#daeafbe6','markdown-code-block-banner markdown-inline-code markdown-citation markdown-tag');
  alias('#233c59','#d3e6fa','card-fill-hover turn-trigger-bg-hover button-primary-dimmed');
  alias('#02081973','#22395755','bg-mask-1');
  alias('#02081938','#253c5928','bg-mask-2 illustration-shadow');
  a('#050b1c99','bg-mask-3');a('#060c1bea','bg-mask-photo');a(popup,'bg-mask-drop');
  alias('#78e8d422','#00657819','bg-skeleton interactive-bg-hover json-tree-hover markdown-placeholder');
  alias('#78e8d436','#0065782b','interactive-bg-active interactive-bg-hover-accent button-ghost-active-hover');
  a(selected,'button-ghost-active-fill appearance-selected-fill markdown-code-segment-selected state-business-tertiary');
  pair('#16445bd9','#c7edf7e6','specific-bubble');
  add(selected,'specific-sidebar-nav-item-active specific-sidebar-nav-item-active-accent specific-bubble-highlight');
  // Windows preload samples this value on a body child for the native caption.
  add('transparent','specific-sidebar-fill');
  pair('#78e8d414','#00657812','specific-sidebar-glass-fill specific-sidebar-glass-collapsed-fill');
  pair('#78e8d421','#00657819','specific-sidebar-glass-hover specific-sidebar-glass-collapsed-hover specific-file-upload-track');
  pair('#71bcd218','#967adb16','specific-sidebar-tint specific-sidebar-wash-top');
  pair('#64e8d818','#37afc218','specific-sidebar-wash-bottom');
  add('transparent','specific-sidebar-wash-top-clear specific-sidebar-wash-bottom-clear');
  add(accent,'specific-sidebar-right-flash focus-ring-color');
  add(gold,'specific-guide-hero');
  a(ink,'label-primary label-primary-bluish label-document-preview hovercard-label-primary tooltip-label toast-label json-tree-punctuation');
  a(sub,'label-secondary label-primary-dimmed hovercard-label-secondary menu-icon json-tree-icon');
  a(muted,'label-tertiary label-caption label-dimmed hovercard-label-tertiary state-idle-primary chart-system illustration-detail');
  a(accent,'brand-primary brand-primary-new-colorprimary-new-color brand-text button-primary-fill button-info-fill button-contrast-fill link state-business-primary trajectory-accent onboarding-accent chart-messages label-deep-diving json-tree-string toast-action');
  alias('#a0f5e2','#004a62','button-primary-hover button-info-hover');
  alias('#082131','#ffffff','label-primary-foreground label-primary-inverted label-on-color switch-thumb');
  a('#ffffff','brand-primary-invert');
  a('#193453ed','button-tool-bar-fill button-tool-bar-fill-invisible');a('#265572','button-tool-bar-hover');
  alias('#ffffff55','#28436055','label-shimmer label-deep-diving-shimmer');
  a(gold,'state-warn-label state-warn-primary state-warn-secondary json-tree-number');
  alias('#573e21','#ffebc3','state-warn-tertiary');
  alias('#cebaff','#6243a4','state-done-primary hovercard-state-done json-tree-keyword chart-tools');
  alias('#93d7ff','#16568c','json-tree-property');
  alias('#83efc1','#006644','state-success-primary state-success-secondary file-diff-added-marker');
  alias('#183e39','#d0f6e6','state-success-tertiary file-diff-added-bg file-diff-added-gutter code-diff-added');
  alias('#ff9eae','#a31e45','state-error-primary state-error-secondary file-diff-deleted-marker hovercard-state-error');
  alias('#4d2639','#ffdee7','file-diff-deleted-bg file-diff-deleted-gutter code-diff-deleted interactive-bg-hover-danger');
  alias('#78e8d421','#15477520','border-l1 border-inverted border-inverted2');
  alias('#78e8d435','#15477532','border-l2 border-l2-darkmode-thin');
  a(line,'border-l3 border-l4 settings-card-stroke');
  a(accent,'appearance-selected-border border-selected button-ghost-active-border onboarding-checkbox-border');
  alias('#bedbff55','#38548155','scrollbar-bg-l1 scrollbar-bg-l2');
  alias('#bedbffa6','#385481a6','scrollbar-hover-l1 scrollbar-hover-l2 bg-document-selection');
  a(popup,'onboarding-card-fill onboarding-secondary-fill');
  for(const [key,tone] of [['violet','#9578df'],['blue','#468acd'],['cyan','#42cdbb']])
    add(base+', '+tone+' 52%, '+base,'gradient-onboarding-'+key+'-stops');
  add('linear-gradient(180deg,'+base+',transparent)','linear-gradient-think linear-think-select');
  add(line,'elevation-stroke-color');
  add('0 0 0 .5px '+line,'elevation-stroke');
  const shadow=night?'#03091b66':'#34478124';
  add('0 2px 6px '+shadow,'shadow-lv1 shadow-lv1-blur');
  add('0 6px 18px '+shadow,'shadow-lv2');
  add('0 14px 40px '+shadow,'shadow-lv3');
  add('var(--dsw-elevation-stroke),var(--dsw-shadow-lv2)','elevation-soft elevation-panel');
  add('var(--dsw-elevation-stroke),var(--dsw-shadow-lv3)','elevation-prominent');
  add('var(--ff-blur,none)','menu-backdrop-filter mask-blur');
  return Object.freeze(tokens);
}
const skins=['night','dawn'].map((mode,i)=>({
  id:'dsh-firefly-'+mode,label:i?'流萤 · 黎明':'流萤 · 星夜',
  colorScheme:i?'light':'dark',tokens:fireflyPalette(!i)
}));
