/* Registration to the supplied square artwork, independent UV mesh for each vane.
   No aspect fit is allowed to deform the original sweep. All dimensions in source px. */
const FireflyWings = (()=>{
 'use strict';
 const V='#version 300 es\n'+String.raw`
 precision highp float;
 layout(location=0) in vec4 source;
 layout(location=1) in vec4 binding;
 uniform vec4 box;
 uniform vec4 scale;
 uniform vec4 tempo;
 uniform float spread;
 uniform vec4 life;
 out vec2 uv;
 out vec2 paper;
 out float wave;
 void main(){
   vec2 p=source.xy;
   uv=source.zw;
   paper=p;
   float distanceAlong=binding.x,f=distanceAlong*distanceAlong*(2.15-1.15*distanceAlong);
   float lag=binding.y;
   float phase=tempo.w+6.283185307*life.x/tempo.x;
   float crest=sin(phase-lag+.175*sin(life.x*.47-.57*lag));
   float current=sin(.757*life.x-.008*p.x+.005*p.y);
   float echo=sin(1.53*phase-1.36*lag+1.4);
   vec2 delta=vec2(.65*cos(.87*phase-.73*lag)+.15*echo+.2*current,
                   .72*crest+.125*echo+.155*current);
   wave=.7*crest+.3*current;
   vec2 world=(p*scale.x+scale.yz)+delta*tempo.yz*f*life.y;
   world.y+=scale.w*life.z;
   world+=vec2(-10.,(p.y-360.)*.052)*f*spread*scale.w;
   gl_Position=vec4(((world-box.xy)/box.zw*2.-1.)*vec2(1.,-1.),0.,1.);
 }`;
 const F='#version 300 es\n'+String.raw`
 precision highp float;
 uniform sampler2D wings;
 ${FireflyLake.glsl}
 uniform vec4 life;
 uniform float plane;
 in vec2 uv;
 in vec2 paper;
 in float wave;
 out vec4 color;
 void main(){
   vec4 c=texture(wings,uv);
   if(plane<4.5){
     float t=life.x;
     float shine=.5+.5*cos(.024*paper.x-.013*paper.y+1.57*t+.67*wave);
     float glint=.5+.5*cos(.083*paper.x+.016*paper.y+1.06*t);
     float k=life.w*life.y;
     c.rgb*=1.+k*(.076*shine+.034*glint-.042+.043*wave);
     c*=.969+.030*wave*k;
   }
   // The bank contains a second, baked-in flower silhouette and a cut arc.
   // Keep only interior mist around the registered foot. Never mask a vane.
   if(plane>4.5){
     vec2 q=(paper-vec2(538.,750.))/vec2(178.,42.);
     float rim=smoothstep(.14,1.,length(q));
     float coverage=(1.-rim)*(1.-smoothstep(753.,778.,paper.y));
     color=mist(c,.52*coverage,.45+.55*rim);
     return;
   }
   if(plane>3.5)c*=1.-smoothstep(879.,902.,paper.y);
   c*=smoothstep(-8.,19.,paper.x);
   color=c;
 }`;
 class WingSet{
   constructor(gl,link){
    this.g=gl;this.d=FireflyGlass.wings;
    this.program=link(gl,V,F);
    this.loc={};
    for(let k of ['wings','box','scale','life','tempo','plane','spread','lake'])this.loc[k]=gl.getUniformLocation(this.program,k);
   }
   load(img){
    const g=this.g,a=this.d,[aw,ah]=a.resolution;
    if(img.width!==aw||img.height!==ah)throw Error('翼片图集与网格不匹配');
    const vertex=[],idx=[];
    this.range=[];
    for(const layer of a.layers){
      let start=vertex.length/8,first=idx.length;
      const [x,y,w,h]=layer.source,[u,v,uw,vh]=layer.atlas;
      const [nx,ny]=layer.mesh,[ax,ay]=layer.anchor,[tx,ty]=layer.tip,dx=tx-ax,dy=ty-ay;
      for(let j=0;j<=ny;j++)for(let i=0;i<=nx;i++){
        const r=i/nx,c=j/ny,X=x+r*w,Y=y+c*h;
        let f=((X-ax)*dx+(Y-ay)*dy)/(dx*dx+dy*dy);
        if(layer.name==='silk'){
          const along=Math.max(0,ax-X)/315,drop=Math.max(0,Y-ay);
          // Monotonic time along the curl, even where it doubles back.
          f=(.39*along+.61*drop/446)/(1+.00135*Math.max(0,drop-267));
        }
        f=Math.min(1,Math.max(0,f));
        const lag=f*(layer.name==='silk'?5.8:3.3)+.00081*(Y-ay);
        vertex.push(X,Y,(u+uw*r)/aw,(v+vh*c)/ah,f,lag,0,0);
        if(i&&j){
          const b=start+j*(nx+1)+i;
          idx.push(b-nx-2,b-1,b,b-nx-2,b,b-nx-1)
        }
      }
      this.range.push({first,count:idx.length-first});
    }
    this.vao=g.createVertexArray();g.bindVertexArray(this.vao);
    this.vbo=g.createBuffer();g.bindBuffer(g.ARRAY_BUFFER,this.vbo);g.bufferData(g.ARRAY_BUFFER,new Float32Array(vertex),g.STATIC_DRAW);
    this.ibo=g.createBuffer();g.bindBuffer(g.ELEMENT_ARRAY_BUFFER,this.ibo);g.bufferData(g.ELEMENT_ARRAY_BUFFER,new Uint32Array(idx),g.STATIC_DRAW);
    for(let i=0;i<2;i++){g.enableVertexAttribArray(i);g.vertexAttribPointer(i,4,g.FLOAT,false,32,i*16)}
    this.tex=g.createTexture();g.activeTexture(g.TEXTURE2);g.bindTexture(g.TEXTURE_2D,this.tex);
    g.pixelStorei(g.UNPACK_PREMULTIPLY_ALPHA_WEBGL,true);
    g.texImage2D(g.TEXTURE_2D,0,g.RGBA,g.RGBA,g.UNSIGNED_BYTE,img);
    for(let i of [g.TEXTURE_WRAP_S,g.TEXTURE_WRAP_T])g.texParameteri(g.TEXTURE_2D,i,g.CLAMP_TO_EDGE);
    g.texParameteri(g.TEXTURE_2D,g.TEXTURE_MIN_FILTER,g.LINEAR_MIPMAP_LINEAR);
    g.texParameteri(g.TEXTURE_2D,g.TEXTURE_MAG_FILTER,g.LINEAR);
    g.texParameteri(g.TEXTURE_2D,g.TEXTURE_MAX_LEVEL,3);g.generateMipmap(g.TEXTURE_2D);
    g.activeTexture(g.TEXTURE0);
   }
   draw(view,stage,bank,still){
     const u=this.loc,g=this.g,s=stage.settings,m=stage.m;
     const [k,x,y]=FireflyGlass.registration,[a,b,c]=this.d.origin,sc=k/a;
     g.useProgram(this.program);g.bindVertexArray(this.vao);g.uniform1i(u.wings,2);
     g.uniform4f(u.box,...view);g.uniform4f(u.scale,sc,x-b*sc,y-c*sc,bank?0:1);
     g.uniform1f(u.spread,still?0:m.response[5]*s.amount*.01);
     g.uniform4f(u.life,still?0:m.clock,still?0:Math.min(1.3,s.amount*.01*m.response[1]),m.bob,s.lights?m.light:0);
     // Skip the independent flowers (6). Both textures use premultiplied RGBA.
     if(bank)g.uniform3f(u.lake,...(stage.dark?FireflyLake.night:FireflyLake.dawn));
     for(const i of (bank?[5]:[0,1,2,3,4])){
       const p=this.d.layers[i],r=this.range[i];
       g.uniform4f(u.tempo,...p.dynamics);
       g.uniform1f(u.plane,i);g.drawElements(g.TRIANGLES,r.count,g.UNSIGNED_INT,r.first*4)
     }
   }
   destroy(){
     const g=this.g;if(!g)return;
     if(this.tex)g.deleteTexture(this.tex);
     if(this.ibo)g.deleteBuffer(this.ibo);
     if(this.vbo)g.deleteBuffer(this.vbo);
     if(this.vao)g.deleteVertexArray(this.vao);
     g.deleteProgram(this.program);this.g=null;
   }
 }
 return WingSet;
})();
