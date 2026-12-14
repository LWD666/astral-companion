// Only a live, matched turn may emit a success pulse. Never materialize snapshot.entries.
class FireflyStateMachine {
  constructor(publish) { this.publish=publish; this.reset(); }
  reset() {
    this.turn=null;
    this.lastTurn=-1;
    this.phase=null;
    this.running=undefined;
    this.waiting=false;
    this.terminal=null;
    this.until=0;
    this.show();
  }
  show() {
    this.publish(this.waiting?'waiting':this.terminal || this.phase ||
      (this.running===true?'running':this.running===false?'idle':'unknown'));
  }
  status(running,waiting) {
    if(running===false && this.running===true) {
      this.phase=null;
      // Some controllers publish idle just before turn/end.
      if(this.turn!==null) this.until=performance.now()+1200;
    }
    if(running===true && this.running!==true) {
      if(this.until) this.turn=null;
      this.until=0;
      this.terminal=null;
    }
    this.running=running;
    this.waiting=waiting&&!this.terminal;
    this.show();
  }
  accept(event) {
    const type=event?.type;
    if(!['turn/start','turn/end','assistant/live-chunk','tool/call','tool/result','llm/retry','step/start'].includes(type))return;
    const turn=event.data?.turn;
    if(!Number.isSafeInteger(turn)||turn<0)return;
    if(type==='turn/start') {
      if(turn<=this.lastTurn)return;
      this.turn=this.lastTurn=turn;
      this.until=0;
      this.terminal=null;
      this.phase='running';
    } else if(type==='turn/end') {
      if(this.turn!==turn)return;
      this.phase=null;
      this.turn=null;
      this.waiting=false;
      const reason=event.data.reason?.kind;
      const valid=!this.until||performance.now()<=this.until;
      this.until=0;
      this.terminal=reason==='completed'&&valid?'completed':reason==='aborted'?'aborted':
        ['error','interrupted','blocked','max-tokens'].includes(reason)?'error':'idle';
    } else {
      if(this.terminal || this.until || (this.turn!==turn && !(this.turn===null && this.running && turn>this.lastTurn)))return;
      if(type==='assistant/live-chunk') {
        const kind=event.data.chunk?.type;
        if(kind==='reasoning-delta')this.phase='thinking';
        else if(kind==='text-delta')this.phase='responding';
        else if(kind==='tool-call-delta')this.phase='tool';
        else return;
      } else this.phase=type==='tool/call'?'tool':'running';
    }
    this.show();
  }
  settle() { if(this.terminal){this.terminal='idle';this.show();} }
}

function safeRead(fn) { try { return fn(); } catch { return undefined; } }
class DshSessionAdapter {
  constructor(ctx,update) {
    // Every nested read is optional: a missing service or sub-service must only
    // degrade the linkage, never fail the whole client entry.
    const ui=safeRead(()=>ctx.get('uiSession'))??safeRead(()=>ctx.uiSession);
    const sessions=safeRead(()=>ctx.get('sessions'))??safeRead(()=>ctx.sessions);
    const current=safeRead(()=>ui?.adapter?.current), list=safeRead(()=>sessions?.list);
    const pending=safeRead(()=>ui?.pendingInteractions), status=safeRead(()=>ui?.sessionStatus);
    const names=[], releases=[];
    let active=true, key, source, off, revision, generation=0, timer, last;
    const machine=new FireflyStateMachine(state=>{
      if(!active || state===last)return;
      last=state;
      clearTimeout(timer);
      if(['completed','error','aborted'].includes(state))
        timer=setTimeout(()=>machine.settle(),state==='completed'?950:520);
      update({state,waiting:state==='waiting'});
    });
    const selected=()=>{
      if(current?.getSnapshot)return safeRead(()=>current.getSnapshot()?.key);
      const rows=safeRead(()=>Object.values(list.getSnapshot().byId).filter(r=>r.retainedBy?.mainView>0));
      return rows?.length===1?rows[0].id:undefined;
    };
    const sync=()=>{
      if(!active)return;
      const id=selected();
      const next=id==null?undefined:safeRead(()=>sessions.binding(id)?.eventSource);
      if(key!==id || next!==source || !generation) {
        generation++;
        safeRead(()=>off?.());off=undefined;
        key=id; source=next;
        machine.reset();
        const epoch=generation;
        revision=safeRead(()=>source.getSnapshot().revision);
        if(source)off=safeRead(()=>source.subscribe(()=>{
          if(!active || generation!==epoch || selected()!==key)return;
          safeRead(()=>{
            const snapshot=source.getSnapshot();
            if(!Number.isSafeInteger(snapshot.revision)||snapshot.revision<=revision)return;
            const missed=snapshot.revision!==revision+1;
            revision=snapshot.revision;
            const change=snapshot.change;
            if(missed || change?.kind==='replace') {
              machine.reset();sync();return;
            }
            if(change?.kind!=='append')return;
            for(const entry of change.entries)machine.accept(entry.event);
          });
        }));
        update({events:typeof off==='function'?[...names,'eventSource']:names.slice()});
      }
      const meta=id==null?undefined:safeRead(()=>status.getSnapshot().get(id));
      const flag=id==null?undefined:meta?.running??safeRead(()=>list.getSnapshot().byId[id]?.running);
      const wait=id!=null && (safeRead(()=>pending.getSnapshot().has(id))||(meta?.pendingInteraction!=null));
      machine.status(flag===true||flag===false?flag:undefined,wait);
    };
    for(const [name,store] of [['active',current],['sessions.list',list],['pending',pending],['status',status]]) {
      const stop=safeRead(()=>store.subscribe(sync));
      if(typeof stop==='function'){ releases.push(stop); names.push(name); }
    }
    sync();
    this.dispose=()=>{
      if(!active)return;
      active=false; clearTimeout(timer);
      safeRead(()=>off?.());off=source=key=undefined;
      for(const stop of releases.splice(0).reverse())safeRead(stop);
    };
  }
}
