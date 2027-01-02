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
 AutomationElement boundEditor,boundDock;
 Rectangle editorAnchor,dockAnchor;
 internal Rectangle dock;
 internal string checkedBy="pending";
 internal int guard,elapsed;
 // One transient menu envelope, never a list of text spans or a row mask.
 internal Rectangle popup;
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
 // During dictation, Codex replaces the text editor with a wide waveform
 // button, a button to its left, and two buttons to its right.
 internal static Rectangle VoiceComposer(Rectangle frame,Rectangle waveform,List<Rectangle> buttons,double scale){
   if(waveform.IsEmpty)return Rectangle.Empty;
   int rightButtons=0;
   var bar=waveform;
   foreach(var button in buttons){
     if(Math.Abs(button.Top-waveform.Top)>2*scale||Math.Abs(button.Height-waveform.Height)>2*scale)continue;
     if(button.Right<=waveform.Left&&waveform.Left-button.Right<=12*scale){
       bar=Rectangle.Union(bar,button);
     }else if(button.Left>=waveform.Right&&button.Left-waveform.Right<=96*scale){
       rightButtons++;
       bar=Rectangle.Union(bar,button);
     }
   }
   if(bar.Left==waveform.Left||rightButtons<2)return Rectangle.Empty;
   int padding=(int)Math.Ceiling(8*scale);
   bar.Inflate(padding,padding);
   return Rectangle.Intersect(frame,bar);
 }
 internal static Clearance Measure(IntPtr target) {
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
     var voiceButtons=new List<Rectangle>();
     var waveform=Rectangle.Empty;
     AutomationElement boundWaveform=null;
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
           if(b.Width>info.editor.Width){info.editor=info.editorAnchor=b;info.boundEditor=e;}
           entrances++;
         }
         if(type==ControlType.Button&&b.Top>=frame.Bottom-100*scale&&b.Bottom<=frame.Bottom&&
            b.Height>=18*scale&&b.Height<=42*scale){
           if(b.Width>=20*scale&&b.Width<=42*scale)voiceButtons.Add(b);
           if(b.Width>Math.Max(135*scale,frame.Width*.21)&&b.Left<frame.Left+frame.Width*.60&&b.Width>waveform.Width){
             waveform=b;boundWaveform=e;
           }
         }
         if(type==ControlType.Text||type==ControlType.Image||type==ControlType.Hyperlink||
             type==ControlType.Button||type==ControlType.Edit||type==ControlType.DataGrid||
             type==ControlType.Table||type==ControlType.Tree||type==ControlType.ComboBox||
             type==ControlType.ListItem||type==ControlType.CheckBox||type==ControlType.TabItem||
             type==ControlType.ProgressBar||type==ControlType.Slider||type==ControlType.RadioButton){
           if(b.Bottom>=frame.Top+frame.Height*.31&&b.Top<frame.Bottom-24*scale){
              if(b.Right>frame.Left+frame.Width*.80&&(type==ControlType.Button||type==ControlType.Image)){
                 if(type==ControlType.Button)buttons.Add(b);
                 nearEdge.Add(b);
              }else far=Math.Max(far,b.Right);
           }
         }
       }
     }
     if(entrances==0){
       var voice=VoiceComposer(frame,waveform,voiceButtons,scale);
       if(!voice.IsEmpty){
         info.editor=voice;info.editorAnchor=waveform;info.boundEditor=boundWaveform;
         entrances++;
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
     if(eb.Width<1||Math.Abs(eb.Right-editorAnchor.Right)>2||Math.Abs(eb.Left-editorAnchor.Left)>2||
        Math.Abs(eb.Bottom-editorAnchor.Bottom)>12||eb.Top<editorAnchor.Top-6)return false;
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
  public Clearance Read(IntPtr h,Rectangle destination,bool foreground){
    Native.Rect r;
    if(h==IntPtr.Zero||!Native.GetWindowRect(h,out r)){Pause();return null;}
    Snapshot(h,r.Area,foreground);
    if(work!=null&&!work.IsCompleted&&pending.ElapsedMilliseconds>30000)
       throw new TimeoutException("Geometry timeout");
    if(work!=null&&work.IsCompleted){
      var got=work.Status==TaskStatus.RanToCompletion?work.Result:null;
      if(activeGeneration==generation&&(!passive||fullCheck))Accept(got);
      work=null;
    }
    // Retry a failed HWND-scoped measurement at low frequency when starting from Explorer
    // with a single client open. Never sample screen points while unfocused.
    if(passive){
      if(work==null&&(last==null||last.blocked)&&(!warm||timer.ElapsedMilliseconds>=15000)){
        timer.Restart();warm=fullCheck=true;activeGeneration=generation;
        pending.Restart();work=Task.Run(()=>Clearance.Measure(h));
      }
      return Snapshot(h,r.Area,false);
    }
    var interval=retry?(last==null?580:120):last==null?0:last.Ok?710:1400;
    // Avoid repeated full UIA walks on screens without a usable chat layout.
    if(misses>=3)interval=Math.Max(interval,misses>=5?5000:2200);
    if(work==null&&timer.ElapsedMilliseconds>=interval){
      activeGeneration=generation;
      var saved=last;
      fullCheck=retry||last==null||!last.Ok||!last.popup.IsEmpty||destination.IsEmpty||valid.ElapsedMilliseconds>Math.Max(11500,last.elapsed*17);
      bool refresh=fullCheck;
      pending.Restart();work=Task.Run(()=>Native.GetForegroundWindow()!=h?null:refresh?Clearance.Measure(h):(saved.Recheck(destination)?saved:null));
    }
    return Snapshot(h,r.Area,true);
  }
}
}
