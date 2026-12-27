// One disposable stylesheet. Only structural backplates become transparent.
// The native base stays opaque for sticky controls and panels that reuse it.
function skinCSS({mode,glass,blur}) {
  const filter=glass&&blur?'blur('+blur+'px) saturate(118%)':'none';
  return `
body,body[data-ds-dark-theme] {
  --robin-blur:${filter};--robin-soft:${glass&&blur?'blur('+Math.min(4,blur*.22)+'px)':'none'};--robin-rim:var(--dsw-alias-border-l3);
  --robin-glow:inset 0 0 0 1px var(--robin-rim),inset 0 1px 0 #ffda9424,0 5px 20px #27468017;
  --robin-gold:var(--dsw-alias-state-warn-label);
  --shiki-foreground:var(--dsw-alias-label-primary);--shiki-background:var(--dsw-alias-markdown-code-block);
  --shiki-token-constant:var(--dsw-alias-json-tree-property);--shiki-token-string:var(--dsw-alias-json-tree-string);
  --shiki-token-keyword:var(--dsw-alias-json-tree-keyword);--shiki-token-function:var(--robin-gold);
  --shiki-token-parameter:var(--dsw-alias-state-error-primary);--shiki-token-comment:var(--dsw-alias-label-tertiary);
  --shiki-token-string-expression:var(--shiki-token-string);--shiki-token-punctuation:var(--shiki-foreground);
  --shiki-token-link:var(--dsw-alias-link);
  isolation:isolate;color-scheme:light;
  background:linear-gradient(145deg,#f5fbff,#d8efff 50%,#bdeff7)!important;
  color:var(--dsw-alias-label-primary)!important;accent-color:var(--dsw-alias-brand-primary)
}
/* A continuous beach under the native shell. Avoid a vertical tint band. */
/* Lighten the artwork itself, including the Windows title row. Avoid
   filtering a sidebar ancestor of the fixed caption controls. */
body [data-robin="beach"]{
  object-position:45% bottom;
  mask-image:linear-gradient(90deg,#0008 0%,#0009 min(16vw,240px),#000 min(38vw,550px))
}
/* Feather the scenery, never the controls. As the last negative-z
   layer this spans the caption too, with no edge at the sidebar seam. */
body:has(> [data-robin="beach"])::after{
  content:"";position:fixed;inset:0 auto 0 0;width:min(39vw,555px);z-index:-1;
  pointer-events:none;backdrop-filter:var(--robin-soft);
  mask-image:linear-gradient(90deg,#000 0%,#000e 42%,#0000 99%)
}
body:has(> [data-robin="beach"]):has([data-global-panel] [data-plugin-panel])::after{
  width:100%;
  mask-image:linear-gradient(90deg,#000 0%,#000e 31%,#0009 57%,#0004 100%)
}
body:has([data-chat-flow]) [data-robin="beach"]{filter:brightness(1.075) saturate(.89)}
body [data-robin="festival"]{position:fixed;inset:0;z-index:-1;pointer-events:none;overflow:hidden;display:none}
body:has([data-conversation-variant="main"]):not(:has([data-global-panel]:not([data-global-panel="false"]))) [data-robin="festival"]{display:block}
body [data-robin="festival"]::before,body [data-robin="festival"]::after{
  content:"";position:absolute;display:block;width:clamp(90px,17vw,325px);aspect-ratio:1;background-image:var(--robin-balls);background-repeat:no-repeat;background-size:200% 200%;
  top:5%;right:-1%;background-position:0% 0%;transform:rotate(12deg);opacity:.94;animation:robin-floating 4s ease-in-out infinite alternate
}
body [data-robin="festival"]::after{width:clamp(114px,22vw,446px);top:auto;bottom:-17vw;right:24%;background-position:100% 100%;filter:blur(4px);animation-delay:-2.7s}
body [data-robin="festival"] i{
  position:absolute;top:32%;right:9%;color:#214da3;font:italic bold clamp(11px,1.13vw,22px)/1.5 "Microsoft YaHei UI",sans-serif;
  text-align:center;letter-spacing:.13em;padding:.35em .95em;transform:rotate(-18deg);background:linear-gradient(115deg,#acdeff,#fef3ff 59%,#caf1ff);
  border:2px solid white;border-radius:4px;display:none;box-shadow:0 3px 10px #3468a131;animation:robin-floating 3s ease-in-out infinite alternate-reverse
}
body [data-robin="festival"] i::before{content:"✦　夏日新声"}
body [data-robin="festival"] i::after{content:"ROBIN · SUMMER LIVE";display:block;font:bold .55em Arial;letter-spacing:.05em}
body:has([data-conversation-variant="main"][data-content-phase="hero"]) [data-robin="festival"] i{display:block}

@keyframes robin-floating{to{translate:-.6vw 1.4vh;rotate:5deg}}
body:has(> [data-astral-premiere]) [data-robin="festival"]::before,
body:has(> [data-astral-premiere]) [data-robin="festival"]::after,
body:has(> [data-astral-premiere]) [data-robin="festival"] i{animation-play-state:paused}
@media(prefers-reduced-motion:reduce){body [data-robin="festival"]::before,body [data-robin="festival"]::after,body [data-robin="festival"] i{animation:none}}
@media(max-width:970px){body [data-robin="festival"]{visibility:hidden}}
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
/* The plugin manager shares one uninterrupted sky with the navigation.
   Soften only the artwork behind fine print. Never blur text or icons. */
body [data-global-panel] [data-plugin-body] :is([data-plugin-scroll-list],[data-plugin-detail],[data-plugin-section-detail],[data-plugin-config]) {
  background:transparent!important;backdrop-filter:none!important
}
body:has([data-chat-flow]) [data-robin="beach"] {
  mask-image:linear-gradient(to right,#0008 0%,#0006 30%,#0005 68%,#0006 82%,black 99%)
}
body:has([data-chat-flow]) [data-robin="festival"]{opacity:.33!important}
body:has([data-global-panel] [data-plugin-panel]) [data-robin="beach"]{
  mask-image:linear-gradient(90deg,#0008,#0009 min(16vw,240px),#000 min(38vw,550px)),
    linear-gradient(180deg,#000 0%,#000c 26%,#0007 56%,#0007 78%,#000b 100%);
  mask-composite:intersect;
  filter:saturate(1.04)
}
/* A floating drawer keeps its own dialog surface. */
body [class*="_sidebarCol"] [class$="_newSession"]:not(:hover),
body [class*="_footArea"] button[data-signed-out]:not(:hover):not([aria-expanded=true]) {
  background:transparent!important;border-color:transparent!important;box-shadow:none!important
}
body [class*="_sidebarCol"] [class$="_newSession"]:hover {
  background:var(--dsw-alias-interactive-bg-hover)!important
}
body [class*="_sidebarCol"],body header[data-window-drag]:has([data-conversation-header-leading]) {
  text-shadow:0 1px 4px #f6faff99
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
  backdrop-filter:var(--robin-blur)!important;
  box-shadow:var(--robin-glow)!important
}
body [data-message-bubble] {background:var(--dsw-specific-bubble)!important}
body [data-composer-card] {
  background:linear-gradient(118deg,#78e8d40c,transparent 56%,#ffcf800c),var(--dsw-specific-input-major)!important
}
body [data-conversation-content][data-content-phase="hero"] [data-composer-card] {
  background:linear-gradient(115deg,#eef9ffdb,#f0faffbf)!important
}
body [data-composer-card]:focus-within {
  box-shadow:0 0 0 1px var(--dsw-alias-brand-primary),0 0 22px #68dfd72e!important
}
body [data-composer-input] {color:var(--dsw-alias-label-primary);caret-color:var(--dsw-alias-brand-primary)}
body [data-composer-placeholder],body [data-composer-input]::placeholder {color:var(--dsw-alias-label-caption)!important;opacity:1}
body :is([data-tool],[data-program-call]) {border-radius:10px}
body [data-code-block-content] pre,body [data-code-block-banner] {background:transparent!important}
body [data-code-block-banner] {border-bottom-color:var(--robin-rim)}
body .AhNOcG_bannerWrap {background:var(--dsw-alias-markdown-code-block-banner)!important}
body :is([role=dialog],[role=alertdialog],dialog[open],[role=menu],[role=listbox],[data-menu-popup],
  [data-menu-material],[data-menu-backing],[data-shortcut-modal],[data-approval-key],
  [data-global-panel]:not(:has([data-plugin-panel],[data-testid="task-manager-page"])),
  [data-question-panel],[data-session-panel="overlay"],[data-dockkit-float],[data-sidebar-right-panel] [data-dockkit-host=dock] > [data-dockkit-content],
  [data-sidebar-right-panel] [data-dockkit-empty]) {
  color:var(--dsw-alias-label-primary);background:var(--dsw-alias-bg-overlay)!important;
  backdrop-filter:var(--robin-blur)!important;box-shadow:var(--robin-glow)!important;text-shadow:none
}
body [data-menu-material] > ._4xPJAW_material {
  background:transparent!important;backdrop-filter:none!important
}
/* Keep the single sky continuous across the two task surfaces. Do not
   change the solid base token shared by dialogs, menus and editors. */
body [data-global-panel]:has(:is([data-plugin-panel],[data-testid="task-manager-page"])) {
  color:var(--dsw-alias-label-primary);
  background:#eef6ff42!important;
  backdrop-filter:none!important;box-shadow:none!important;
  text-shadow:0 1px 4px #f6faff99
}
body [data-global-panel] :is([data-plugin-panel],[data-testid="task-manager-page"]),
body [data-global-panel] [data-plugin-bar][data-natural]::before {
  background:transparent!important
}
body [data-global-panel]:has([data-plugin-panel]) {
  --dsw-alias-label-tertiary:#2d4a66;--dsw-alias-label-caption:#2d4a66
}
body [data-global-panel]:has([data-plugin-panel]),
body [data-global-panel] [data-plugin-body] > [data-plugin-bar] {
  background:transparent!important;backdrop-filter:none!important
}
/* When a compact detail page scrolls behind the pinned toolbar, obscure
   the moving content only while it is actually underneath the controls. */
body [data-global-panel] [data-plugin-body] > [data-plugin-bar][class*="_pageBarWorkspace"]::before {
  content:"";position:absolute;inset:0;pointer-events:none;z-index:-1;
  background:#e5f4ffeb;backdrop-filter:var(--robin-blur);opacity:0;
  transition:opacity .12s ease-out
}
body [data-global-panel] [data-plugin-body][data-robin-scrolled] > [data-plugin-bar][class*="_pageBarWorkspace"]::before {
  opacity:1
}
body [data-global-panel] [data-testid="task-manager-page"] [class$="_recommendation"]:not(:hover):not(:focus-visible) {
  background:#f6faff66!important;
  box-shadow:inset 0 0 0 1px #30577819
}
body [data-global-panel] [data-testid="task-manager-page"] [class$="_recommendation"] :has(> [class$="_tileGlyph"]) {
  background:#2d97aa14!important;
  box-shadow:inset 0 0 0 1px var(--robin-rim)
}
body [data-global-panel] :is([role="dialog"],[role="menu"],[data-menu-popup],button,input,textarea) {
  text-shadow:none
}`;
}

class RobinTheme {
  constructor(api){this.api=api;this.releases=[];}
  sync(s) {
    if(!s.visible||s.mode==='native'){this.dispose();return;}
    const key=[s.mode,s.glass,s.blur].join('/');
    if(key===this.key)return;
    if(!this.releases.length)for(const skin of skins)this.releases.push(this.api.register(skin));
    if(this.mode!==s.mode) {
      const {tokens}=skins[0];
      // Deliberately pin both host schemes. Do not setTheme() or write the user's preference.
      const pairs=Object.fromEntries(Object.entries(tokens).map(([k,v])=>[k,{dark:v,light:v}]));
      const old=this.release;
      this.release=this.api.overrideTokens('dsh-robin-companion',pairs);
      old?.();
      this.mode=s.mode;
    }
    if(!this.sheet) {
      this.sheet=document.createElement('style');
      this.sheet.setAttribute('data-robin','skin');
      document.head.appendChild(this.sheet);
      // The native scroll timeline may freeze its last sample when the next
      // plugin has no overflow. Use actual scroll offsets, including resets.
      const pane='[data-plugin-body]';
      const update=el=>el.toggleAttribute('data-robin-scrolled',el.scrollTop>0);
      const observe=event=>{if(event.target?.matches?.(pane))update(event.target);};
      document.querySelectorAll(pane).forEach(update);
      document.addEventListener('scroll',observe,{capture:true,passive:true});
      this.releases.push(()=>{
        document.removeEventListener('scroll',observe,true);
        document.querySelectorAll(pane+'[data-robin-scrolled]').forEach(el=>el.removeAttribute('data-robin-scrolled'));
      });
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

