using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;
namespace Astral {
// A one-way geometry adapter. Never asks for Name, title, HelpText, Value,
// TextPattern, image bytes, selection, keys, input events, focus or pointer data.
// AutomationElementMode.None returns detached property pairs only.
internal sealed class Clearance {
 internal IntPtr owner;
 internal Rectangle window,editor;
 AutomationElement boundEditor,boundDock,boundReference;
 Rectangle reference;
 internal volatile bool moved;
 Rectangle dockAnchor;
 internal Rectangle dock;
 internal string checkedBy="pending";
 internal int guard,elapsed;
 // One transient menu envelope, never a list of text spans or a row mask.
 internal Rectangle popup;
 // A bounded occupancy map of the right half of the window. Merge control
 // bounds into cells as they arrive. No document text or list of elements.
 // An action at the end of a short card must not hide the rest of the actor.
 const int Bands=56;
 readonly Rectangle[] lower=new Rectangle[Bands];
 internal void Block(Rectangle r){
    int origin=window.Top+window.Height*29/100;
    int step=Math.Max(1,(window.Bottom-origin+Bands-1)/Bands);
    r.Intersect(Rectangle.FromLTRB(window.Left+window.Width/2,origin,window.Right,window.Bottom));
    if(r.Width<=0||r.Height<=0)return;
    for(int i=(r.Top-origin)/step;i<Bands&&origin+i*step<r.Bottom;i++){
       int y0=origin+i*step;
       var slice=Rectangle.FromLTRB(r.Left,Math.Max(y0,r.Top),r.Right,Math.Min(r.Bottom,y0+step));
       lower[i]=lower[i].IsEmpty?slice:Rectangle.Union(lower[i],slice);
    }
 }
 // Project just the envelopes near the plate. Join identical neighbours
 // before handing the in-memory mask to the isolated local renderer.
 // The host exposes the editable field inside a rounded card. Reconstruct
 // its padding and bottom toolbar in DIPs, never from display pixels.
 internal Rectangle Card(Rectangle area,double scale){
    if(!Ok||editor.Width<138*scale||!area.Contains(editor)||editor.Top<area.Top+.50*area.Height)
       return Rectangle.Empty;
    int px=(int)Math.Ceiling(13*scale);
    return Rectangle.FromLTRB(Math.Max(area.Left,editor.Left-px),editor.Top-(int)Math.Ceiling(14*scale),
        Math.Min(area.Right,editor.Right+px),Math.Min(area.Bottom,editor.Bottom+(int)Math.Ceiling(51*scale)));
 }
 internal void Project(Surface.Placement layout,Rectangle area,Rectangle actor,double scale,bool settling=false){
    var edges=new List<int>();var starts=new List<int>();
    var near=Rectangle.Inflate(actor,(int)Math.Ceiling(36*scale),(int)Math.Ceiling(30*scale));
    var card=Card(area,scale);
    bool behind=!card.IsEmpty&&actor.IntersectsWith(card);
    if(behind){
       layout.front=new[]{card.Left-area.Left,card.Top-area.Top,card.Right-area.Left,card.Bottom-area.Top};
       // The card itself already hides the shins. Its child controls must
       // never cast an extra band over the dress or the sea.
       if(moved||settling){
          layout.reading=new[]{Math.Min(guard,card.Right)-area.Left,0,card.Top-area.Top};
          layout.starts=new[]{card.Left-area.Left};
          return;
       }
    }
    foreach(var cell in lower){
       var r=Rectangle.Intersect(cell,area);
       if(r.Width<1||r.Height<1||!near.IntersectsWith(r))continue;
       if(behind&&r.Top>=card.Top&&r.Right<=card.Right+3*scale)continue;
       r.Offset(-area.X,-area.Y);
       int j=edges.Count;
       if(j!=0&&edges[j-1]==r.Top&&edges[j-3]==r.Right&&starts[starts.Count-1]==r.Left){
          edges[j-1]=r.Bottom;continue;
       }
       starts.Add(r.Left);edges.Add(r.Right);edges.Add(r.Top);edges.Add(r.Bottom);
    }
    layout.reading=edges.ToArray();layout.starts=starts.ToArray();
 }
 // The inner contour of the approved seated rig, including its free hair,
 // shins and shoes. Only the trailing chiffon may enter the local feather.
 // Fractions increase from the halo to the shoes. No pixel inspection.
 static readonly int[] rim={600,385,246,208,198,198,208,332,372,359,330,303,287,268,244,220,197,174,153,134,112,89,77,70,118};
 internal bool FitsSeat(Rectangle plate,double scale){
    int pad=(int)Math.Ceiling(5*scale);
    foreach(var cell in lower){
       if(cell.IsEmpty||cell.Right+pad<=plate.Left||cell.Left>=plate.Right)continue;
       int top=cell.Top-pad-plate.Top,end=cell.Bottom+pad-plate.Top;
       if(end<=0||top>=plate.Height)continue;
       int a=Math.Max(0,top)*rim.Length/plate.Height;
       int b=(Math.Min(plate.Height,end)-1)*rim.Length/plate.Height;
       for(int j=a;j<=b;j++)if(plate.Left+plate.Width*rim[j]/1000<cell.Right+pad)return false;
    }
    return true;
 }
 internal bool blocked;
 internal string reason="unavailable";
 internal bool Ok{get{return !blocked&&editor.Width>0&&guard>=editor.Right&&guard>window.Left&&guard<=window.Right;}}
 internal static CacheRequest Query(bool hold=false){
   var r=new CacheRequest();
   r.AutomationElementMode=hold?AutomationElementMode.Full:AutomationElementMode.None;
   r.Add(AutomationElement.BoundingRectangleProperty);
   r.Add(AutomationElement.ControlTypeProperty);
   return r;
 }
 static Rectangle AsBox(System.Windows.Rect r) {
   if(r.IsEmpty||r.Width<1||r.Height<1||double.IsInfinity(r.Width)||double.IsInfinity(r.Height))return Rectangle.Empty;
   return Rectangle.FromLTRB((int)Math.Floor(r.Left),(int)Math.Floor(r.Top),(int)Math.Ceiling(r.Right),(int)Math.Ceiling(r.Bottom));
 }
 // A compact edge button and its nested icon do not form a full reading
 // column. Restrict the actor only. UIA also lists clipped carousel items
 // beyond the visible chat column, so never punch holes into the sky.
 internal static bool EdgeButton(Rectangle frame,Rectangle box,double scale){
    return box.Left>=frame.Right-frame.Width*.18&&box.Right>=frame.Right-4*scale&&
           box.Width>=24*scale&&box.Width<=Math.Min(180*scale,frame.Width*.18)&&
           box.Height>=18*scale&&box.Height<=Math.Min(124*scale,frame.Height*.17)&&
           box.Top>=frame.Top+frame.Height*.28&&box.Bottom<=frame.Bottom;
 }
 internal static bool Adjacent(Rectangle left,Rectangle right,double scale){
    var gap=right.Left-left.Right;
    return gap>=0&&gap<=10*scale&&Math.Abs(left.Top-right.Top)<=2*scale&&
        Math.Abs(left.Height-right.Height)<=2*scale&&Math.Abs(left.Width-right.Width)<=2*scale;
 }
 internal static Clearance Measure(IntPtr target,bool followSeat=false) {
   var info=new Clearance{owner=target};
   var sw=Stopwatch.StartNew();
   try{
     Native.Rect r;
     if(!Native.Chat(target)||!Native.GetWindowRect(target,out r))return info;
     var frame=info.window=r.Area;
     var scale=Math.Max(1,Native.GetDpiForWindow(target)/96.0);
     var root=AutomationElement.FromHandle(target);
     if(root==null)return info;
     var cache=Query(true);
     int far=frame.Left,entrances=0;
     var buttons=new List<Rectangle>();
     var nearEdge=new List<Rectangle>();
     using(cache.Activate()){
       // A single batched request instead of polling individual messages.
       var all=root.FindAll(TreeScope.Descendants,Condition.TrueCondition);
       foreach(AutomationElement e in all){
         var props=e.Cached;
         var b=AsBox(props.BoundingRectangle);
         if(b.IsEmpty||!frame.IntersectsWith(b)||b.Bottom<frame.Top+frame.Height*.24)continue;
         var type=props.ControlType;
         if(type==ControlType.Window||type==ControlType.Menu||type==ControlType.MenuItem||type==ControlType.ToolTip){
           if(b.Top>frame.Top+60*scale&&b.Right>frame.Left+frame.Width*.59){
             if(type==ControlType.Window && (b.Width>frame.Width*.46||b.Height>frame.Height*.65)){
               info.blocked=true;info.reason="dialog";return info;
             }
             info.popup=info.popup.IsEmpty?b:Rectangle.Union(info.popup,b);
           }
           continue;
         }
         // UIA walks each menu before its children. Avoid treating its labels as
         // new permanent reading columns or as a second chat composer.
         if(!info.popup.IsEmpty&&info.popup.Contains(b))continue;
         if(type==ControlType.Button&&info.dock.IsEmpty&&EdgeButton(frame,b,scale)){
           info.dock=info.dockAnchor=b;info.boundDock=e;continue;
         }
         if(type==ControlType.Edit&&b.Width>Math.Max(135*scale,frame.Width*.21)&&b.Bottom>frame.Top+frame.Height*.48){
           if(b.Width>info.editor.Width){info.editor=b;info.boundEditor=e;}
           entrances++;
         }
         if(type==ControlType.Text||type==ControlType.Image||type==ControlType.Hyperlink||
             type==ControlType.Button||type==ControlType.Edit||type==ControlType.DataGrid||
             type==ControlType.Table||type==ControlType.Tree||type==ControlType.ComboBox||
             type==ControlType.ListItem||type==ControlType.CheckBox||type==ControlType.TabItem||
             type==ControlType.ProgressBar||type==ControlType.Slider||type==ControlType.RadioButton){
           if(b.Bottom>=frame.Top+frame.Height*.31&&b.Top<frame.Bottom-24*scale){
              if(type!=ControlType.Edit&&b.Bottom>=frame.Top+frame.Height*.43&&b.Right>frame.Left+frame.Width*.52&&b.Left<frame.Right-12*scale){
                 info.Block(b);
                 // Keep a single anonymous bounds reference in the reading
                 // area. Detect scrolling in the existing light recheck without
                 // constantly walking the tree or observing the mouse wheel.
                 if(followSeat&&b.Top>=frame.Top+.43*frame.Height&&b.Bottom<frame.Top+.78*frame.Height&&
                    b.Width>28*scale&&(info.boundReference==null||b.Right>info.reference.Right)){
                     info.reference=b;info.boundReference=e;
                 }
              }
              if(b.Right>frame.Left+frame.Width*.80&&(type==ControlType.Button||type==ControlType.Image)){
                 if(type==ControlType.Button)buttons.Add(b);
                 nearEdge.Add(b);
              }else far=Math.Max(far,b.Right);
           }
         }
       }
     }
     if(entrances!=1){info.reason="no unique editor";return info;}
     // The adjacent thumbnail may precede the edge anchor in UIA order.
     if(!info.dock.IsEmpty){
       foreach(var box in buttons)if(Adjacent(box,info.dockAnchor,scale)){
          info.dock=Rectangle.Union(box,info.dockAnchor);break;
       }
     }
     foreach(var box in nearEdge)if(info.dock.IsEmpty||!info.dock.Contains(box))far=Math.Max(far,box.Right);
     info.guard=Math.Max(far+(int)Math.Ceiling(9*scale),info.editor.Right+(int)Math.Ceiling(23*scale));
     if(info.guard>frame.Right-95*scale){info.blocked=true;info.reason="wide content";return info;}
     info.reason="ready";
   }catch(Exception){info.guard=info.window.Left;info.reason="geometry unavailable";}
   finally{info.elapsed=(int)sw.ElapsedMilliseconds;}
   return info;
 }
 // Use fixed layout points, independent of the pointer. Only probe points
 // belonging to our foreground client. Menus or a newly expanded pane
 // invalidate the old clear area and trigger a fresh measurement.
 internal bool Recheck(Rectangle dest) {
   if(!Ok||dest.IsEmpty||Native.GetForegroundWindow()!=owner)return false;
   try{
     checkedBy="editor";
     // The result under a fixed screen point may be an ancestor during
     // Chromium's asynchronous hit test. Retain only the editor reference
     // for one explicit bounding-box read while this window is in front.
     var eb=AsBox(boundEditor.Current.BoundingRectangle);
     if(boundDock!=null&&AsBox(boundDock.Current.BoundingRectangle)!=dockAnchor)return false;
     if(eb.Width<1||Math.Abs(eb.Right-editor.Right)>2||Math.Abs(eb.Left-editor.Left)>2||
        Math.Abs(eb.Bottom-editor.Bottom)>12||eb.Top<editor.Top-6){moved=true;return false;}
     if(boundReference!=null){
        try{
           var b=AsBox(boundReference.Current.BoundingRectangle);
           if(Math.Abs(b.Top-reference.Top)>3||Math.Abs(b.Bottom-reference.Bottom)>3||
              Math.Abs(b.Right-reference.Right)>3||Math.Abs(b.Left-reference.Left)>3){moved=true;return false;}
        }catch(ElementNotAvailableException){moved=true;return false;}
     }
     var cache=Query();
     using(cache.Activate()){
       for(int k=1;k<5;k++){
         int left=Math.Max(guard,dest.Left);
         int px=left+(int)((dest.Right-left)*(k%2==1?.26:.74));
         int py=dest.Top+(int)(dest.Height*(.20+.19*(k-1)));
         checkedBy="window "+k;
         if(Native.GetForegroundWindow()!=owner)return false;
         var h=Native.GetAncestor(Native.WindowFromPoint(new Point(px,py)),2);
         // A separate top-level menu or application is above our pane already.
         // Never ask UIA for anything under a different HWND.
         if(h!=owner)continue;
         var element=AutomationElement.FromPoint(new System.Windows.Point(px,py));
         if(element==null)return false;
         var props=element.Cached;var type=props.ControlType;
         var r=AsBox(props.BoundingRectangle);
         checkedBy="obstacle "+k+" kind "+type.Id;
         {
           if(type!=ControlType.Document&&type!=ControlType.Pane&&type!=ControlType.Group&&type!=ControlType.Window&&type!=ControlType.Custom&&type!=ControlType.List)return false;
           if(r.Width>0&&r.Width<(dest.Right-left)*1.30&&r.Left>window.Left+window.Width*.60)return false;
         }
       }
     }
     checkedBy="clear";
     return Native.GetForegroundWindow()==owner;
   }catch(Exception e){checkedBy="unavailable "+e.GetType().Name;return false;}
 }
}
internal sealed class Guard {
  Clearance last;
  Task<Clearance> work;
  readonly Stopwatch pending=new Stopwatch();
  internal bool Slow{get;private set;}
  internal bool LowMemory;
  internal static int WaitStage(long ms){
    return ms>=180000?2:ms>=30000?1:0;
  }
  // A late UIA call cannot reliably be cancelled. Keep one request in flight,
  // never queue replacements on a stuck provider, and discard stale results.
  internal void Drain(long elapsed){
    if(work==null)return;
    if(work.IsCompleted){
      var got=work.Status==TaskStatus.RanToCompletion?work.Result:null;
      if(work.IsFaulted)GC.KeepAlive(work.Exception);
      work=null;pending.Reset();
      if(Slow||WaitStage(elapsed)>0){
        if(!Program.Test)Recovery.Note("layout resumed; discard stale result ms="+elapsed);
        Slow=false;retry=true;warm=false;timer.Restart();
      }else if(activeGeneration==generation&&(!passive||fullCheck))Accept(got);
      return;
    }
    int stage=WaitStage(elapsed);
    if(stage==0)return;
    if(!Slow){
      Slow=true;
      if(!Program.Test)Recovery.Note("layout delayed "+(fullCheck?"measure":"recheck")+" lowMemory="+LowMemory);
    }
    if(stage==2){
      if(!Program.Test)Recovery.Note("layout stalled 180s; recycle");
      throw new TimeoutException("Geometry stalled");
    }
  }
  internal static bool DelayRegression(IntPtr h,Rectangle rect){
    var g=new Guard();
    g.Snapshot(h,rect,true);
    var known=new Clearance{owner=h,window=rect,editor=new Rectangle(rect.X+5,rect.Y+5,20,10),guard=rect.X+50,reason="ready"};
    g.Accept(known);
    var late=new TaskCompletionSource<Clearance>();
    g.work=late.Task;g.activeGeneration=g.generation;g.fullCheck=true;
    g.Drain(31000);g.Drain(70000);
    if(!g.Slow||g.work!=late.Task||g.Snapshot(h,rect,true)!=known)return false;
    late.SetResult(new Clearance{owner=h,window=rect,blocked=true});
    g.Drain(72000);
    if(g.Slow||g.work!=null||!g.retry||g.Snapshot(h,rect,true)!=known)return false;
    g.work=new TaskCompletionSource<Clearance>().Task;g.Drain(32000);
    if(g.Snapshot(h,new Rectangle(rect.X,rect.Y,rect.Width+9,rect.Height),true)!=null)return false;
    try{g.Drain(180000);return false;}catch(TimeoutException){return true;}
  }
  int generation,activeGeneration,misses;
  string reason="measuring";
  IntPtr observed;
  Rectangle bounds;
  readonly Stopwatch timer=Stopwatch.StartNew(),valid=Stopwatch.StartNew(),uncertain=new Stopwatch();
  bool fullCheck,passive,retry,warm;
  internal string Status {get{return last==null?reason:last.reason;}}
  public void Pause(){
    if(observed!=IntPtr.Zero){generation++;observed=IntPtr.Zero;last=null;}
    passive=false;retry=false;warm=false;misses=0;reason="measuring";uncertain.Reset();
  }
  // A valid snapshot is reusable only on the same HWND at the same size and position.
  // A confirmed large dialog or busy side pane invalidates it immediately. Brief
  // Chromium hit-test misses cause a new measurement without a one-frame blackout.
  internal void Accept(Clearance got){
    reason=got==null?"measurement missed":got.reason;
    if(got!=null&&got.owner==observed&&got.window==bounds&&(got.Ok||got.blocked)){
      last=got;timer.Restart();if(fullCheck)valid.Restart();
      misses=got.Ok?0:Math.Min(6,misses+1);
      retry=false;uncertain.Reset();
    }else{
      if(last==null||!last.Ok)misses=Math.Min(6,misses+1);
      retry=true;timer.Restart();if(!uncertain.IsRunning)uncertain.Start();
    }
  }
  internal Clearance Snapshot(IntPtr h,Rectangle area,bool foreground){
    if(h!=observed||bounds!=area){
      Pause();generation++;observed=h;bounds=area;timer.Restart();
    }
    if(!foreground){
      if(!passive){generation++;passive=true;uncertain.Reset();}
    }else if(passive){
      passive=false;retry=true;timer.Restart();
    }
    if(uncertain.ElapsedMilliseconds>3000)last=null;
    return last!=null&&last.Ok?last:null;
  }
  public Clearance Read(IntPtr h,Rectangle destination,bool foreground,bool seat=false){
    Native.Rect r;
    if(h==IntPtr.Zero||!Native.GetWindowRect(h,out r)){Pause();return null;}
    Snapshot(h,r.Area,foreground);
    Drain(pending.ElapsedMilliseconds);
    // Retry a failed HWND-scoped measurement at low frequency when starting from Explorer
    // with a single client open. Never sample screen points while unfocused.
    if(passive){
      if(work==null&&(last==null||last.blocked||retry)&&(!warm||timer.ElapsedMilliseconds>=15000)){
        timer.Restart();warm=fullCheck=true;activeGeneration=generation;
        pending.Restart();work=Task.Run(()=>Clearance.Measure(h,seat));
      }
      return Snapshot(h,r.Area,false);
    }
    var interval=retry?(last==null?580:120):last==null?0:last.Ok?710:1400;
    if(LowMemory&&interval>0)interval=Math.Max(interval,1500);
    // Avoid repeated full UIA walks on screens without a usable chat layout.
    if(misses>=3)interval=Math.Max(interval,misses>=5?5000:2200);
    if(work==null&&timer.ElapsedMilliseconds>=interval){
      activeGeneration=generation;
      var saved=last;
      fullCheck=retry||last==null||!last.Ok||!last.popup.IsEmpty||destination.IsEmpty||valid.ElapsedMilliseconds>Math.Max(LowMemory?22000:11500,last.elapsed*17);
      bool refresh=fullCheck;
      pending.Restart();work=Task.Run(()=>Native.GetForegroundWindow()!=h?null:refresh?Clearance.Measure(h,seat):(saved.Recheck(destination)?saved:null));
    }
    return Snapshot(h,r.Area,true);
  }
}
}
