// One disposable stylesheet. Only structural backplates become transparent.
// The native base stays opaque for sticky controls and panels that reuse it.
function skinCSS({mode,glass,blur}) {
  const night=mode==='night';
  const filter=glass&&blur?'blur('+blur+'px) saturate(118%)':'none';
  return `
body,body[data-ds-dark-theme] {
  --ff-blur:${filter};--ff-rim:var(--dsw-alias-border-l3);
  --ff-glow:inset 0 0 0 1px var(--ff-rim),inset 0 1px 0 #ffda9424,0 5px 20px ${night?'#030b1b38':'#27468017'};
  --ff-gold:var(--dsw-alias-state-warn-label);
  --shiki-foreground:var(--dsw-alias-label-primary);--shiki-background:var(--dsw-alias-markdown-code-block);
  --shiki-token-constant:var(--dsw-alias-json-tree-property);--shiki-token-string:var(--dsw-alias-json-tree-string);
  --shiki-token-keyword:var(--dsw-alias-json-tree-keyword);--shiki-token-function:var(--ff-gold);
  --shiki-token-parameter:var(--dsw-alias-state-error-primary);--shiki-token-comment:var(--dsw-alias-label-tertiary);
  --shiki-token-string-expression:var(--shiki-token-string);--shiki-token-punctuation:var(--shiki-foreground);
  --shiki-token-link:var(--dsw-alias-link);
  isolation:isolate;color-scheme:${night?'dark':'light'};
  background:linear-gradient(145deg,${night?'#0b1120,#13233d 62%,#0f172a':'#e3e3fc,#d6edfb 55%,#c8eeef'})!important;
  color:var(--dsw-alias-label-primary)!important;accent-color:var(--dsw-alias-brand-primary)
}
/* AppFrame paints three separate surfaces under Windows. Leave the drag
   region, 40px caption geometry and the native menu's shadow root alone. */
body :is(#root,#app):has([data-shell-overlay]),
body div:has(> [data-shell-overlay]),
body div:has(> [data-shell-overlay])::before,
body div:has(> [data-shell-overlay]) > :is([class*="_centerCol"],[class*="_sidebarCol"],[data-shell-bottom],[data-rightbar-col]),
body [data-windows-menu],
body [class*="_sidebarCol"] :is(.wtg9ga_root:not([role=dialog]),[class$="_root"]:has([data-sidebar-scrollport]):not([role=dialog]),[class$="_scrollFade"],[class$="_footArea"],
  [class$="_footerActions"],[class$="_settingsArea"],[class$="_triggerRow"]),
body [data-sidebar-scrollport] + [aria-hidden=true],
body .an3WzG_root[data-phase],
body [data-phase]:has([data-conversation-content]:not([data-conversation-variant="embedded"])),
body [data-conversation-content]:not([data-conversation-variant="embedded"]),
body [data-phase] header[data-window-drag]:has([data-conversation-header-leading],[data-conversation-header-corner]),
body [data-phase] header[data-window-drag] :is(.an3WzG_titleRow,.an3WzG_tabs,[data-conversation-tabs]),
body [data-composer-seat],
body [data-chat-flow]:not([data-step-process-content]) {
  background:transparent!important;box-shadow:none!important;backdrop-filter:none!important;
  border-color:transparent!important
}
/* A floating drawer is a dialog. Only the docked rail gets bare glass. */
body [class*="_sidebarCol"] [class$="_newSession"]:not(:hover),
body [class*="_footArea"] button[data-signed-out]:not(:hover):not([aria-expanded=true]) {
  background:transparent!important;border-color:transparent!important;box-shadow:none!important
}
body [class*="_sidebarCol"] [class$="_newSession"]:hover {
  background:var(--dsw-alias-interactive-bg-hover)!important
}
body [class*="_sidebarCol"],body header[data-window-drag]:has([data-conversation-header-leading]) {
  text-shadow:0 1px 4px ${night?'#081327a6':'#f6faff99'}
}
/* Preserve sticky trajectory headers and floating previews that reuse sidebar fill. */
body :is([class$="_mainPanel"],[data-rightbar-col],.wnFoaW_dragPreview,.olCj9W_notice,.timeline-task-card) {
  --dsw-specific-sidebar-fill:var(--dsw-alias-bg-overlay)
}
/* One material per surface. Only the density changes for text over other UI. */
body :is([data-composer-card],[data-message-bubble],[data-tool],[data-program-call],[data-terminal],[data-session-panel]),
body div:has(> [data-code-block-content]),
body div:has(> [data-code-block-banner]):not([class*="_bannerWrap"]) {
  background:var(--dsw-alias-card-fill)!important;
  backdrop-filter:var(--ff-blur)!important;
  box-shadow:var(--ff-glow)!important
}
body [data-message-bubble] {background:var(--dsw-specific-bubble)!important}
body [data-composer-card] {
  background:linear-gradient(118deg,#78e8d40c,transparent 56%,#ffcf800c),var(--dsw-specific-input-major)!important
}
body [data-composer-card]:focus-within {
  box-shadow:0 0 0 1px var(--dsw-alias-brand-primary),0 0 22px #68dfd72e!important
}
body [data-composer-input] {color:var(--dsw-alias-label-primary);caret-color:var(--dsw-alias-brand-primary)}
body [data-composer-placeholder],body [data-composer-input]::placeholder {color:var(--dsw-alias-label-caption)!important;opacity:1}
body :is([data-tool],[data-program-call]) {border-radius:10px}
body [data-code-block-content] pre,body [data-code-block-banner] {background:transparent!important}
body [data-code-block-banner] {border-bottom-color:var(--ff-rim)}
body .AhNOcG_bannerWrap {background:var(--dsw-alias-markdown-code-block-banner)!important}
body :is([role=dialog],[role=alertdialog],dialog[open],[role=menu],[role=listbox],[data-menu-popup],
  [data-menu-material],[data-menu-backing],[data-shortcut-modal],[data-approval-key],
  [data-global-panel]:not(:has([data-plugin-panel],[data-testid="task-manager-page"])),
  [data-question-panel],[data-session-panel="overlay"],[data-dockkit-float],[data-sidebar-right-panel] [data-dockkit-host=dock] > [data-dockkit-content],
  [data-sidebar-right-panel] [data-dockkit-empty]) {
  color:var(--dsw-alias-label-primary);background:var(--dsw-alias-bg-overlay)!important;
  backdrop-filter:var(--ff-blur)!important;box-shadow:var(--ff-glow)!important;text-shadow:none
}
body [data-menu-material] > ._4xPJAW_material {
  background:transparent!important;backdrop-filter:none!important
}
/* Keep the single sky continuous across the two task surfaces. Do not
   change the solid base token shared by dialogs, menus and editors. */
body [data-global-panel]:has(:is([data-plugin-panel],[data-testid="task-manager-page"])) {
  color:var(--dsw-alias-label-primary);
  --ff-page-tint:${night?'#0c193338':'#eef6ff54'};
  background:linear-gradient(90deg,transparent,var(--ff-page-tint) min(64px,12%),
    var(--ff-page-tint) 92%,transparent)!important;
  backdrop-filter:none!important;box-shadow:none!important;
  text-shadow:0 1px 4px ${night?'#08132799':'#f6faff99'}
}
body [data-global-panel] :is([data-plugin-panel],[data-testid="task-manager-page"]),
body [data-global-panel] [data-plugin-bar][data-natural]::before {
  background:transparent!important
}
body [data-global-panel] [data-plugin-bar][data-natural][data-scrolled]::before {
  background:${night?'#101d34ed':'#eaf3ffed'}!important;
  backdrop-filter:var(--ff-blur)!important
}
body [data-global-panel] [data-testid="task-manager-page"] [class$="_recommendation"]:not(:hover):not(:focus-visible) {
  background:${night?'#10213b54':'#f6faff66'}!important;
  box-shadow:inset 0 0 0 1px ${night?'#bde9fa16':'#30577819'}
}
body [data-global-panel] [data-testid="task-manager-page"] [class$="_recommendation"] :has(> [class$="_tileGlyph"]) {
  background:${night?'#76e2d614':'#2d97aa14'}!important;
  box-shadow:inset 0 0 0 1px var(--ff-rim)
}
body [data-global-panel] :is([role="dialog"],[role="menu"],[data-menu-popup],button,input,textarea) {
  text-shadow:none
}`;
}

class FireflyTheme {
  constructor(api){this.api=api;this.releases=[];}
  sync(s) {
    if(!s.visible||s.mode==='native'){this.dispose();return;}
    const key=[s.mode,s.glass,s.blur].join('/');
    if(key===this.key)return;
    if(!this.releases.length)for(const skin of skins)this.releases.push(this.api.register(skin));
    if(this.mode!==s.mode) {
      const {tokens}=skins[s.mode==='night'?0:1];
      // Deliberately pin both host schemes. Do not setTheme() or write the user's preference.
      const pairs=Object.fromEntries(Object.entries(tokens).map(([k,v])=>[k,{dark:v,light:v}]));
      const old=this.release;
      this.release=this.api.overrideTokens('dsh-firefly-companion',pairs);
      old?.();
      this.mode=s.mode;
    }
    if(!this.sheet) {
      this.sheet=document.createElement('style');
      this.sheet.setAttribute('data-firefly','skin');
      document.head.appendChild(this.sheet);
    }
    this.sheet.replaceChildren(skinCSS(s));
    this.key=key;
  }
  dispose() {
    this.sheet?.remove();this.sheet=null;
    this.release?.();this.release=null;
    for(const off of this.releases.splice(0).reverse())off();
    this.mode=this.key=null;
  }
}

// The shell.overlay slot sits above conversation text. Keep only WebGL there.
class FireflyBackdrop {
  constructor(){this.serial=0;}
  dock(rect){
    this.rect=rect;
    if(!this.sky||this.sky.hidden||!rect)return;
    // Source shoreline y=1364. Keep the water contact below it when cover
    // has room to pan. Never chase a popup into the upper half of the sky.
    const {innerWidth:w,innerHeight:h}=window, sky=this.sky;
    const zoom=Math.max(w/sky.width,h/sky.height);
    const contact=rect.y+rect.h*.82;
    const target=rect.quiet||rect.hidden||contact<h*.56?h*.715:contact-26;
    const offset=Math.min(0,Math.max(h-zoom*sky.height,target-1364*zoom));
    sky.style.objectPosition='right '+Math.round(offset)+'px';
  }
  async set(mode,immersion,update) {
    if(!mode){this.dispose();update({sky:'off'});return;}
    if(!this.sky) {
      this.sky=document.createElement('canvas');
      this.sky.setAttribute('data-firefly','sky');
      this.sky.setAttribute('aria-hidden','true');
      Object.assign(this.sky.style,{position:'fixed',inset:0,width:'100%',height:'100%',zIndex:'-1',
        objectFit:'cover',objectPosition:'right 71.5%',pointerEvents:'none',
        // Attenuate only the sky, revealing the continuous body gradient.
        maskImage:'radial-gradient(ellipse 48% 83% at 54% 43%,#0006 12%,#0008 38%,#000e 79%,black 100%)'});
      document.body.prepend(this.sky);
    }
    const sky=this.sky;
    sky.style.opacity=String(immersion/100);
    if(this.mode===mode)return;
    this.mode=mode;
    const serial=++this.serial;
    sky.hidden=true;
    update({sky:'loading'});
    let image;
    try {
      image=await decodePlate(FireflySky[mode]);
      if(serial!==this.serial)return;
      // Both 2720x1530 skies have the same shoreline. Keep celestial geometry
      // 1:1 and give only the reflections extra depth, once per decode.
      const w=image.width,h=image.height;
      sky.width=w;sky.height=Math.round(h*1.248);
      const ctx=sky.getContext('2d',{alpha:false});
      ctx.drawImage(image,0,0);
      // Do not elongate stars at the left shore or splice at the horizon.
      const depth=ctx.createLinearGradient(0,h-110,0,sky.height);
      const water=mode==='night'?'#20355b':'#abcce2';
      for(const [y,alpha] of [[0,'00'],[.05,'20'],[.11,'80'],[.17,'df'],[.22,'ff']])
        depth.addColorStop(y,water+alpha);
      depth.addColorStop(1,mode==='night'?'#0a172f':'#dcecf9');
      ctx.fillStyle=depth;
      ctx.fillRect(0,h-110,w,sky.height-h+110);
      sky.hidden=false;
      this.dock(this.rect);
      update({sky:mode});
    } catch {if(serial===this.serial)update({sky:'failed'});}
    finally {image?.close();}
  }
  dispose(){
    this.serial++;this.mode=null;
    if(this.sky){this.sky.remove();this.sky.width=this.sky.height=1;this.sky=null;}
  }
}
