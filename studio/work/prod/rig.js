/* Summer live. 1536x1024 paper space, x right y down. The arm and the stage
   are different draw calls. All coordinates belong to the approved V2 plate. */
globalThis.SummerRig=(()=>{
const W=1536,H=1024, smooth=(a,b,x)=>{x=Math.max(0,Math.min(1,(x-a)/(b-a)));return x*x*(3-2*x)}
const vs=`#version 300 es
precision highp float;
layout(location=0) in vec2 pos;
uniform float t,amt,contact,kick;
uniform vec2 tip,look;
uniform highp int layer;
out vec2 orig;
vec2 rot(vec2 v,float a){float c=cos(a),s=sin(a);return mat2(c,s,-s,c)*v;}
float band(float x,float a,float b,float c,float d){return smoothstep(a,b,x)*(1.-smoothstep(c,d,x));}
void main(){
 vec2 P=pos,p=P;
 float x=P.x,y=P.y;
 orig=P;
 float b=sin(t*2.41)+.21*sin(t*4.82-.7);
 float drift=sin(t*1.78);
 float head=band(x,696.,897.,1240.,1390.)*(1.-smoothstep(308.,419.,y));
 float trunk=band(x,679.,885.,1210.,1410.)*(1.-smoothstep(341.,586.,y));
 float frontLock=band(x,818.,880.,951.,960.)*band(y,238.,276.,339.,412.);
 vec2 breath=vec2(2.65*drift, -5.6*b-3.*kick)*amt;
 float tilt=(.020*drift+.019*look.x+.064*kick)*amt;
 vec2 neck=vec2(992.,333.);
 vec2 face=rot(P-neck,tilt)-(P-neck)+vec2(look.x*5.+2.5*sin(t*2.21),look.y*3.-3.*drift-4.*kick)*amt;
 vec2 hover=vec2(2.0*cos(1.2*t),6.1*sin(1.68*t-.3))*amt*(1.-contact);
 p+=trunk*breath+max(head,frontLock)*face;
 // Hair. Delayed bending and twist from elastic at x=682 out to the tips.
 float lock=clamp((697.-x)/415.,0.,1.);
 float tail=(1.-smoothstep(685.,845.,x))*(1.-smoothstep(275.,352.,y));
 p+=tail*(breath+face*.48+vec2(3.*sin(2.5*t-.008*x),-6.*b)*amt);
 p+=amt*tail*pow(lock,1.4)*vec2(10.*sin(2.22*t-2.*lock)+5.*sin(t*4.8+.018*y),20.*sin(t*2.45-3.2*lock)+6.*cos(.026*x-.021*y+t*3.2)-18.*kick);
 float feather=smoothstep(1094.,1324.,x)*(1.-smoothstep(231.,320.,y));
 p+=feather*amt*vec2(4.*sin(t*2.1-.014*x),11.*sin(t*3.3-.016*x)+sin(t*4.9+y*.06)*2.-11.*kick);
 // independent left ribbon, train and long chiffon tails
 float left=(1.-smoothstep(119.,445.,x))*band(y,437.,510.,636.,743.);
 float right=smoothstep(1070.,1475.,x)*smoothstep(600.,704.,y);
 float hem=band(x,254.,396.,782.,907.)*smoothstep(811.,984.,y);
 p+=amt*left*vec2(8.*cos(2.7*t+.014*y),14.*sin(2.3*t+.014*x)-7.*kick);
 p+=amt*right*vec2(8.*sin(t*2.2+.024*y),22.*sin(2.72*t-.011*x)+6.*sin(4.71*t-.026*x)-14.*kick);
 p+=amt*hem*vec2(10.*sin(t*2.32+.018*x),8.*cos(t*3.12+.022*x));
 p+=amt*(1.-smoothstep(200.,452.,x))*smoothstep(630.,875.,y)*vec2(5.*sin(1.82*t),-6.*sin(1.7*t-.4));
 if(layer==2){
   p=vec2(982.,45.)+rot(P-vec2(982.,45.),tilt+.034*sin(1.6*t)*amt)+.72*face+.5*breath+vec2(0.,6.*sin(2.62*t-1.)*amt);
   p.y=7.+p.y;
 }else{
  // Three rigid links. Solve from the contact point back towards the shoulder.
  vec2 F=vec2(1060.,623.),U=vec2(1244.,516.),E=vec2(1323.,418.);
  vec2 aim=tip+vec2(8.*sin(2.03*t),8.*cos(t*2.25))*amt*(1.-contact);
  vec2 lift=(F-aim)/vec2(142.,195.);
  float wrist=clamp(.422*lift.y+.183*lift.x,-.25,.65);
  float forearm=clamp(.45*lift.y+.145*lift.x,-.28,.74);
  vec2 u=aim+rot(U-F,wrist);
  vec2 e=u+rot(E-U,forearm);
  // Preserve upper-arm volume when the wrist swings high in camera space.
  vec2 elbowLift=vec2(-16.,41.)*smoothstep(.35,1.,lift.y);
  e+=elbowLift;
  vec2 s=vec2(1153.,330.);
  vec2 a=E-s,bn=e-(s+breath);
  float uangle=atan(bn.y,bn.x)-atan(a.y,a.x);
  vec2 axis=normalize(a);
  // Projected length changes, cross-section does not.
  vec2 upper=s+breath+rot(P-s+axis*dot(P-s,axis)*(length(bn)/length(a)-1.),uangle);
  vec2 lower=e+rot(P-E,forearm)-elbowLift*smoothstep(0.,1.,dot(P-E,U-E)/dot(U-E,U-E));
  vec2 hand=u+rot(P-U,wrist);
  if(layer==1){
    float w=smoothstep(-19.,18.,dot(P-U,normalize(F-U)));
    vec2 arm=mix(lower,hand,w);
    p=mix(upper,arm,smoothstep(378.,435.,y+.28*(1290.-x)));
    if(x<1200.) p=hand;
  } else {
    float sleeve=smoothstep(1142.,1242.,x)*smoothstep(282.,327.,y)*(1.-smoothstep(523.,577.,y));
    vec2 arm=mix(upper,lower,smoothstep(378.,435.,y+.28*(1290.-x)));
    p=mix(p,arm,sleeve);
  }
 }
 p+=hover;
 if(p.y<21.)p.y=1.+max(.12,(p.y+17.)/37.)*19.;
 gl_Position=vec4(p.x/768.-1.,1.-p.y/512.,0.,1.);
}`;
const fs=`#version 300 es
precision highp float;
in vec2 orig;
uniform sampler2D tex;
uniform vec4 rect;
uniform highp int layer;
uniform float blink,t,kick;
uniform vec2 look;
out vec4 outColor;
vec4 sampleAt(vec2 p){return texture(tex,(p-rect.xy)/rect.zw);}
void eye(inout vec4 c,vec2 cp,vec2 axis,vec2 size,float side){
 vec2 D=orig-cp;
 vec2 perp=vec2(-axis.y,axis.x);
 float x=dot(D,axis)/size.x, y=dot(D,perp)/size.y;
 float y0=.12+.35*x*x;
 float lid=1.-smoothstep(.84,1.04,abs(x));
 float h=sqrt(max(0.,1.-x*x));
 if(abs(x)>1.045||abs(y-y0)>1.53)return;
 vec2 irisShift=look*vec2(1.35,1.12)*(1.-smoothstep(.28,.67,length(vec2(x,y))));
 vec4 opened=sampleAt(orig-irisShift);
 if(blink<.001){c=opened;return;}
 float upper=-1.18*h-.02-.09*side*x;
 float bottom=.91*h+.04;
 float lowerLid=mix(upper,bottom*.78,blink);
 float fill=lid*smoothstep(upper-.22,upper+.025,y)*(1.-smoothstep(bottom-.03,bottom+.18,y))*smoothstep(.0,.48,blink);
 vec3 flesh=mix(vec3(.955,.690,.692),vec3(1.,.867,.808),clamp((y+.9)*.48,0.,1.));
 c=mix(opened,vec4(flesh,1.),fill);
 if(y>lowerLid&&y<bottom&&blink<.98)c=mix(c,opened,lid);
 float line=(1.-smoothstep(.068,.226,abs(y-lowerLid)))*lid*smoothstep(0.,.21,blink);
 c=mix(c,vec4(.27,.075,.14,1.),line);
}
void main(){
 vec4 c=sampleAt(orig);
 if(layer==0){
  if(orig.y<287.&&orig.x>918.&&orig.x<1054.){
   eye(c,vec2(1016.,216.5),vec2(.946,-.325),vec2(29.4,13.6),1.);
   eye(c,vec2(945.,263.),vec2(.921,-.39),vec2(17.,9.2),-1.);
   float glint=exp(-pow(abs(orig.x-947.+(orig.y-283.)*.51-62.*sin(t*1.1)),2.)*.021);
   vec2 d=(orig-vec2(989.,263.))/vec2(65.,19.);d.y+=1.03*d.x;
   c.rgb+=c.a*vec3(.19,.11,.14)*glint*(1.-smoothstep(.62,1.,length(d)));
  }
  if(orig.x>985.&&orig.x<1029.&&orig.y>270.&&orig.y<302.){
   vec2 v=orig-vec2(1006.,287.);
   c=sampleAt(orig+vec2(0.,kick*1.35*smoothstep(4.,13.,abs(v.x))*(1.-smoothstep(9.,19.,length(v)))));
  }
 }
 if(layer==2)c.rgb+=.18*c.a*pow(max(0.,cos(.053*orig.x-3.*t)),12.);
 outColor=c;
}`;
function papers(source){
 const pages=[];
 function paper(x,y,w,h){
  const c=document.createElement('canvas');c.width=w;c.height=h;
  const g=c.getContext('2d');g.translate(-x,-y);pages.push({tex:c,r:[x,y,w,h]});return g;
 }
 const body=paper(0,0,W,H);body.drawImage(source,0,0);
 const arm=paper(1020,365,382,287);
 // Only the finger crossing the body needs hand-traced edges. The remaining
 // boundary lies in free alpha. The elbow seam uses a shared bone.
 let cut=new Path2D('M1271 415 L1391 414 L1393 603 L1166 617 L1112 614 L1080 629 L1062 624 L1058.5 623 Q1057.5 618.5 1066 605 Q1083 579 1103 546 L1140 511 L1140 500 Q1134 495 1129 479 L1108 458 L1090 466 Q1083 491 1065 495.4 Q1054 497 1058 489 L1071 453 L1088 442 L1103 429 Q1111 423 1122 435 L1138 452 Q1154 468 1167 465 Q1178 461 1189 478 L1207 486 L1242 478 Z');
 arm.save();arm.clip(cut);arm.drawImage(source,0,0);arm.restore();
 body.save();body.clip(new Path2D('M1255 420L1401 420 L1400 608 L1128 610 L1076 626 L1062 626 L1057 622 L1064 604 L1100 543 L1137 508 L1127 478 L1108 460 L1092 468 Q1081 493 1064 496 L1056 496 L1056 486 L1069 451 L1102 425 Q1113 417 1146 456 L1184 464 Z'));body.clearRect(1000,350,500,330);
 // Garment and skin behind the signing hand; covered at bind pose.
 function fill(d,a,b,x,y,X,Y,stroke){
  const grad=body.createLinearGradient(x,y,X,Y);grad.addColorStop(0,a);grad.addColorStop(1,b);
  body.fillStyle=grad;const path=new Path2D(d);body.fill(path);
  if(stroke){body.lineWidth=1.8;body.strokeStyle=stroke;body.stroke(path)}
 }
 fill('M1047 398L1162 403Q1148 448 1122 474L1117 501L1055 522Z','#fac4c0','#d38f97',1092,480,1140,448,'#743048');
 fill('M1030 384L1100 403Q1126 439 1123 477Q1097 463 1080 473L1039 466Z','#b5a6da','#8177b4',1077,435,1123,469,'#4d3d76');
 fill('M1004 466Q1107 475 1123 502Q1116 528 1083 550L1047 530Z','#f6c1be','#ce8c93',1054,490,1120,488,'#74404a');
 fill('M1025 479 Q1097 492 1095 538 L1082 559 Q1092 506 1025 486Z','#c6b9e0','#7a6cb6',1060,483,1094,515,'#59495b');
 fill('M1036 604L1066 589L1065 629L1040 639Z','#ffc5b8','#f7b2ac',1055,615,1066,616,'#a24b53');
 body.restore();
 body.save();body.globalCompositeOperation="destination-out";body.fillStyle="#000";body.fill(new Path2D("M1126 479 L1141 480 L1140 517 L1128 524 L1108 545 L1100 546 L1116 523 L1124 509Z"));body.restore();
 const halo=paper(849,0,260,87);
 halo.drawImage(source,0,0);body.clearRect(849,0,260,86);
 return pages;
}
function create(canvas,source){
 const gl=canvas.getContext('webgl2',{alpha:true,antialias:true,premultipliedAlpha:true,preserveDrawingBuffer:true,depth:false,stencil:false});
 if(!gl){
  const g=canvas.getContext('2d');
  return {draw(){g.clearRect(0,0,canvas.width,canvas.height);g.drawImage(source,0,0,canvas.width,canvas.height)},destroy(){},gpu:false}
 }
 const program=gl.createProgram(),shaders=[];
 for(const [type,src] of [[gl.VERTEX_SHADER,vs],[gl.FRAGMENT_SHADER,fs]]){
  const sh=gl.createShader(type);gl.shaderSource(sh,src);gl.compileShader(sh);
  if(!gl.getShaderParameter(sh,gl.COMPILE_STATUS))throw Error(gl.getShaderInfoLog(sh));
  gl.attachShader(program,sh);shaders.push(sh)
 }
 gl.linkProgram(program);
 if(!gl.getProgramParameter(program,gl.LINK_STATUS))throw Error(gl.getProgramInfoLog(program));
 gl.useProgram(program);gl.enable(gl.BLEND);gl.blendFunc(gl.ONE,gl.ONE_MINUS_SRC_ALPHA);
 const uni={};for(const k of ['t','amt','tip','look','blink','kick','layer','rect','contact'])uni[k]=gl.getUniformLocation(program,k);
 const plates=papers(source).map(({tex,r},i)=>{
   const tx=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,tx);
   gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL,1);
   gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,tex);gl.generateMipmap(gl.TEXTURE_2D);
   gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR_MIPMAP_LINEAR);
   for(const k of [gl.TEXTURE_WRAP_S,gl.TEXTURE_WRAP_T])gl.texParameteri(gl.TEXTURE_2D,k,gl.CLAMP_TO_EDGE);
   tex.width=tex.height=1;
   const step=i===1?5:8,nx=Math.ceil(r[2]/step),ny=Math.ceil(r[3]/step),verts=[],ix=[];
   for(let j=0;j<=ny;j++)for(let k=0;k<=nx;k++){
    verts.push(r[0]+r[2]*k/nx,r[1]+r[3]*j/ny);
    let q=j*(nx+1)+k;
    if(j<ny&&k<nx)ix.push(q,q+1,q+nx+1,q+1,q+nx+2,q+nx+1);
   }
   const vb=gl.createBuffer(),ib=gl.createBuffer();
   gl.bindBuffer(gl.ARRAY_BUFFER,vb);gl.bufferData(gl.ARRAY_BUFFER,new Float32Array(verts),gl.STATIC_DRAW);
   gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,ib);gl.bufferData(gl.ELEMENT_ARRAY_BUFFER,new Uint16Array(ix),gl.STATIC_DRAW);
   return {r,vb,ib,tx,count:ix.length}
 });
 return {gpu:true,triangles:plates.reduce((n,p)=>n+p.count/3,0),draw(m){
  gl.viewport(0,0,canvas.width,canvas.height);gl.clearColor(0,0,0,0);gl.clear(gl.COLOR_BUFFER_BIT);
  for(const k of ['t','amt','blink','kick','contact'])gl.uniform1f(uni[k],m[k]);
  for(const k of ['look','tip'])gl.uniform2fv(uni[k],m[k]);
  plates.forEach(({r,vb,ib,tx,count},i)=>{
   gl.uniform1i(uni.layer,i);gl.uniform4fv(uni.rect,r);gl.bindTexture(gl.TEXTURE_2D,tx);
   gl.bindBuffer(gl.ARRAY_BUFFER,vb);gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,ib);
   gl.enableVertexAttribArray(0);gl.vertexAttribPointer(0,2,gl.FLOAT,false,0,0);
   gl.drawElements(gl.TRIANGLES,count,gl.UNSIGNED_SHORT,0)
  })
 },destroy(){for(const p of plates){gl.deleteTexture(p.tx);gl.deleteBuffer(p.vb);gl.deleteBuffer(p.ib)}
 gl.deleteProgram(program);for(const s of shaders)gl.deleteShader(s);gl.getExtension('WEBGL_lose_context')?.loseContext()}}
}
return {create,smooth};
})()
