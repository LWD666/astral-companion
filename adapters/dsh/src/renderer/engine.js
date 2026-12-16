// Decode only bundled pixels. ImageBitmap uses its own alpha conversion on upload.
async function decodePlate(uri) {
  const match=/^data:image\/(png|webp);base64,/.exec(uri);
  if(!match)throw Error('Invalid embedded plate');
  const raw=atob(uri.slice(match[0].length)), bytes=new Uint8Array(raw.length);
  for(let i=0;i<bytes.length;i++)bytes[i]=raw.charCodeAt(i);
  return createImageBitmap(new Blob([bytes],{type:'image/'+match[1]}),
    {premultiplyAlpha:'premultiply',colorSpaceConversion:'none'});
}
/* Firefly Companion | WebGL 2. No network sources, event tracking, or third-party runtime. */
const FireflyStage = (() => {
  'use strict';
  const vertex='#version 300 es\n'+String.raw`
  precision highp float;
  layout(location=0) in vec4 geometry;  // model xy, packed UV
  layout(location=1) in vec4 bind;      // part id, distance, seam weight, type
  layout(location=2) in vec4 axis;      // perpendicular xy, local u,v
  uniform vec4 rect;
  uniform vec4 joints[64];
  uniform vec4 waves[64];
  uniform vec4 life;
  uniform float clock;
  out vec2 uv;
  out vec2 local;
  out float posX;
  flat out vec3 mode;
  void main(){
    int k=int(bind.x);
    vec4 joint=joints[k], w=waves[k];
    vec2 p=geometry.xy;
    float t=bind.y;
    // Quadratic interpolation along the pivot-mid-tip chain.
    float bend=mix(mix(w.x,w.y,t),mix(w.y,w.z,t),t);
    float ripple=(bind.w==1.0)?0.17*sin(6.8*t-clock*1.25+float(k))*length(w.xyz):0.;
    float amp=t*(0.46+0.54*t)*bind.z;
    vec2 displacement=axis.xy*(bend+ripple)+vec2(axis.y,-axis.x)*w.w*.52;
    vec2 travel=joint.xy*bind.z+displacement*amp;
    float rib=(1.0-smoothstep(405.0,580.0,p.y));
    p.x+=clamp(p.x-800.,-225.,225.)*life.z*rib;
    p.y-=life.y*rib;
    p.y+=life.x;
    // Broad breeze shared at contacting translucent boundaries. Independent
    // damped tips ride on top and are pinned where their meshes meet.
    float field=(1.-smoothstep(180.,646.,p.x))*smoothstep(280.,495.,p.y);
    p.y+=life.w*field*5.1*sin(0.857*clock-.009*p.x+.004*p.y);
    p.x+=life.w*field*2.4*cos(.97*clock-.004*p.x+.006*p.y);
    p+=travel;
    gl_Position=vec4(((p-rect.xy)/rect.zw*2.-1.)*vec2(1.,-1.),0.,1.);
    uv=geometry.zw;local=axis.zw;mode=vec3(joint.zw,bind.w);posX=p.x;
  }`;
  const fragment='#version 300 es\n'+String.raw`
  precision highp float;
  uniform sampler2D sprite;
  uniform vec2 palette;
  uniform vec2 feather;
  in float posX;
  in vec2 uv;
  in vec2 local;
  flat in vec3 mode;
  out vec4 color;
  void main(){
    vec4 c=texture(sprite,uv);
    float alpha=mode.x;
    if(mode.z==2.){
      // An eyelid descends along the angled eye, passing underneath foreground bangs.
      float level=dot(local-vec2(.50),vec2(-.57,.83))+.5;
      float lip=mix(.205,.792,alpha);
      float sweep=1.-smoothstep(lip-.032,lip+.038,level);
      alpha=sweep*smoothstep(.025,.256,alpha);
      alpha=mix(alpha,1.,smoothstep(.78,1.,mode.x));
    }
    c.rgb*=mode.y*palette.x;
    if(mode.z==1.)c.rgb*=palette.y;
    color=c*(alpha*smoothstep(feather.x,feather.y,posX));
  }`;
  const starVert='#version 300 es\n'+String.raw`
    precision highp float;
    uniform vec4 halo;
    uniform vec4 star;
    out float power;
    out float crossness;
    float rnd(float x){return fract(sin(x*150.539+39.0)*4932.712);}
    void main(){
      if(halo.x>0.){
        gl_Position=vec4(.38,.02,0.,1.);
        gl_PointSize=halo.y;
        crossness=-1.;
        power=halo.x;
        return;
      }
      float n=float(gl_VertexID);
      float t=star.x;
      float q=fract(t/(star.w+5.*rnd(n+1.))+rnd(n+42.));
      vec2 uv=vec2(.035+.91*rnd(n+12.),.04+.92*rnd(n+9.));
      uv.x+=.025*sin(t*.47+n*1.37);
      uv.y+=.127*(.5-q);
      power=(1.-cos(6.283185*q))*.5*star.z*(.55+.45*rnd(n+4.));
      crossness=step(.61,rnd(n+3.3));
      gl_Position=vec4(uv*vec2(2.,-2.)+vec2(-1.,1.),0.,1.);
      gl_PointSize=max(2.,star.y*(.47+.77*rnd(n+.2)+crossness*.61));
    }`;
  const starFrag='#version 300 es\n'+String.raw`
    precision highp float;
    in float power;
    in float crossness;
    uniform vec3 tint;
    out vec4 color;
    void main(){
      vec2 p=abs(gl_PointCoord*2.-1.);
      float r=length(p);
      if(crossness<0.){
        float ring=power*(.26*exp(-95.*(r-.72)*(r-.72))+.74*exp(-2600.*(r-.72)*(r-.72)));
        color=vec4(tint*ring,ring);return;
      }
      float a=exp(-r*r*14.)*.97+.26*exp(-r*r*3.);
      a+=crossness*exp(-min(p.x,p.y)*19.)*(1.-smoothstep(.0,.96,r));
      a=min(a,1.)*power;
      color=vec4(tint*a,a);
    }`;
  const clamp=(v,a,b)=>Math.min(b,Math.max(v,a));
  function shaderProgram(gl,v,f){
    const p=gl.createProgram();
    try {
      for(const [type,source] of [[gl.VERTEX_SHADER,v],[gl.FRAGMENT_SHADER,f]]){
        const sh=gl.createShader(type);
        try {
          gl.shaderSource(sh,source);gl.compileShader(sh);
          if(!gl.getShaderParameter(sh,gl.COMPILE_STATUS))throw Error('Shader compile');
          gl.attachShader(p,sh);
        } finally { gl.deleteShader(sh); }
      }
      gl.linkProgram(p);
      if(!gl.getProgramParameter(p,gl.LINK_STATUS))throw Error('Shader link');
      return p;
    } catch(error){gl.deleteProgram(p);throw error;}
  }
  function geometry(rig){
    const points=[],tri=[];
    const [aw,ah]=rig.atlas;
    let behind=0,wingStart=0,wingEnd=0;
    for (let i=rig.parts.length-1;i>=0;--i){
      const p=rig.parts[i], start=points.length/12;
      if(p.id==='tail_navy')wingStart=tri.length;
      if(p.id==='crest')wingEnd=tri.length;
      if(p.id==='hair_sweep')behind=tri.length;
      const [nx,ny]=p.mesh,[ax,ay]=p.anchor,[tx,ty]=p.tip;
      const [x,y,w,h]=p.rect;
      const [u,v]=p.uv;
      const dx=tx-ax,dy=ty-ay,d=Math.max(1,Math.hypot(dx,dy));
      let type=p.driver==='ribbon'?1:p.driver==='lids'?2:0;
      for(let j=0;j<=ny;j++)for(let k=0;k<=nx;k++){
        const a=k/nx,b=j/ny,X=(x+w*a)*.5,Y=(y+h*b)*.5;
        const t=clamp(((X-ax)*dx+(Y-ay)*dy)/(d*d),0,1);
        points.push(X,Y,(u+w*a)/aw,(v+h*b)/ah,i,t,p.flex[j*(nx+1)+k]/255,type,-dy/d,dx/d,a,b);
        if(j&&k){
          const e=start+j*(nx+1)+k;
          tri.push(e-nx-2,e-1,e,e-nx-2,e,e-nx-1);
        }
      }
    }
    return {data:new Float32Array(points),index:new Uint32Array(tri),behind,wingStart,wingEnd};
  }
  class Stage{
    constructor(canvas,atlas,opts={}){
      this.canvas=canvas;this.rig=FireflyRig;this.url=atlas;
      this.m=new FireflyMotion(this.rig,opts.seed);
      this.settings=opts.settings;this.epoch=0;
      this.events=opts;this.frames=0;this.scheduled=0;this.visible=false;this.ready=false;
      this.slow=matchMedia('(prefers-reduced-motion: reduce)');
      this.onvis=()=>{this.resize();this.sync();};
      this.focused=document.hasFocus();
      this.focus=()=>{this.focused=document.hasFocus();this.sync()};
      window.addEventListener('focus',this.focus);
      window.addEventListener('blur',this.focus);
      this.lost=e=>{e.preventDefault();this.epoch++;this.release();this.sync();this.events.lost()};
      this.resume=()=>this.load(true);
      canvas.addEventListener('webglcontextlost',this.lost);canvas.addEventListener('webglcontextrestored',this.resume);
      this.slow.addEventListener('change',this.onvis);
      document.addEventListener('visibilitychange',this.onvis);
      this.watch=new ResizeObserver(()=>this.resize());this.watch.observe(canvas);
    }
    async load(restored=false){
      if(this.disposed)return;
      const epoch=++this.epoch;
      const plates=[];
      try {
        const gl=this.gl=this.canvas.getContext('webgl2',{alpha:true,premultipliedAlpha:true,antialias:false,
          depth:false,stencil:false,preserveDrawingBuffer:false,powerPreference:'low-power'});
        if(!gl){this.events.error('unavailable');return;}
        this.events.capacity(gl.getParameter(gl.MAX_TEXTURE_SIZE));
        if(this.rig.parts.length>64||gl.getParameter(gl.MAX_TEXTURE_SIZE)<Math.max(...this.rig.atlas))throw Error('显卡纹理或模型容量不足');
        for(const uri of [this.url,FireflyGlass.texture,FireflyGlass.wings.texture]){
          plates.push(await decodePlate(uri));
          if(this.epoch!==epoch)return;
        }
        const img=plates[0];
        if(img.width!==this.rig.atlas[0]||img.height!==this.rig.atlas[1])throw Error('纹理与绑定版本不符');
        const program=this.program=shaderProgram(gl,vertex,fragment);
        this.stars=shaderProgram(gl,starVert,starFrag);
        this.uniforms={};
        for(const k of ['joints','waves','rect','life','clock','palette','star','tint','halo','feather']){
          this.uniforms[k]=gl.getUniformLocation(['star','tint','halo'].includes(k)?this.stars:program,k);
        }
        const {data,index,behind,wingStart,wingEnd}=geometry(this.rig);
        this.wingStart=wingStart;this.wingEnd=wingEnd;
        this.behind=behind;
        this.count=index.length;
        this.vao=gl.createVertexArray();gl.bindVertexArray(this.vao);
        this.vbo=gl.createBuffer();gl.bindBuffer(gl.ARRAY_BUFFER,this.vbo);gl.bufferData(gl.ARRAY_BUFFER,data,gl.STATIC_DRAW);
        this.ibo=gl.createBuffer();gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,this.ibo);gl.bufferData(gl.ELEMENT_ARRAY_BUFFER,index,gl.STATIC_DRAW);
        for(let i=0;i<3;i++){gl.vertexAttribPointer(i,4,gl.FLOAT,false,48,16*i);gl.enableVertexAttribArray(i)}
        this.tex=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,this.tex);
        gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL,true);
        gl.pixelStorei(gl.UNPACK_COLORSPACE_CONVERSION_WEBGL,gl.NONE);
        gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,img);
        for(const op of [gl.TEXTURE_WRAP_S,gl.TEXTURE_WRAP_T])gl.texParameteri(gl.TEXTURE_2D,op,gl.CLAMP_TO_EDGE);
        gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR_MIPMAP_LINEAR);
        gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAG_FILTER,gl.LINEAR);
        gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAX_LEVEL,3);
        gl.generateMipmap(gl.TEXTURE_2D);
        this.hour=new FireflyHourglass(gl,shaderProgram);
        this.wings=new FireflyWings(gl,shaderProgram);
        this.hour.load(plates[1]);this.wings.load(plates[2]);
        gl.enable(gl.BLEND);gl.blendFunc(gl.ONE,gl.ONE_MINUS_SRC_ALPHA);gl.clearColor(0,0,0,0);
        if(gl.getError()!==gl.NO_ERROR)throw Error('纹理上传失败');
        this.ready=true;this.resize();this.sync();
        if(restored)this.events.restored();
      } catch {
        if(epoch===this.epoch){this.release();this.sync();this.events.error('failed');}
      } finally {for(const bitmap of plates)bitmap.close();}

    }
    resize(){
      if(document.hidden||this.disposed)return;
      const {canvas:c}=this;
      const d=Math.min(2.5,devicePixelRatio*(this.settings.mode==='gallery'?1:1.28));
      const w=this.events.width||Math.max(1,Math.round(c.clientWidth*d));
      const h=this.events.height||Math.max(1,Math.round(c.clientHeight*d));
      if(c.width!==w||c.height!==h){
        c.width=w;c.height=h;
        if(this.ready&&this.visible)this.render(0);
      }
    }
    set(settings,visible,dark){
      const prev=this.settings;
      const changed=prev.mode!==settings.mode || prev.fps!==settings.fps || prev.amount!==settings.amount || this.dark!==dark || this.visible!==visible;
      this.settings=settings;
      this.visible=!!visible&&this.settings.visible;
      this.dark=dark;
      this.canvas.style.opacity=String(this.settings.opacity/100);
      if(changed){this.resize();this.sync();}
    }
    sync(){
      if(this.scheduled)cancelAnimationFrame(this.scheduled);
      this.scheduled=0;this.last=null;this.next=0;
      if(this.ready)this.events.status(document.hidden||!this.visible?'paused':this.slow.matches||!this.settings.amount?'still':this.focused?'ready':'background');
      if(this.disposed||!this.ready||!this.visible||document.hidden||this.events.manual)return;
      this.render(0);
      // A covered desktop client may start before ever becoming foreground.
      // Paint its resting pose once, but don't run an animation loop.
      if(this.events.hold||this.slow.matches||!this.settings.amount)return;
      this.scheduled=requestAnimationFrame(this.step);
    }
    step=(now)=>{
      this.scheduled=0;
      if(!this.ready||!this.visible||document.hidden||this.disposed)return;
      const interval=1000/(this.focused?this.settings.fps:12);
      if(now+1.5>=this.next){
        this.render(this.last!==null?clamp((now-this.last)*.001,0,.1):0);
        this.last=now;
        // The first paint after a quiet tab must not be followed by a burst.
        this.next=(!this.next||now-this.next>interval*1.1?now:this.next)+interval;
      }
      this.scheduled=requestAnimationFrame(this.step);
    }
    render(dt,options={}){
      if(!this.ready||this.disposed)return;
      const gl=this.gl, u=this.uniforms, c=this.canvas,s=this.settings;
      const staticView=this.slow.matches||!s.amount;
      const m=this.m.tick(dt,s,{still:staticView,...options});
      const ratio=c.width/c.height;
      const seat=s.mode!=='focus'&&s.hourglass&&!options.view&&!options.modelOnly;
      const wings=s.mode!=='focus'&&!options.view&&!options.modelOnly;
      const portrait=false;
      let [x,y,w,h]=s.mode==='focus'?this.rig.focus:wings?FireflyGlass.views.wide:this.rig.view;
      if(ratio>w/h){x-=(h*ratio-w)*.5;w=h*ratio}else{y-=(w/ratio-h)*.5;h=w/ratio}
      if(options.view)[x,y,w,h]=options.view;
      gl.viewport(0,0,c.width,c.height);gl.clear(gl.COLOR_BUFFER_BIT);
      const view=[x,y,w,h],still=!!(options.still||staticView);
      if(!still && m.halo>.002){
        gl.bindVertexArray(null);gl.useProgram(this.stars);
        gl.uniform4f(u.halo,m.halo,c.height*(.63+.025*Math.sin(m.clock*2.1)+m.flash*.11),0,0);
        gl.uniform3f(u.tint,...(this.dark?[.71,1.,.97]:[.14,.71,.75]));
        gl.drawArrays(gl.POINTS,0,1);
        gl.uniform4f(u.halo,0,0,0,0);
      }
      if(seat){this.wings.draw(view,this,true,still);this.hour.draw(view,this,false,still,portrait)}
      gl.useProgram(this.program);gl.bindVertexArray(this.vao);
      gl.uniform2f(u.feather,-2000,-1800);
      gl.uniform4f(u.rect,x,y,w,h);
      gl.uniform4f(u.life,m.bob,m.rise*this.rig.breath.rise,m.rise*this.rig.breath.width,(options.still||staticView)?0:s.amount/100);
      gl.uniform1f(u.clock,m.clock);
      gl.uniform2f(u.palette,this.dark?1.:.988,this.dark?1.025:.955);
      gl.uniform4fv(u.joints,m.poses);gl.uniform4fv(u.waves,m.waves);
      if(wings){
        gl.drawElements(gl.TRIANGLES,this.wingStart,gl.UNSIGNED_INT,0);
        this.wings.draw(view,this,false,still);
        gl.useProgram(this.program);gl.bindVertexArray(this.vao);
        gl.drawElements(gl.TRIANGLES,this.behind-this.wingEnd,gl.UNSIGNED_INT,this.wingEnd*4);
        if(seat)this.hour.draw(view,this,true,still,portrait);
        gl.useProgram(this.program);gl.bindVertexArray(this.vao);
        gl.drawElements(gl.TRIANGLES,this.count-this.behind,gl.UNSIGNED_INT,this.behind*4);
      }else gl.drawElements(gl.TRIANGLES,this.count,gl.UNSIGNED_INT,0);
      if(s.particles&&!staticView&&!options.still&&s.mode!=='focus'){
        const a=s.mode==='gallery', b=this.dark, stars=this.rig.stars;
        gl.bindVertexArray(null);gl.useProgram(this.stars);
        gl.uniform4f(u.star,m.spark,c.height*(.021+.022*m.flash),Math.min(1,(b?.61:.55)*m.light),stars.period);
        gl.uniform3f(u.tint,...(b?[.68,.98,1.]:[.06,.68,.7]));
        gl.drawArrays(gl.POINTS,0,stars.count*2);
      }
      this.frames++; this.events.frame?.(this);
    }
    release(){
      this.ready=false;
      this.hour?.destroy();this.wings?.destroy();this.hour=this.wings=null;
      const g=this.gl;
      for(const [name,kind] of Object.entries({tex:'Texture',ibo:'Buffer',vbo:'Buffer',vao:'VertexArray',program:'Program',stars:'Program'})){
        if(this[name])g['delete'+kind](this[name]);
        this[name]=null;
      }
      this.uniforms=null;
    }
    destroy(){
      if(this.disposed)return;
      this.epoch++;
      this.release();
      window.removeEventListener('focus',this.focus);
      window.removeEventListener('blur',this.focus);
      this.disposed=true;this.visible=false;this.sync();this.watch.disconnect();
      this.slow.removeEventListener('change',this.onvis);
      document.removeEventListener('visibilitychange',this.onvis);
      this.canvas.removeEventListener('webglcontextlost',this.lost);
      this.canvas.removeEventListener('webglcontextrestored',this.resume);
      this.gl?.getExtension('WEBGL_lose_context')?.loseContext();
      this.gl=null;
    }
  }
  return Stage;
})();
