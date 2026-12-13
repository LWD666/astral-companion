using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Threading;
namespace Astral {
// A one-way geometry adapter. Never asks for Name, title, HelpText, Value,
// TextPattern, image bytes, selection, keys, input events, focus or pointer data.
// AutomationElementMode.None returns detached property pairs only.
internal sealed class Clearance {
 internal IntPtr owner;
 internal Rectangle window,editor;
 AutomationElement boundEditor;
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
         if(type==ControlType.Edit&&b.Width>Math.Max(135*scale,frame.Width*.21)&&b.Bottom>frame.Top+frame.Height*.48){
           if(b.Width>info.editor.Width){info.editor=b;info.boundEditor=e;}
           entrances++;
         }
         if(type==ControlType.Text||type==ControlType.Image||type==ControlType.Hyperlink||
             type==ControlType.Button||type==ControlType.Edit||type==ControlType.DataGrid||
             type==ControlType.Table||type==ControlType.Tree||type==ControlType.ComboBox||
             type==ControlType.ListItem||type==ControlType.CheckBox||type==ControlType.TabItem||
             type==ControlType.ProgressBar||type==ControlType.Slider||type==ControlType.RadioButton){
           if(b.Bottom>=frame.Top+frame.Height*.31&&b.Top<frame.Bottom-24*scale)
              far=Math.Max(far,b.Right);
         }
       }
     }
     if(entrances!=1){info.reason="no unique editor";return info;}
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
     if(eb.Width<1||Math.Abs(eb.Right-editor.Right)>2||Math.Abs(eb.Left-editor.Left)>2||
        Math.Abs(eb.Bottom-editor.Bottom)>12||eb.Top<editor.Top-6)return false;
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
  int generation,activeGeneration;
  IntPtr observed;
  Rectangle bounds;
  readonly Stopwatch timer=Stopwatch.StartNew(),valid=Stopwatch.StartNew(),uncertain=new Stopwatch();
  bool fullCheck,passive,retry,warm;
  internal string Status {get{return last==null?"measuring":last.reason;}}
  public void Pause(){
    if(observed!=IntPtr.Zero){generation++;observed=IntPtr.Zero;last=null;}
    passive=false;retry=false;warm=false;uncertain.Reset();
  }
  // A valid snapshot is reusable only on the same HWND at the same size and position.
  // A confirmed large dialog or busy side pane invalidates it immediately. Brief
  // Chromium hit-test misses cause a new measurement without a one-frame blackout.
  internal void Accept(Clearance got){
    if(got!=null&&got.owner==observed&&got.window==bounds&&(got.Ok||got.blocked)){
      last=got;timer.Restart();if(fullCheck)valid.Restart();
      retry=false;uncertain.Reset();
    }else{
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
    if(work!=null&&work.IsCompleted){
      var got=work.Status==TaskStatus.RanToCompletion?work.Result:null;
      if(activeGeneration==generation&&(!passive||fullCheck))Accept(got);
      work=null;
    }
    // Allow one initial, HWND-scoped measurement when starting from Explorer
    // with a single client open. Never sample screen points while unfocused.
    if(passive){
      if(!warm&&last==null&&work==null){
        warm=fullCheck=true;activeGeneration=generation;
        work=Task.Run(()=>Clearance.Measure(h));
      }
      return Snapshot(h,r.Area,false);
    }
    var interval=retry?(last==null?580:120):last==null?0:last.Ok?710:1400;
    if(work==null&&timer.ElapsedMilliseconds>=interval){
      activeGeneration=generation;
      var saved=last;
      fullCheck=retry||last==null||!last.Ok||!last.popup.IsEmpty||destination.IsEmpty||valid.ElapsedMilliseconds>Math.Max(11500,last.elapsed*17);
      bool refresh=fullCheck;
      work=Task.Run(()=>Native.GetForegroundWindow()!=h?null:refresh?Clearance.Measure(h):(saved.Recheck(destination)?saved:null));
    }
    return Snapshot(h,r.Area,true);
  }
}
}
