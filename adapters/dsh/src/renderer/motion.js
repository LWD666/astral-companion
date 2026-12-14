/* Analytic breathing, joint transforms and three damped nodes on each flexible strand. */
const FireflyMotion = (() => {
  'use strict';
  const tau=Math.PI*2, {sin,cos,exp}=Math;
  const ease=v=>v*v*(3-2*v);
  // Ratios for respiratory rate, vane motion, grain speed, light, star travel and spread.
  const profiles=new Map(Object.entries({
    idle:[1,1,1,1,1,0], running:[1.1,1.04,1.22,1.16,1.12,.14],
    thinking:[1.16,.94,2.1,1.38,1.23,.12], responding:[1.12,1.26,1.3,1.32,1.68,1],
    tool:[1.06,1,1.42,1.27,1.25,.28], waiting:[.82,.76,.78,1.22,.84,.16],
    completed:[1,1.08,1.14,1.14,1.38,.46], error:[.91,.85,.84,.85,.9,0],
    aborted:[.92,.87,.9,.88,.94,0]
  }));
  class Motion {
    constructor(rig,seed){
      this.response=profiles.get('idle').slice();
      this.air=this.sand=this.spark=this.pulse=this.wait=this.focus=this.tool=0;
      this.rig=rig; this.time=0; this.acc=0; this.clock=0; this.state=(seed??(Math.random()*2**32))>>>0;
      this.poses=new Float32Array(64*4); this.waves=new Float32Array(64*4);
      this.nodes=rig.parts.map((p,i)=>({index:i,joint:p,phase:(i*2.399963+0.39)%tau,
        phaseB:(i*1.37+.79)%tau,x:[0,0,0],v:[0,0,0],last:[0,0,0],tipX:0,tipY:0}));
      const byName=new Map(this.nodes.map(n=>[n.joint.id,n]));
      for(const n of this.nodes)n.parent=byName.get(n.joint.parent);
      this.ordered=[];
      const done=new Set(),active=new Set();
      const add=n=>{if(!n||done.has(n))return;if(active.has(n))throw Error("Cyclic rig");
        active.add(n);add(n.parent);this.ordered.push(n);done.add(n);active.delete(n)};
      this.nodes.forEach(add);
      this.due=1.6+this.random()*2.2;this.double=false;
      for(let i=-240;i<0;i++) this.springs(i/120);
    }
    random(){this.state=(Math.imul(this.state,1664525)+1013904223)>>>0;return this.state/4294967296}
    springs(t){
      const breeze=.21*sin(t*.73+.21)+.097*sin(t*1.37);
      for(const n of this.ordered){
        const p=n.joint;
        if(!p.reach)continue;
        const w=tau/Math.max(1,p.period);
        const freq=5.6/(.30+p.lag);
        const forcing=.66*sin(t*w+n.phase+.15*sin(.31*t+n.phaseB))+.20*sin(t*1.66*w+n.phaseB)+breeze;
        let prev=forcing;
        for(let j=0;j<3;j++){
          // Stable fixed tick at 120 Hz, driven by upstream position.
          const f=freq*(1-.13*j), velocity=n.v[j];
          n.last[j]=n.x[j];n.v[j]+=(f*f*(prev-n.x[j])-1.52*f*velocity)/120;
          n.x[j]+=n.v[j]/120;prev=n.x[j];
        }
      }
    }
    tick(dt,settings,override={}){
      const b=this.rig.blink;
      const advancing=!override.still;
      if(advancing){
        const goal=profiles.get(settings.phase)||profiles.get('idle');
        const mix=1-exp(-dt*4.2);
        this.response.forEach((x,i)=>this.response[i]+=(goal[i]-x)*mix);
        this.wait+=((settings.phase==='waiting'?1:0)-this.wait)*mix;
        this.focus+=((settings.phase==='thinking'?1:0)-this.focus)*mix;
        this.tool+=((settings.phase==='tool'?1:0)-this.tool)*mix;
        this.air+=dt*this.response[0];
        this.sand+=dt*this.response[2];
        this.spark+=dt*this.response[4];
        this.acc+=dt;
        while(this.acc>=1/120-1e-8){this.time+=1/120;this.springs(this.time);this.acc-=1/120;}
      }
      // Interpolate the fixed-step simulation on 60/90/120 Hz displays.
      // Every strand retains its own phase, damping and hinge.
      const mix=Math.max(0,Math.min(1,120*this.acc));
      const t=this.clock=this.time+this.acc;
      if(t>this.due+b.down+b.hold+b.up){
        if(!this.double && this.random()<b.doubleChance){this.due=t+.14;this.double=true}
        else{this.due=t+b.min+this.random()*(b.max-b.min);this.double=false}
      }
      const elapsed=t-this.due;
      let blink=(elapsed<=0)?0:(elapsed<b.down?ease(elapsed/b.down):
        elapsed<b.down+b.hold?1:1-ease(Math.min(1,(elapsed-b.down-b.hold)/b.up)));
      const rich=settings.mode==='gallery',compact=settings.mode==='focus';
      const gain=override.still?0:(settings.amount/100)*(rich?1.22:compact?.48:1);
      blink=override.blink??(gain>.001?blink:0);
      this.blink=blink;
      const {breath,hover}=this.rig;
      this.light=this.response[3];
      this.light+=this.focus*.19*sin(this.spark*3.8);
      this.light+=this.tool*.14*sin(this.spark*4.2);
      this.light+=this.wait*.16*sin(this.spark*2.1);
      if(settings.phase!==this.previous){this.previous=settings.phase;this.pulse=t}
      this.flash=settings.phase==='completed'?sin(Math.min(1,(t-this.pulse)/.78)*Math.PI)**2:0;
      this.light+=this.flash*.78;
      this.halo=(this.wait*(.24+.11*sin(t*2.1))+this.flash*.49)*settings.amount/100;
      const breathPhase=this.air*tau/breath.period+.14*sin(.29*t);
      this.rise=(.82*sin(breathPhase)-.09*cos(2*breathPhase))*gain;
      this.bob=hover.rise*(.88*sin(t*tau/hover.period-.4)+.12*sin(1.49*t+1))*gain;
      const pm=this.poses,wv=this.waves;
      for (const n of this.ordered){
        const {joint:p,index:i}=n, j=i*4;
        const m=Math.min(p.reach,p.reach*gain);
        const sign=override.sign;
        const a=sign??(n.last[0]+(n.x[0]-n.last[0])*mix);
        const b=sign??(n.last[1]+(n.x[1]-n.last[1])*mix);
        const c=sign??(n.last[2]+(n.x[2]-n.last[2])*mix);
        // Inherit displacement at the child pivot, not the full travel at a parent's tip.
        let x=0,y=0;
        if(n.parent && n.parent.joint.reach){
          let q=n.parent.joint;
          const k=Math.min(1,Math.hypot(p.anchor[0]-q.anchor[0],p.anchor[1]-q.anchor[1])/
            Math.max(1,Math.hypot(q.tip[0]-q.anchor[0],q.tip[1]-q.anchor[1])));
          x=n.parent.tipX*k*.73;y=n.parent.tipY*k*.73;
        }
        const dx=p.tip[0]-p.anchor[0],dy=p.tip[1]-p.anchor[1];
        const length=Math.max(1,Math.hypot(dx,dy));
        pm[j]=x;pm[j+1]=y;pm[j+2]=1;pm[j+3]=1;
        wv[j]=a*m;wv[j+1]=b*m;wv[j+2]=c*m;wv[j+3]=.28*m*sin(t*tau/p.period+n.phaseB);
        n.tipX=x-c*m*dy/length;n.tipY=y+c*m*dx/length;
        if(p.driver==='brows'){pm[j+1]+=.35*blink}
        if(p.driver==='lids')pm[j+2]=blink;
        if(p.driver==='glow')pm[j+2]=settings.lights&&!override.still?
          this.light*(rich?.73:.48)*(.67+.27*sin(t*tau/p.period+n.phase)+.05*sin(.46*t)):0;
        if(p.driver==='ribbon'){
          pm[j+3]=1+(settings.lights?gain*.05*sin(t*tau/(p.period+.6)+n.phase):0);
          pm[j+2]=1-(settings.lights?gain*.044*(1+sin(t*tau/p.period+n.phaseB)):0);
        }
      }
      return this;
    }
  }
  return Motion;
})();
