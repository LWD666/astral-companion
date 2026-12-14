using System;
using System.Collections.Generic;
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
 // Compact ChatGPT composers put the model selector and action buttons
 // beside the editable field. Protect the whole row, recheck the field.
 internal Rectangle composer;
 AutomationElement boundEditor;
 internal string checkedBy="pending";
 internal int guard,elapsed;
 // One transient menu envelope, never a list of text spans or a row mask.
 internal Rectangle popup,panel;
 internal Func<Rectangle> cardReader;
 internal bool document;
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
 internal static Rectangle ComposerBounds(Rectangle frame,double scale,Rectangle edit,
                                         List<Rectangle> groups,List<Rectangle> buttons){
   if(edit.Width<=135*scale||edit.Bottom<=frame.Top+frame.Height*.48)return Rectangle.Empty;
   if(edit.Width>frame.Width*.21)return edit;
   // A short Edit alone could be a search field. Require a compact toolbar
   // around it with actions on BOTH sides, using only cached rectangles.
   foreach(var row in groups){
     if(!row.Contains(edit)||row.Height>edit.Height+60*scale||
        row.Width<Math.Min(frame.Width*.21,480*scale)||
        row.Left>frame.Left+frame.Width*.65||row.Right<frame.Left+frame.Width*.4)continue;
     bool before=false,after=false;
     foreach(var button in buttons){
       if(!row.Contains(button)||button.Bottom<=edit.Top||button.Top>=edit.Bottom)continue;
       if(button.Right<=edit.Left)before=true;
       if(button.Left>=edit.Right)after=true;
       if(before&&after)return row;
     }
   }
   return Rectangle.Empty;
 }
 // The files/sources card starts above the regular conversation. Keep its
 // bounds even when the composer is outside the accessibility tree.
 internal static bool SideBox(Rectangle frame,Rectangle b,double scale,bool container){
   if(b.Top<frame.Top+76*scale||b.Top>=frame.Bottom||b.Left<frame.Left+frame.Width*.52)return false;
   if(container){
     // A structural wrapper can cover an empty split pane. Only accept a
     // docked card here. Wider documents are protected by their contents.
     return b.Right>=frame.Right-46*scale&&b.Right<=frame.Right+8*scale&&
            b.Width>=136*scale&&b.Width<=Math.Min(400*scale,frame.Width*.42)&&
            b.Height>=48*scale&&b.Height<frame.Height*.94;
   }
   return b.Right>frame.Left+frame.Width*.765;
 }
 // A document page ends at different heights as it scrolls. Anchor its
 // mask to the split container, not to the last visible text/image.
 internal static bool SplitCandidate(Rectangle frame,Rectangle b,double scale){
   return b.Left>=frame.Left+frame.Width*.24&&
          b.Width>=Math.Max(280*scale,Math.Min(410*scale,frame.Width*.32))&&
          Math.Abs(b.Right-frame.Right)<=24*scale&&Math.Abs(b.Bottom-frame.Bottom)<=32*scale&&
          b.Top>=frame.Top-4*scale&&b.Top<=frame.Top+frame.Height*.22;
 }
 internal static Rectangle SplitArea(Rectangle frame,List<Rectangle> containers,List<int> anchors,Rectangle edit,double scale){
   var split=Rectangle.Empty;
   foreach(var pane in containers){
     if(!edit.IsEmpty&&edit.Right>pane.Left+4*scale)continue;
     // A separate composer on the left, a divider or the start of a tab
     // strip identifies a split. A full page with one sidebar is not enough.
     bool confirmed=!edit.IsEmpty&&edit.Right<=pane.Left+4*scale;
     if(!confirmed)foreach(int x in anchors)if(Math.Abs(x-pane.Left)<=18*scale){confirmed=true;break;}
     // Prefer the content area below the tabs to the outer tab host.
     if(confirmed&&(split.IsEmpty||pane.Top>split.Top||
        (pane.Top==split.Top&&pane.Left<split.Left)))split=pane;
   }
   return split.IsEmpty?Rectangle.Empty:Rectangle.Intersect(frame,split);
 }
 // In ChatGPT the right card exposes full-width row groups, with the
 // background extending 10 DIP above and below the visible controls.
 internal static Rectangle CardBounds(Rectangle frame,List<Rectangle> groups,double scale){
   bool wrapper;
   return CardBounds(frame,groups,scale,out wrapper);
 }
 internal static Rectangle CardBounds(Rectangle frame,List<Rectangle> groups,double scale,out bool wrapper){
   wrapper=false;
   var first=Rectangle.Empty;
   var children=Rectangle.Empty;
   int count=0;
   foreach(var row in groups){
     if(!CardRow(frame,row,scale))continue;
     if(count==0)first=row;
     else{
       if(Math.Abs(row.Left-first.Left)>3*scale||Math.Abs(row.Right-first.Right)>3*scale)continue;
       children=children.IsEmpty?row:Rectangle.Union(children,row);
     }
     count++;
   }
   if(count<2)return Rectangle.Empty;
   // Some Chromium trees expose the padded parent as the first Group.
   // Count the padding once and watch that element directly in this case.
   wrapper=first.Contains(children)&&Math.Abs(children.Top-first.Top-10*scale)<=3*scale&&
           Math.Abs(first.Bottom-children.Bottom-10*scale)<=3*scale;
   var rows=wrapper?children:Rectangle.Union(first,children);
   rows.Inflate(Math.Max(1,(int)Math.Round(scale)),(int)Math.Ceiling(10*scale));
   return Rectangle.Intersect(rows,frame);
 }
 // The raw parent of the first full-width row has the actual card bounds,
 // even when only its children appear in the normal UIA control view.
 static bool CardRow(Rectangle frame,Rectangle row,double scale){
   int gap=frame.Right-row.Right;
   return gap>=0&&gap<=22*scale&&row.Width>=180*scale&&row.Width<=400*scale&&
     row.Left>=frame.Left+frame.Width*.52&&row.Top>=frame.Top+76*scale&&
     row.Height>=18*scale&&row.Height<=frame.Height*.93;
 }
 void BindCard(AutomationElement row,double scale,bool wrapper){
   if(row==null||panel.IsEmpty)return;
   try{
     var parent=wrapper?row:TreeWalker.RawViewWalker.GetParent(row,Query(true));
     if(parent==null)return;
     var original=AsBox(parent.Cached.BoundingRectangle);
     var expected=panel;
     if(Math.Abs(original.Left-expected.Left)>4*scale||Math.Abs(original.Right-expected.Right)>4*scale||
        Math.Abs(original.Top-expected.Top)>4*scale||Math.Abs(original.Bottom-expected.Bottom)>4*scale)return;
     var frame=window;
     cardReader=delegate{
       var rect=AsBox(parent.Current.BoundingRectangle);
       if(rect.Height<24*scale||Math.Abs(rect.Left-original.Left)>4*scale||
          Math.Abs(rect.Right-original.Right)>4*scale||Math.Abs(rect.Top-original.Top)>4*scale)
         return Rectangle.Empty;
       return Rectangle.Intersect(frame,Rectangle.FromLTRB(expected.Left,expected.Top,expected.Right,
         rect.Bottom+expected.Bottom-original.Bottom));
     };
   }catch(Exception){cardReader=null;}
 }
 // Track the actual document host. A document can be detached while the
 // ChatGPT top-level HWND stays unchanged. The editor moving back across
 // the divider is a second signal when Chromium retains the old element.
 void BindSplit(AutomationElement pane,double scale){
   var frame=window;
   var edit=boundEditor;
   cardReader=delegate{
     var rect=AsBox(pane.Current.BoundingRectangle);
     if(!SplitCandidate(frame,rect,scale))return Rectangle.Empty;
     if(edit!=null){
       var current=AsBox(edit.Current.BoundingRectangle);
       if(current.IsEmpty||current.Right>rect.Left+4*scale)return Rectangle.Empty;
     }
     return Rectangle.Intersect(frame,rect);
   };
 }
 // Moving between a split and a card is a layout replacement, not a
 // height change. Rebuild the type and bounds together, never copy flags
 // from the old view into a new one.
 internal Clearance RefreshCard(Func<IntPtr,Clearance> locate=null){
   Rectangle box;
   try{box=cardReader();}catch(Exception){box=Rectangle.Empty;}
   if(box.IsEmpty){
     if(locate!=null)return locate(owner);
     if(Native.GetForegroundWindow()!=owner)return null;
     var found=Measure(owner,true);
     return found.panel.IsEmpty?null:found;
   }
   if(panel==box)return this;
   var next=(Clearance)MemberwiseClone();
   next.panel=box;return next;
 }
 static Condition LayoutTypes(){
   var types=new[]{ControlType.Group,ControlType.Pane,ControlType.Document,ControlType.Custom,
                   ControlType.TabItem,ControlType.Separator,ControlType.Thumb,ControlType.Edit};
   return new OrCondition(Array.ConvertAll(types,t=>(Condition)new PropertyCondition(AutomationElement.ControlTypeProperty,t)));
 }
 internal void SetMargin(int far,List<Rectangle> rightControls,double scale){
   panel=Rectangle.Empty;
   foreach(var b in rightControls){
     if(composer.IsEmpty||b.Left>=composer.Right+8*scale||
        (b.Left>=window.Left+window.Width*.68&&!b.IntersectsWith(composer))){
       var visible=Rectangle.Intersect(b,window);
       if(visible.Width>0&&visible.Height>0)
         panel=panel.IsEmpty?visible:Rectangle.Union(panel,visible);
     }
     else far=Math.Max(far,b.Right);
   }
   if(composer.IsEmpty)return;
   guard=Math.Max(far+(int)Math.Ceiling(9*scale),composer.Right+(int)Math.Ceiling(23*scale));
   blocked=guard>window.Right-95*scale;
   reason=blocked?"wide content":"ready";
 }
 internal static Clearance Measure(IntPtr target,bool layoutOnly=false) {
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
     int far=frame.Left;
     var groups=new List<Rectangle>();
     AutomationElement cardRow=null;
     var buttons=new List<Rectangle>();
     var rightControls=new List<Rectangle>();
     var containers=new List<Rectangle>();
     var paneElements=new List<AutomationElement>();
     var anchors=new List<int>();
     var edits=new List<KeyValuePair<Rectangle,AutomationElement>>();
     using(cache.Activate()){
       // A single batched request instead of polling individual messages.
       var all=root.FindAll(TreeScope.Descendants,layoutOnly?LayoutTypes():Condition.TrueCondition);
       foreach(AutomationElement e in all){
         var props=e.Cached;
         var b=AsBox(props.BoundingRectangle);
         if(b.IsEmpty||!frame.IntersectsWith(b))continue;
         var type=props.ControlType;
         if(type==ControlType.Window||type==ControlType.Menu||type==ControlType.MenuItem||type==ControlType.ToolTip){
           if(b.Top>frame.Top+60*scale&&b.Right>frame.Left+frame.Width*.59){
             if(type==ControlType.Window && (b.Width>frame.Width*.46||b.Height>frame.Height*.65)){
               info.popup=b;info.blocked=true;info.reason="dialog";return info;
             }
             info.popup=info.popup.IsEmpty?b:Rectangle.Union(info.popup,b);
           }
           continue;
         }
         // UIA walks each menu before its children. Avoid treating its labels as
         // new permanent reading columns or as a second chat composer.
         if(!info.popup.IsEmpty&&info.popup.Contains(b))continue;
         if((type==ControlType.Group||type==ControlType.Pane||type==ControlType.Document||type==ControlType.Custom)&&
            SplitCandidate(frame,b,scale)){containers.Add(b);paneElements.Add(e);}
         if(type==ControlType.TabItem&&b.Top<frame.Top+100*scale)anchors.Add(b.Left);
         if((type==ControlType.Separator||type==ControlType.Thumb)&&b.Height>frame.Height*.60&&b.Width<=16*scale)
           anchors.Add(b.Right);
         if((type==ControlType.Group||type==ControlType.Pane||type==ControlType.List)&&SideBox(frame,b,scale,true))
           rightControls.Add(b);
         if(type==ControlType.Group){
           groups.Add(b);
           if(cardRow==null&&CardRow(frame,b,scale))cardRow=e;
         }
         if(type==ControlType.Button)buttons.Add(b);
         if(type==ControlType.Edit)edits.Add(new KeyValuePair<Rectangle,AutomationElement>(b,e));
         if(type==ControlType.Text||type==ControlType.Image||type==ControlType.Hyperlink||
             type==ControlType.Button||type==ControlType.Edit||type==ControlType.DataGrid||
             type==ControlType.Table||type==ControlType.Tree||type==ControlType.ComboBox||
             type==ControlType.ListItem||type==ControlType.CheckBox||type==ControlType.TabItem||
             type==ControlType.ProgressBar||type==ControlType.Slider||type==ControlType.RadioButton){
           if(SideBox(frame,b,scale,false))rightControls.Add(b);
           else if(b.Bottom>=frame.Top+frame.Height*.31&&b.Top<frame.Bottom-24*scale)
             far=Math.Max(far,b.Right);
         }
       }
     }
     foreach(var edit in edits){
       var row=ComposerBounds(frame,scale,edit.Key,groups,buttons);
       if(row.IsEmpty)continue;
       if(info.boundEditor!=null){
         // The old and new composers coexist briefly during navigation.
         info.editor=info.composer=Rectangle.Empty;
         info.reason="multiple editors";break;
       }
       info.editor=edit.Key;info.boundEditor=edit.Value;info.composer=row;
     }
     info.SetMargin(far,rightControls,scale);
     var split=SplitArea(frame,containers,anchors,info.editor,scale);
     bool wrapper;
     var card=CardBounds(frame,groups,scale,out wrapper);
     if(!split.IsEmpty){
       info.panel=split;info.document=true;
       for(int i=0;i<containers.Count;i++){
         if(Rectangle.Intersect(frame,containers[i])==split){info.BindSplit(paneElements[i],scale);break;}
       }
     }
     else if(!card.IsEmpty){info.panel=card;info.BindCard(cardRow,scale,wrapper);}
     if(info.boundEditor==null)info.reason="no editor";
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
  // Rapid A/B switches should not briefly uncover an already known card.
  // Store only the rectangle, never an editor or a UIA object. A hit does
  // not satisfy the measurement request or delay a fresh foreground scan.
  struct Card {internal IntPtr owner;internal Rectangle window,panel;internal int tick;}
  readonly List<Card> cards=new List<Card>(3);
  internal Clearance PendingCard(){
    if(uncertain.IsRunning)return null;
    foreach(var entry in cards){
      if(entry.owner==observed&&entry.window==bounds&&unchecked((uint)(Environment.TickCount-entry.tick))<8000)
        return new Clearance{owner=observed,window=bounds,panel=entry.panel};
    }
    return null;
  }
  Task<Clearance> work,retired;
  int generation,activeGeneration;
  IntPtr observed;
  Rectangle bounds;
  readonly Stopwatch timer=Stopwatch.StartNew(),valid=Stopwatch.StartNew(),uncertain=new Stopwatch();
  readonly Stopwatch replacing=new Stopwatch();
  bool fullCheck,passive,retry,warm,refreshNow;
  bool cardBusy;
  internal Action Completed;
  internal bool WatchingCard{get{return !passive&&last!=null&&last.cardReader!=null;}}
  internal int PanelInterval{get{return last!=null&&last.document?15:32;}}
  void NotifyWhenReady(){
    var notify=Completed;
    if(notify!=null)work.ContinueWith(t=>notify(),TaskScheduler.FromCurrentSynchronizationContext());
  }
  void RememberCard(Clearance got){
    cards.RemoveAll(c=>c.owner==observed);
    // A cached document would cut out half the next page. Only use a
    // compact card as a temporary hint while a window is reactivated.
    if(!got.document&&!got.panel.IsEmpty){
      if(cards.Count==3)cards.RemoveAt(0);
      cards.Add(new Card{owner=observed,window=bounds,panel=got.panel,tick=Environment.TickCount});
    }
  }
  // Called on the WinForms thread. One outstanding property read at most,
  // even if an accessibility provider hangs. Discard stale completions.
  internal async Task<bool> PollCard(IntPtr h,Func<IntPtr,Clearance> locate=null){
    if(cardBusy||!WatchingCard||h!=observed)return false;
    var saved=last;int epoch=generation;
    cardBusy=true;
    Clearance next;
    try{next=await Task.Run(()=>saved.RefreshCard(locate));}
    finally{cardBusy=false;}
    if(epoch!=generation||saved!=last||next==saved)return false;
    // A full measurement started before this height change may still be
    // returning the previous page. Never let it roll back a newer frame.
    generation++;
    if(next==null||next.owner!=observed||next.window!=bounds){
      cards.RemoveAll(c=>c.owner==observed);
      replacing.Restart();
      last=null;refreshNow=true;
    }else{
      last=next;RememberCard(next);
      if(next.cardReader!=saved.cardReader||next.cardReader==null||next.document!=saved.document)
        refreshNow=true;
    }
    return true;
  }
  internal string Status {get{return last==null?"measuring":last.reason;}}
  public void Pause(){
    if(observed!=IntPtr.Zero){generation++;observed=IntPtr.Zero;last=null;}
    passive=false;retry=false;warm=false;refreshNow=false;uncertain.Reset();replacing.Reset();
  }
  // Keep the latest mask for this HWND only. A confirmed obstruction
  // replaces it immediately. Neither a miss nor a dialog hides the HWND.
  internal void Accept(Clearance got){
    if(got!=null&&got.owner==observed&&got.window==bounds&&(got.Ok||got.blocked||!got.panel.IsEmpty)){
      if(got.cardReader!=null)replacing.Reset();
      RememberCard(got);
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
      // A passive measurement may describe the page we just switched away from.
      generation++;passive=false;refreshNow=true;
    }
    if(uncertain.ElapsedMilliseconds>3000)last=null;
    return last;
  }
  public Clearance Read(IntPtr h,Rectangle destination,bool foreground){
    Native.Rect r;
    if(h==IntPtr.Zero||!Native.GetWindowRect(h,out r)){Pause();return null;}
    Snapshot(h,r.Area,foreground);
    // UI Automation calls cannot be cancelled. Let one superseded call
    // drain without delaying the new foreground window or queuing a task
    // per switch. Only work from the current generation may be accepted.
    if(retired!=null&&retired.IsCompleted)retired=null;
    if(work!=null&&activeGeneration!=generation&&!work.IsCompleted&&retired==null){
      retired=work;work=null;
    }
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
        NotifyWhenReady();
      }
      return Snapshot(h,r.Area,false)??PendingCard();
    }
    var interval=retry?(last==null?580:120):last==null?0:WatchingCard?Math.Max(940,last.elapsed*6):
                 !last.panel.IsEmpty?Math.Max(600,last.elapsed*5):last.Ok?710:1400;
    // When the old view disappears before the new one is mounted, give
    // the next few regular ticks a chance to bind it, then back off.
    bool reacquire=replacing.IsRunning&&replacing.ElapsedMilliseconds<550&&!WatchingCard;
    if(reacquire)interval=Math.Min(interval,65);
    if(work==null&&(refreshNow||timer.ElapsedMilliseconds>=interval)){
      activeGeneration=generation;
      var saved=last;
      // The top of a new file list may not intersect any actor probe.
      fullCheck=refreshNow||reacquire||retry||last==null||!last.Ok||!last.popup.IsEmpty||!last.panel.IsEmpty||destination.IsEmpty||
                valid.ElapsedMilliseconds>Math.Max(1600,last.elapsed*9);
      refreshNow=false;
      bool refresh=fullCheck;
      work=Task.Run(()=>Native.GetForegroundWindow()!=h?null:refresh?Clearance.Measure(h):(saved.Recheck(destination)?saved:null));
      NotifyWhenReady();
    }
    return Snapshot(h,r.Area,true)??PendingCard();
  }
}
}
