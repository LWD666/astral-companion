/* 晴歌 · 吊环表演。坐标为 1024 × 1536 原画像素，时间均为绝对秒。
 * 顶点只接受骨骼和摆动链的变换，五官、手持物及环另有自己的约束。
 * 不依赖上一个时刻，切换姿势、跳帧、离线逐帧绘制走同一条路径。 */
(() => {
  'use strict';
  const W=1024, H=1536, {cos,sin,atan2,hypot,acos,min,max}=Math;
  const clamp=x=>max(0,min(1,x)), ease=x=>{x=clamp(x);return x*x*(3-2*x)};
  const modulo=(n,d)=>n-d*Math.floor(n/d);
  function track(t,keys) {
    for(let i=2;i<keys.length;i+=2) if(t<keys[i])
      return keys[i-1]+(keys[i+1]-keys[i-1])*ease((t-keys[i-2])/(keys[i]-keys[i-2]));
    return keys[keys.length-1];
  }
  // Rigid 2D bone specified by angle plus known old/new pivot. No shear or scale.
  function bone(a,from,to=from){
    const c=cos(a),s=sin(a);
    return [c,s,to[0]-c*from[0]+s*from[1],to[1]-s*from[0]-c*from[1]];
  }
  const move=([c,s,x,y],[u,v])=>[x+c*u-s*v,y+s*u+c*v];
  const length=(a,b)=>hypot(b[0]-a[0],b[1]-a[1]);
  const angle=(a,b)=>atan2(b[1]-a[1],b[0]-a[0]);
  // Solve the elbow on its original side of the shoulder-wrist line.
  function arm(s,e,w,S,T) {
    const a=length(s,e),b=length(e,w),phi=angle(S,T);
    const side=sin(angle(s,e)-angle(s,w))<0?-1:1;
    const d=max(Math.abs(a-b)+.1,min(a+b-.1,length(S,T)));
    const q=phi+side*acos(max(-1,min(1,(d*d+a*a-b*b)/(2*d*a))));
    const E=[S[0]+a*cos(q),S[1]+a*sin(q)];
    return [bone(q-angle(s,e),s,S),bone(angle(E,T)-angle(e,w),e,E)];
  }
  const vert=`#version 300 es
    precision highp float;
    layout(location=0) in vec2 p;
    out vec2 uv;
    uniform vec4 b[11];
    uniform vec4 motion;
    uniform float clockT;
    uniform bool singing, rear;
    vec2 applyBone(vec4 a,vec2 v) {
      return vec2(a.x*v.x-a.y*v.y,a.y*v.x+a.x*v.y)+a.zw;
    }
    float ramp(float a,float c,float x){return smoothstep(a,c,x);}
    float fall(float a,float c,float x){return 1.-ramp(a,c,x);}
    float strip(vec2 a,vec2 c,float full,float outer) {
      vec2 r=p-a,d=c-a;
      return fall(full,outer,length(r-d*clamp(dot(r,d)/dot(d,d),0.,1.)));
    }
    void main(){
      vec2 size=vec2(1024,1536);
      uv=p/size;
      float x=p.x,y=p.y,t=clockT,strength=motion.x;
      vec2 v=p;
      if(!rear){
        // Pelvis is on the seat. The rigid halo floats above the head joint.
        float rho=length((p-vec2(489.,527.))/vec2(447.,472.));
        float inside=fall(.883,.965,rho);
        float face=fall(424.,501.,y)*ramp(301.,412.,x);
        vec2 bust=applyBone(b[1],p);
        vec2 head=applyBone(b[2],p);
        vec2 body=mix(p,bust,fall(596.,786.,y));
        body=mix(body,head,face);
        body=mix(body,applyBone(b[3],p),fall(188.,199.,y));
        // Hair chain. A narrow low bow follows the tail base. Tips have
        // separate damping and phase from the shoulder and ribbon knot.
        float hair=fall(298.,415.,x)*ramp(394.,500.,y)*fall(715.,803.,y);
        float u=clamp((450.-x)/355.,0.,1.);
        float wave=sin(2.45*t-2.4*u)+.35*sin(4.19*t-.009*y-3.6*u);
        vec2 locks=mix(bust,head,.26);
        locks+=strength*vec2(7.*sin(2.45*t-1.9*u+.006*y),22.*wave)*u;
        body=mix(body,locks,hair);
        float feathers=ramp(666.,781.,x)*ramp(232.,291.,y)*fall(425.,505.,y);
        body+=strength*feathers*vec2(2.8*sin(2.9*t),5.5*sin(3.4*t-.014*x));
        // Hand on the left follows the cheek or the microphone grip.
        vec2 handL=applyBone(b[6],p);
        vec2 upperL=applyBone(b[4],p), lowerL=applyBone(b[5],p);
        vec2 a=singing?vec2(520,514):vec2(515,495);
        vec2 e=singing?vec2(440,658):vec2(390,656);
        vec2 w=singing?vec2(427,567):vec2(443,476);
        float upper=strip(a,e,18.,91.),lower=strip(e,w,18.,83.);
        body=mix(body,upperL,upper*ramp(457.,530.,y));
        body=mix(body,lowerL,lower*ramp(431.,502.,y));
        float prop=singing?strip(vec2(419,553),vec2(490,438),44.,86.)
                          :strip(vec2(443,470),vec2(452,393),42.,83.);
        if(singing){
          prop=max(prop,strip(vec2(364,438),vec2(536,475),16.,46.));
          prop*=max(ramp(403.,445.,y),fall(463.,512.,x));
        }
        body=mix(body,handL,prop);
        // Right hand stays on the ring in quiet poses. In the vocal take the
        // hoop behind the palm is rendered first, independently of this pass.
        vec2 r=singing?vec2(775,687):vec2(790,705);
        vec2 z=singing?vec2(845,569):vec2(895,545);
        // On the extended arm, use the bisector of the inside elbow instead
        // of overlapping capsule ends. This keeps the crook from folding.
        float upperR=singing?ramp(626.,747.,x-.38*max(y-650.,0.))*ramp(459.,555.,y)
                            :strip(vec2(720,502),r,24.,62.)*ramp(686.,756.,x);
        float foreR=singing?ramp(745.,806.,x)*ramp(496.,627.,y)
                           :strip(r,z,29.,56.)*ramp(741.,795.,x);
        body=mix(body,applyBone(b[7],p),upperR);
        body=mix(body,applyBone(b[8],p),foreR);
        float palm=singing?ramp(809.,867.,x+.59*(564.-y))*ramp(795.,832.,x)*ramp(427.,482.,y)
                          :ramp(805.,855.,x)*ramp(394.,460.,y)*fall(583.,629.,y);
        body=mix(body,applyBone(b[9],p),palm);
        if(singing) inside=max(inside,ramp(716.,787.,x)*ramp(414.,467.,y)*fall(621.,649.,y));
        v=mix(v,body,inside*fall(759.,808.,y));
        // Lower legs swing about the bent knees, with a delayed ankle roll.
        float leg=fall(351.,419.,x)*ramp(900.,1116.,y);
        v=mix(v,applyBone(b[10],p),leg);
        float heel=ramp(1254.,1410.,y)*fall(247.,317.,x);
        v+=heel*vec2(-(y-1335.),x-138.)*motion.z;
        // Two free fabric chains, pinned at the seat and driven by gusts.
        float hem=ramp(427.,513.,x)*ramp(904.,1040.,y);
        float k=clamp((y-924.)/495.+(x-700.)*.00035,0.,1.);
        float phase=2.55*t-4.3*k-.009*x;
        float train=ramp(755.,904.,x)*ramp(846.,949.,y)*fall(1046.,1222.,y);
        v+=strength*hem*k*vec2(25.*sin(phase)+9.*sin(1.68*phase+.018*y),14.*cos(phase+.3));
        v+=strength*train*vec2(5.*cos(3.*t+.019*y),15.*sin(3.1*t-.009*x+.011*y));
        // Sung vowels: the jaw follows the lower lip only.
        if(singing) v+=motion.y*vec2(.46,.888)*fall(15.,43.,length(p-vec2(562,411)));
      }
      v=applyBone(b[0],v);
      gl_Position=vec4(v/size*vec2(2.,-2.)+vec2(-1.,1.),0.,1.);
    }`;
  const frag=`#version 300 es
    precision highp float;
    in vec2 uv; out vec4 color;
    uniform sampler2D portrait,details;
    uniform bool rear,singing,idle;
    uniform vec4 motion;
    const vec2 dims=vec2(1024,1536);
    float smoothMask(vec2 p, vec2 center, vec2 radius) {
      vec2 d=p-center;
      vec2 local=vec2(.87*d.x-.493*d.y,.493*d.x+.87*d.y);
      return 1.-smoothstep(.81,1.,length(local/radius));
    }
    void main() {
      if(rear){ color=texture(details,uv);return; }
      vec2 p=uv*dims;
      color=texture(portrait,uv);
      if(motion.w>.001 && p.y>298. && p.y<404. && p.x>469. && p.x<621.) {
        bool left=p.x<536.;
        vec2 center=left?vec2(505,374):vec2(573,334);
        vec2 d=p-center;
        float w=smoothMask(p,center,left?vec2(25,20):vec2(34,21));
        if(idle) w*=1.-smoothstep(6.,10.,d.y+.5*d.x);
        // Lower the upper lid over the iris before the last lashes meet.
        float line=d.y+.52*d.x;
        float curtain=1.-smoothstep(-3.5,3.5,line+19.-motion.w*43.);
        vec2 q=p+vec2(0.,(idle?4.:.5)+(1.-motion.w)*10.);
        color=mix(color,texture(details,q/dims),w*curtain*smoothstep(.0,.34,motion.w));
      }
      if(singing && p.y>371. && p.y<435. && p.x>524. && p.x<607.){
        // Compress the sung vowel on its own oblique axis. The closed smile
        // is taken from the same character's listening portrait.
        vec2 d=p-vec2(561.5,401);
        float a=smoothMask(p,vec2(562,402),vec2(30,23));
        float shut=clamp(-motion.y/4.5,0.,1.);
        vec2 q=p+vec2(.46,.888)*dot(d,vec2(.46,.888))*(shut*.87);
        color=mix(color,texture(portrait,q/dims),a);
        color=mix(color,texture(details,uv),a*smoothstep(.62,.99,shut));
      }
    }`;

  function stage(){
    const c=document.createElement('canvas'); c.width=W;c.height=H;
    return c.getContext('2d');
  }
  function prepare(src,song,faces) {
    const back=stage(),front=stage();
    front.drawImage(src,0,0,W,H);
    if(faces?.listen){
      back.drawImage(faces.listen,466,292,160,155,466,292,160,155);
    }else {
      // The standalone three-argument call also works without other cels.
      back.drawImage(src,466,292,160,155,466,292,160,155);
      for(const [x,y,w] of [[506,374,22],[574,334,28],[562,402,24]]){
        back.save();back.translate(x,y);back.rotate(-.505);
        const shade=back.createLinearGradient(0,-18,0,19);
        shade.addColorStop(0,'#ffd3cb');shade.addColorStop(1,'#ffe8e0');
        back.fillStyle=shade;back.beginPath();back.ellipse(0,0,w+5,20,0,0,Math.PI*2);back.fill();
        back.strokeStyle=y===402?'#aa574e':'#4d182a';back.lineWidth=y===402?1.7:4.8;
        back.beginPath();back.moveTo(-w*.8,1);back.quadraticCurveTo(0,y===402?6:15,w*.8,2);back.stroke();
        back.restore();
      }
    }
    if(song) {
      // Remove only the exposed segments of the original hoop from the
      // foreground. The thumb and fingers never stretch the rigid hoop.
      front.save();front.globalCompositeOperation='destination-out';
      front.fill(new Path2D('M871 407H966V536L948 532 Q921 526 903 516 Q903 509 918 504 Q936 499 935 488 Q935 481 917 488 L871 499Z M880 589L921 569Q943 565 958 558 L981 556V652H870Z'));
      front.restore();
      // Reconstruct the short occluded arc from neighboring sections of the
      // same polished rim. Keep the centreline tangent fixed at both joins.
      back.drawImage(src,866,400,97,79,866,400,97,79);
      back.drawImage(src,880,575,87,87,880,575,87,87);
      for(let y=479;y<575;y++){
        const s=(y-479)/96,mid=934+2.35*Math.sin(s*Math.PI)-.4*s;
        back.globalAlpha=1;back.drawImage(src,911,478,47,1,mid-23,y,47,1);
        back.globalAlpha=s;back.drawImage(src,910,575,47,1,mid-23,y,47,1);
      }
      back.globalAlpha=1;
    }
    return [front.canvas,back.canvas];
  }

  function pose(t,a,song,idle){
    const f=song?1:.54,beat=modulo(t,4.6);
    const lift=track(beat,[0,.04,.35,-.28,1.04,1,1.55,.61,2.06,.81,2.74,-.56,3.06,-.48,3.86,.43,4.6,.04]);
    const phrase=track(beat,[0,.58,.12,.95,.32,.23,.65,1,.93,.72,1.21,1,1.48,.11,1.7,.54,1.81,.12,2.06,.97,2.49,.86,2.77,0,3.,0,3.34,.9,3.56,.54,3.92,1,4.22,.23,4.6,.58]);
    const inhale=a*(.84*sin(1.74*t-.27)+.16*sin(3.48*t-1.54));
    const sway=a*(.0065*sin(1.35*t-.35)+.002*sin(2.35*t));
    const ring=bone(sway,[489,53],[489+3.4*a*sin(1.1*t),53+3.8*a*sin(1.62*t)]);
    const roll=a*f*(.031*sin(2.14*t-.43)+.011*sin(3.89*t));
    const torso=bone(roll,[568,752],[568,752-5.8*inhale]);
    const neck=[592,452],n=move(torso,neck);
    const nod=a*f*(.043*sin(2.5*t+.8)+(song?.033*lift:.016*sin(1.14*t)));
    const head=bone(nod+roll,neck,[n[0],n[1]-2.1*a*sin(2.15*t)]);
    const haloP=move(head,[571,157]);
    const halo=bone(nod*.75+roll+.026*a*sin(2.23*t-.7),[571,157],
                    [haloP[0]+2.8*a*sin(2.34*t-.75),haloP[1]+4.*a*sin(2.54*t-1.14)]);
    const left=song?[520,514]:[515,495],leftE=song?[440,658]:[390,656],leftW=song?[427,567]:[443,476];
    const anchor=song?[501,431]:[454,408],pin=move(head,anchor);
    const micA=nod+roll+a*(song?.032*sin(3.24*t-.3):.012*sin(1.63*t));
    const gap=song?a*((1-phrase)*3.6+1.1*sin(3.7*t)):0;
    const mic=bone(micA,anchor,[pin[0]-gap,pin[1]+gap*.5]);
    const L=arm(left,leftE,leftW,move(torso,left),move(mic,leftW));
    const right=[720,502],rightE=song?[775,687]:[790,705],rightW=song?[845,569]:[895,545];
    const target=song?[845-a*(7+4.5*lift),569-a*(26.*lift+5.*sin(4.1*t))]:rightW;
    const R=arm(right,rightE,rightW,move(torso,right),target);
    const offer=bone(song?a*(-.17*lift+.052*sin(4.3*t-.9)):0,rightW,target);
    const calf=bone(f*a*(.045*sin(1.75*t-.25)-.012*sin(3.5*t)),[284,927]);
    let blink=0;
    if(song||idle) {
      const local=modulo(t,9.42);
      for(const c of song?[.88,3.56,6.92]:[1.49,4.78,5.07,8.75]){
        const d=local-c;
        blink=max(blink,ease((d+.096)/.087)*(1-ease((d-.028)/.126)));
      }
    }
    return {bones:[ring,torso,head,halo,L[0],L[1],mic,R[0],R[1],offer,calf].flat(),
      motion:[a*(song?1:.84),a*(-4.5+phrase*7.1),.038*f*a*sin(1.75*t-1.1),blink*ease(a*3.2)]};
  }

  function create(canvas,src,key,faces){
    const song=key==='song2',idle=key==='idle';
    const gl=canvas.getContext('webgl2',{alpha:true,antialias:false,premultipliedAlpha:true,
      preserveDrawingBuffer:true,depth:false,stencil:false});
    if(!gl){
      const c=canvas.getContext('2d');
      return {mode:'still',draw(){c.clearRect(0,0,canvas.width,canvas.height);c.drawImage(src,0,0,canvas.width,canvas.height)},destroy(){}};
    }
    let dead=false,program,buf,idx,vao,textures,loc,count;
    function init(){
      program=gl.createProgram();
      for(const [type,body] of [[gl.VERTEX_SHADER,vert],[gl.FRAGMENT_SHADER,frag]]) {
        const shader=gl.createShader(type);
        gl.shaderSource(shader,body);gl.compileShader(shader);
        if(!gl.getShaderParameter(shader,gl.COMPILE_STATUS))throw new Error('Hoop '+gl.getShaderInfoLog(shader));
        gl.attachShader(program,shader);gl.deleteShader(shader);
      }
      gl.linkProgram(program);
      if(!gl.getProgramParameter(program,gl.LINK_STATUS))throw new Error('Hoop '+gl.getProgramInfoLog(program));
      gl.useProgram(program);
      loc={};
      for(const name of ['b[0]','clockT','motion','singing','idle','portrait','details','rear'])
        loc[name]=gl.getUniformLocation(program,name);
      gl.uniform1i(loc.singing,+song);gl.uniform1i(loc.idle,+idle);
      gl.uniform1i(loc.portrait,0);gl.uniform1i(loc.details,1);
      vao=gl.createVertexArray();gl.bindVertexArray(vao);
      const v=[842,390,980,390,842,673,980,673],indices=[];
      const nx=128,ny=192;
      for(let y=0;y<=ny;y++)for(let x=0;x<=nx;x++) {
        const i=4+y*(nx+1)+x,j=i+nx+1;v.push(x*W/nx,y*H/ny);
        if(x<nx&&y<ny)indices.push(i,j,i+1,i+1,j,j+1);
      }
      buf=gl.createBuffer();gl.bindBuffer(gl.ARRAY_BUFFER,buf);
      gl.bufferData(gl.ARRAY_BUFFER,new Float32Array(v),gl.STATIC_DRAW);
      gl.enableVertexAttribArray(0);gl.vertexAttribPointer(0,2,gl.FLOAT,false,0,0);
      idx=gl.createBuffer();gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,idx);
      gl.bufferData(gl.ELEMENT_ARRAY_BUFFER,new Uint16Array(indices),gl.STATIC_DRAW);
      count=indices.length;
      gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL,true);
      gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL,false);
      textures=prepare(src,song,faces).map((img,i)=>{
        const tex=gl.createTexture();gl.activeTexture(gl.TEXTURE0+i);gl.bindTexture(gl.TEXTURE_2D,tex);
        gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE);
        gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE);
        gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR_MIPMAP_LINEAR);
        gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAG_FILTER,gl.LINEAR);
        gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,img);
        gl.generateMipmap(gl.TEXTURE_2D);
        img.width=img.height=1;
        return tex;
      });
      gl.clearColor(0,0,0,0);gl.enable(gl.BLEND);gl.blendFunc(gl.ONE,gl.ONE_MINUS_SRC_ALPHA);
    }
    function draw(t,amount=1){
      if(dead||gl.isContextLost())return;
      const state=pose(t,clamp(amount),song,idle);
      gl.useProgram(program);gl.bindVertexArray(vao);
      gl.viewport(0,0,canvas.width,canvas.height);gl.clear(gl.COLOR_BUFFER_BIT);
      gl.uniform4fv(loc['b[0]'],state.bones);gl.uniform4fv(loc.motion,state.motion);
      gl.uniform1f(loc.clockT,t);
      if(song){ gl.uniform1i(loc.rear,1);gl.drawArrays(gl.TRIANGLE_STRIP,0,4); }
      gl.uniform1i(loc.rear,0);gl.drawElements(gl.TRIANGLES,count,gl.UNSIGNED_SHORT,0);
    }
    const lost=e=>e.preventDefault();
    function destroy(){
      if(dead)return; dead=true;
      canvas.removeEventListener('webglcontextlost',lost);
      canvas.removeEventListener('webglcontextrestored',init);
      for(const tex of textures)gl.deleteTexture(tex);
      gl.deleteBuffer(buf);gl.deleteBuffer(idx);gl.deleteVertexArray(vao);gl.deleteProgram(program);
    }
    init();
    canvas.addEventListener('webglcontextlost',lost);
    canvas.addEventListener('webglcontextrestored',init);
    return {draw,destroy,mode:'webgl2'};
  }
  globalThis.SummerHoop={create};
})();
