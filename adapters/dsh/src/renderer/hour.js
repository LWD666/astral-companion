/* Firefly Companion II | The stage has its own optics and time, locked to F294.
   Six registered alpha plates + a procedural band of tiny grains. No video. */
const FireflyHourglass = (()=> {
  'use strict';
  const V='#version 300 es\n'+String.raw`
  precision highp float;
  uniform vec4 viewBox;
  uniform vec4 paper;
  uniform vec4 region;
  uniform vec4 frame;
  uniform vec4 flow;
  uniform vec4 env;
  uniform highp int plane;
  out vec2 uv;
  out vec2 film;
  out float energy;
  float random(float k){return fract(sin(k*1.3514+.713)*4295.117);}
  void main(){
    int id=gl_VertexID;
    vec2 corner=vec2(float(id&1),float((id>>1)&1));
    vec2 src=paper.xy+paper.zw*corner;
    uv=region.xy+region.zw*corner;
    energy=1.;
    if(plane==6){
      float n=float(id)+41.,q=random(n);
      float z=fract(random(n+17.)+frame.w*(.51+.78*q)*flow.w);
      float d=(random(n+38.)-.5)*(46.+40.*sin(3.1416*z));
      src.y=92.+852.*z;
      src.x=flow.x+(flow.y-src.y)*flow.z+d+3.*sin(z*8.+n);
      gl_PointSize=max(1.5,env.w*(1.8+6.2*q*q));
      energy=.75*smoothstep(.02,.29,z)*(1.-smoothstep(.86,1.,z))*(.5+.46*q);
    }
    film=src;
    vec2 point=src*frame.x+frame.yz;
    float lift=(plane==0)?0.:(plane==4?.19:1.);
    point.y+=env.x*lift;
    gl_Position=vec4(((point-viewBox.xy)/viewBox.zw*2.-1.)*vec2(1.,-1.),0.,1.);
  }`;
  const F='#version 300 es\n'+String.raw`
  precision highp float;
  uniform sampler2D sheet;
  ${FireflyLake.glsl}
  uniform vec4 frame;
  uniform vec4 env;
  uniform vec4 wave;
  uniform vec4 clipX;
  uniform vec4 flow;
  uniform highp int plane;
  in vec2 uv;
  in vec2 film;
  in float energy;
  out vec4 color;
  float s(float x){return .5+.5*sin(x);}
  void main(){
    float tm=frame.w;
    float x=film.x,y=film.y;
    float gain=env.y,lamp=env.z;
    float t=tm*wave.x;
    float edge=smoothstep(clipX.x,clipX.y,x)*(1.-smoothstep(clipX.z,clipX.w,x));
    edge*=smoothstep(6.,159.,y)*(1.-smoothstep(1164.,1230.,y));
    vec4 c;
    if(plane==6){
      vec2 p=gl_PointCoord*2.-1.;p.x+=p.y*.18;
      float v=exp(-dot(p*p,vec2(6.,2.8)))*energy*gain;
      color=vec4(1.,.925,.71,1.)*v*edge;return;
    }
    vec2 tex=uv;
    if(plane==4) {
      tex.x+=gain*.00174*sin(.092*y+tm*wave.y+.34*sin(.016*x));
      tex.y+=gain*.00059*sin(.028*x-.68*tm*wave.y);
    } else if(plane==2){
      tex.x+=gain*.00132*sin(.015*y-t)*smoothstep(0.,320.,716.-y);
    } else if(plane==3){
      tex.y+=.00086*gain*sin(.027*x+.74*tm)*smoothstep(189.,403.,x);
    }
    c=texture(sheet,tex);
    if(plane==0){
      c*=wave.z*(.93+.07*lamp);
    }else if(plane==1){
      float d=abs(x-flow.x-(flow.y-y)*flow.z);
      float flash=s(.034*y-t*2.)*(1.-smoothstep(0.,93.,d));
      float bend=sin(.019*x+.021*y-t);
      c.rgb*=.96+lamp*(.035+.078*flash+.025*bend);
      // Only the reflected stem below the waterline, never the glass or its rim.
      if(y>1099.){
        float depth=smoothstep(1099.,1143.,y);
        float flank=smoothstep(25.,81.,abs(x-134.));
        c=mist(c,(1.-depth)*(1.-flank*smoothstep(1099.,1118.,y)),depth);
      }
    }else if(plane==2){
      float d=x-flow.x-(flow.y-y)*flow.z;
      float light=s(.027*y-t*2.+d*.42+.5*sin(.007*y-t));
      c*=(.66+.23*lamp)*(.935+.1*gain*light);
    }else if(plane==3){
      float z=.5+.5*cos(.029*x+.013*y+t);
      c*=.87+.12*lamp*z;
    }else if(plane==4){
      // Only water, in undistorted source coordinates. Leave the contact
      // glint at full strength, dye lowlights in premultiplied space.
      vec2 q=(film-vec2(198.,1100.))/vec2(413.,118.);
      float rim=smoothstep(.26,1.,length(q));
      c=mist(c,1.-rim,rim);
      c*=.83+gain*.095*cos(tm*wave.y+.011*x);
    }else if(plane==5){
      c*=lamp*(.51+.19*gain*sin(t+1.94));
    }
    color=c*edge;
  }`;
  class Hourglass {
    constructor(gl,program){
      this.gl=gl;this.data=FireflyGlass;this.shader=program(gl,V,F);
      this.ids={};
      for(const k of ['sheet','frame','env','paper','region','viewBox','wave','clipX','flow','plane','lake'])
        this.ids[k]=gl.getUniformLocation(this.shader,k);
    }
    load(img){
      const gl=this.gl,d=this.data;
      if(img.width!==d.resolution[0]||img.height!==d.resolution[1])throw Error('沙漏纹理与坐标不一致');
      this.texture=gl.createTexture();
      gl.activeTexture(gl.TEXTURE1);gl.bindTexture(gl.TEXTURE_2D,this.texture);
      gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL,true);
      gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,img);
      for(const op of [gl.TEXTURE_WRAP_S,gl.TEXTURE_WRAP_T])gl.texParameteri(gl.TEXTURE_2D,op,gl.CLAMP_TO_EDGE);
      gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR_MIPMAP_LINEAR);
      gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAG_FILTER,gl.LINEAR);
      gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAX_LEVEL,3);gl.generateMipmap(gl.TEXTURE_2D);
      gl.activeTexture(gl.TEXTURE0);
    }
    draw(view,stage,front,still,portrait){
      const gl=this.gl, u=this.ids, d=this.data, s=stage.settings, m=stage.m;
      const [x,y,w,h]=view,[k,ox,oy]=d.registration, tune=d.dynamics;
      const tau=Math.PI*2, a=still?0:s.amount/100, t=still?0:m.sand;
      const [aw,ah]=d.resolution;
      gl.useProgram(this.shader);gl.bindVertexArray(null);
      gl.uniform1i(u.sheet,1);
      gl.uniform4f(u.viewBox,...view);
      gl.uniform4f(u.frame,k,ox,oy,t);
      gl.uniform4f(u.flow,...tune.tip,tune.tilt,1/tune.sandPeriod);
      gl.uniform4f(u.env,m.bob,a,s.lights?Math.min(1.36,m.light):0.,stage.canvas.height/h);
      gl.uniform4f(u.wave,tau/tune.refractionPeriod,tau/tune.tidePeriod,(stage.dark?.94:.75)*(s.lights?1.:.41),0);
      gl.uniform3f(u.lake,...(stage.dark?FireflyLake.night:FireflyLake.dawn));
      gl.uniform4f(u.clipX,(x-ox)/k,(x-ox)/k+(portrait?92.:49.),(x+w-ox)/k-37.,(x+w-ox)/k);
      for(const index of (front?[2,6]:[0,1,5,3,4])){
        if(index===6&&(still||!s.lights||!s.particles))continue;
        if(index===5&&!s.lights)continue;
        gl.uniform1i(u.plane,index);
        if(index===6){gl.drawArrays(gl.POINTS,0,s.mode==='gallery'?75:39);continue;}
        const plate=d.parts[index], [a,b,c,e]=plate.atlas;
        gl.uniform4f(u.paper,...plate.rect);
        gl.uniform4f(u.region,a/aw,b/ah,c/aw,e/ah);
        gl.drawArrays(gl.TRIANGLE_STRIP,0,4);
      }
    }
    destroy(){
      if(this.gl){if(this.texture)this.gl.deleteTexture(this.texture);this.gl.deleteProgram(this.shader)}
      this.gl=null;
    }
  }
  return Hourglass;
})();
