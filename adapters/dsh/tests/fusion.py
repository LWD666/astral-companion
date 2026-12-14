"""Pixel checks on the synthetic page only. Never shipped with the plugin."""
import base64
import hashlib
import json
from io import BytesIO
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

fixtures = Path(__file__).parent
proof = fixtures.parent/'proof'

# Trigger a synchronous resting pose. Replay each draw on transparent black,
# before the browser discards the WebGL drawing buffer. No runtime readbacks.
capture = """() => {
  const canvas=root.querySelector('canvas'), gl=canvas.getContext('webgl2');
  const out={}, w=canvas.width,h=canvas.height;
  let rig=0;
  const pixels=()=>{
    const rgba=new Uint8Array(w*h*4);
    gl.readPixels(0,0,w,h,gl.RGBA,gl.UNSIGNED_BYTE,rgba);
    // Keep exact RGBA bytes. PNG conversion would unpremultiply the colors.
    let bytes='';
    for(let i=0;i<rgba.length;i+=16384)
      bytes+=String.fromCharCode(...rgba.subarray(i,i+16384));
    return btoa(bytes);
  };
  const names=['drawArrays','drawElements'];
  try {
    for(const name of names){
      const draw=gl[name].bind(gl);
      gl[name]=(...args)=>{
        const program=gl.getParameter(gl.CURRENT_PROGRAM);
        const loc=gl.getUniformLocation(program,'plane');
        const key=loc?(name==='drawElements'?'wing':'hour')+gl.getUniform(program,loc):'rig'+rig++;
        gl.clear(gl.COLOR_BUFFER_BIT);
        draw(...args);
        out[key]=pixels();
      };
    }
    model.configure({amount:0});
  } finally {
    for(const name of names)delete gl[name];
  }
  model.configure({amount:100});
  if(gl.getError())throw Error('readback failed');
  return out;
}"""


def read_layers(page):
    return {key: np.frombuffer(base64.b64decode(raw), dtype=np.uint8).reshape(480, 500, 4)[::-1]
            for key, raw in page.evaluate(capture).items()}


def digest(layers):
    # Rows 0..389 include the vessel above the reflected stem (film y=1099).
    return {key: hashlib.sha256((v[:390] if key == 'hour1' else v).tobytes()).hexdigest()
            for key, v in layers.items() if key not in ('wing5','wing6','hour4')}


def closeup(name, before, after):
    # 3x integer zoom, no sharpening or color correction.
    sheet = Image.new('RGB', (2544, 2596), '#101828')
    draw = ImageDraw.Draw(sheet)
    font = ImageFont.truetype('segoeuib.ttf', 38)
    for i, (label, crop) in enumerate([('rc2', before), ('rc4', after)]):
        x = 1272*i+6
        draw.text((x+24, 18), f'{name.upper()}    /    {label}    /    3x', '#d5e8fa', font)
        sheet.paste(crop.resize((1260, 2508), Image.Resampling.NEAREST), (x, 80))
    sheet.save(proof/f'closeup-{name}.png')


def steps(crop):
    a = np.asarray(crop, dtype=np.int16)

    def excess(strip):
        # Signed mean RGB step relative to the six adjacent gradients.
        d = np.diff(strip, axis=1).mean(axis=(0, 2))
        return round(float(abs(d[3] - np.median(np.delete(d, 3)))), 3)

    return {
        'flow': excess(a[42:280,133:141]),       # x=1317, sky
        'seat': excess(a[725:818,409:417]),     # x=1593, right of Send
        'canvas': excess(a[487:676,13:21]),     # x=1197, wing side
    }


def fusion_check(page, name):
    before = Image.open(fixtures/f'rc2-{name}.png').convert('RGB')
    after = Image.open(proof/f'{name}.png').convert('RGB').crop((1180,100,1600,936))
    closeup(name, before, after)
    old, new = steps(before), steps(after)
    print(name, 'seam excess (8-bit)', old, '->', new, flush=True)
    assert old['flow'] > 2 and old['seat'] > 10 and max(new.values()) < 1
    assert page.evaluate("""()=>{
      const c=root.querySelector('canvas'), gl=c.getContext('webgl2');
      return c.width===500 && c.height===480 &&
        getComputedStyle(c).backgroundColor==='rgba(0, 0, 0, 0)' &&
        gl.getContextAttributes().alpha && gl.getParameter(gl.COLOR_CLEAR_VALUE).every(v=>v===0);
    }""")
    # Eliminate actual scenery (including the horizontal shoreline) by comparing
    # with a forced-clear control at the identical viewport and underlay.
    page.evaluate("root.style.opacity='0'")
    original = np.array(Image.open(BytesIO(page.screenshot())))
    clear = page.add_style_tag(content="""
      #app [data-chat-flow], #app [data-composer-seat] {
        background:transparent!important;box-shadow:none!important;
      }
    """)
    control = np.array(Image.open(BytesIO(page.screenshot())))
    clear.evaluate("el=>el.remove()")
    page.evaluate("root.style.opacity=''")
    diff = np.abs(original.astype(np.int16)-control).max(axis=2)[90:935,245:]
    y,x = np.nonzero(diff)
    assert not len(y), (len(y),x.min()+245,y.min()+90,x.max()+245,y.max()+90,diff.max())

    layers = read_layers(page)
    reference = json.loads((fixtures/'rc2-planes.json').read_text())[name]
    actual = digest(layers)
    assert len(reference)==13 and actual==reference, [
        k for k in set(reference)|set(actual) if reference.get(k)!=actual.get(k)]
    assert 'wing6' not in layers
    bank, water, stem = [layers[k][:,:,3].astype(int) for k in ('wing5','hour4','hour1')]
    # Old flower alpha bbox x=341..462, y=409..477. Check the baked copy too.
    assert not bank[409:478,341:463].any() and not stem[409:].any()
    # Interior mist, water glints and a tapered outer envelope must all survive.
    assert bank.max()>50 and water.max()>150
    assert not bank[403:].any() and not water[430:].any()
    edge = bank.max(axis=1)[390:405]
    assert (np.diff(edge)<=0).all() and np.count_nonzero(edge)>=10
    assert np.abs(np.diff(bank,axis=0)).max()<=24
    assert np.abs(np.diff(water[420:],axis=0)).max()<=12
    # Compare with a static final composite including the real CSS masks.
    page.evaluate('model.configure({amount:0})')
    rest = np.array(Image.open(BytesIO(page.screenshot()))).astype(int)
    page.evaluate('model.configure({amount:100})')
    residual = np.abs(rest-original.astype(int))
    grass = residual[740:769,1465:1558]
    assert grass.max()<=1, grass.max()
    print(name, 'clear control identical, 13/13 protected passes, old grass max RGB delta',
          grass.max(), 'bank alpha tail', edge.tolist(), 'water tail max step',
          np.abs(np.diff(water[420:],axis=0)).max(), flush=True)

def shell_check(page, name):
    """Keep every structural box, including the 24px fade, then remove the shell itself."""
    evidence = page.evaluate("""() => {
      const menu=document.querySelector('[data-windows-menu]').shadowRoot;
      const $=s=>document.querySelector(s);
      const empty='rgba(0, 0, 0, 0)';
      function transparent(el,pseudo){
        const c=getComputedStyle(el,pseudo);
        return c.backgroundColor===empty && c.backgroundImage==='none' &&
          c.backdropFilter==='none' && c.boxShadow==='none' &&
          ['Top','Bottom','Left','Right'].every(side=>parseFloat(c['border'+side+'Width'])===0 ||
            c['border'+side+'Color']===empty);
      }
      const targets=['.mP3x-q_frame','.mP3x-q_sidebarCol','.wtg9ga_root','.wtg9ga_newSession',
        '.wtg9ga_scrollArea','.wtg9ga_scrollFade','.wtg9ga_footArea','.wtg9ga_footerActions',
        '.wtg9ga_settingsArea','.AnXs9G_triggerRow','[data-signed-out]','.mP3x-q_centerCol',
        '.an3WzG_root','header[data-window-drag]','.an3WzG_titleRow','.an3WzG_tabs',
        '[data-conversation-tabs]','[data-conversation-content]','[data-conversation-scroll]',
        '[data-chat-flow]','[data-composer-seat]','[data-shell-bottom]'];
      const frame=$('.mP3x-q_frame'), fade=$('.wtg9ga_scrollFade').getBoundingClientRect();
      return {paint:targets.filter(s=>!transparent($(s))),
        menu:menu.querySelectorAll('[role=menuitem]').length===2 &&
          [...menu.querySelectorAll('button')].every(b=>transparent(b)),
        caption:transparent(frame,'::before') && getComputedStyle(frame,'::before').height==='40px',
        ipc:window.captionIPC, fade:fade.height===24 && fade.bottom===$('.wtg9ga_footArea').getBoundingClientRect().top,
        tabs:$('[data-conversation-tabs]').offsetHeight>0 &&
          getComputedStyle($('[role=tab][aria-selected=true]'),'::after').backgroundColor!==empty};
    }""")
    assert not evidence['paint'] and all(evidence[k] for k in ('menu','caption','fade','tabs')), evidence
    assert evidence['ipc'][1:]==['rgba(0, 0, 0, 0)',
        'rgba(239, 246, 255, 1)' if name=='night' else 'rgba(20, 36, 66, 1)'], evidence
    # Opacity on the foreground, never on the structural targets or their ancestors.
    hide = page.add_style_tag(content="""
      #root, [data-windows-menu], .caption-buttons, .wtg9ga_brand, .wtg9ga_toggle,
      .wtg9ga_panelList,.wtg9ga_regionArea,[data-signed-out] > *, .an3WzG_titleCluster,
      [data-conversation-tabs] > button, [data-chat-flow] > *, [data-composer-card],
      [data-shell-bottom] > * {opacity:0!important}
      .wtg9ga_newSession {color:transparent!important;text-shadow:none!important}
    """)
    try:
        shell = np.asarray(Image.open(BytesIO(page.screenshot())),dtype=np.int16)
        bare = page.add_style_tag(content='#app {opacity:0!important}')
        try:
            sky = np.asarray(Image.open(BytesIO(page.screenshot())),dtype=np.int16)
        finally:
            bare.evaluate('el=>el.remove()')
    finally:
        hide.evaluate('el=>el.remove()')
    delta = np.abs(shell-sky).max(axis=2)
    y,x = np.nonzero(delta)
    print(name,'caption IPC',evidence['ipc'][1:], 'shell pixels',delta.size,
          'different',len(y),'max',delta.max(),flush=True)
    assert not len(y), (x.min(),y.min(),x.max(),y.max())
