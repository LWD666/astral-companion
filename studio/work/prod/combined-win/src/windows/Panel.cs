using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Astral {
internal sealed class GlassPanel:Form {
 [DllImport("shcore.dll")]static extern int GetDpiForMonitor(IntPtr monitor,int kind,out uint x,out uint y);
 [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(Point p,uint flags);
 readonly WebView2 view;
 readonly Action<string> dispatch;
 readonly Action fallback;
 bool initialized,ready,wanted,closed;
 string pending;
 public bool Ready{get{return ready;}}
 public CoreWebView2 Core{get{return view.CoreWebView2;}}
 public bool Wanted{get{return wanted;}}
 protected override bool ShowWithoutActivation{get{return Program.Test;}}
 protected override CreateParams CreateParams{
   get{var c=base.CreateParams;c.ExStyle|=0x80|(Program.Test?0x08000000:0);return c;}
 }
 internal GlassPanel(Action<string> receive,Action error){
    dispatch=receive;fallback=error;
    Text="星轨伴行 · 快捷控制";ShowInTaskbar=false;BackColor=Color.FromArgb(20,33,63);
    StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;
    Location=new Point(-26000,-26000);Size=new Size(366,552);
    view=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=Color.Transparent};Controls.Add(view);
    Deactivate+=delegate{if(!Program.Test)Dismiss();};
 }
 static double ScaleFor(Point point){
    try{uint x,y;if(GetDpiForMonitor(MonitorFromPoint(point,2),0,out x,out y)==0)return Math.Max(.75,x/96.0);}
    catch(EntryPointNotFoundException){}catch(DllNotFoundException){}
    return Math.Max(1,Native.GetDpiForSystem()/96.0);
 }
 internal static Rectangle BoundsAt(Point location,Rectangle area,double scale){
    int gap=(int)Math.Round(8*scale);
    double zoom=Math.Min(scale,Math.Min((area.Width-2.0*gap)/366,(area.Height-2.0*gap)/552));
    int w=(int)Math.Round(366*zoom),h=(int)Math.Round(552*zoom);
    int x=Math.Min(area.Right-gap-w,Math.Max(area.Left+gap,location.X-w+gap));
    int y=location.Y-h-gap;
    if(y<area.Top+gap)y=location.Y+gap;
    return new Rectangle(x,Math.Max(area.Top+gap,Math.Min(area.Bottom-h-gap,y)),w,h);
 }
 void Place(Point at){
   var monitor=Screen.FromPoint(at);
   double scale=Program.Test?1:ScaleFor(at);
   var box=Program.Test?new Rectangle(-16800,20,366,552):BoundsAt(at,monitor.WorkingArea,scale);
   Bounds=box;
   if(Bounds!=box)Bounds=box;
   float r=(float)(box.Width/366.0*38);
   using(var path=new GraphicsPath()){
     path.AddArc(0,0,r,r,180,90);path.AddArc(box.Width-r,0,r,r,270,90);
     path.AddArc(box.Width-r,box.Height-r,r,r,0,90);path.AddArc(0,box.Height-r,r,r,90,90);
     path.CloseFigure();var old=Region;Region=new Region(path);if(old!=null)old.Dispose();
   }
   if(view.CoreWebView2!=null){
     double zoom=(double)box.Width/(366*Math.Max(.75,Native.GetDpiForWindow(Handle)/96.0));
     view.ZoomFactor=Math.Max(.25,Math.Min(3,zoom));
   }
 }
 internal void Dismiss(){wanted=false;if(Visible)Hide();}
 internal void UpdateJson(string value){
    pending=value;
    if(ready&&!closed&&view.CoreWebView2!=null)view.CoreWebView2.PostWebMessageAsJson(pending);
 }
 internal async Task Reveal(CoreWebView2Environment env,Point at,string json){
    if(closed)return;
    wanted=true;pending=json;
    Place(at);
    if(initialized){if(ready)Display(at);return;}
    initialized=true;
    try{
       var handle=Handle;
       await view.EnsureCoreWebView2Async(env);
       if(closed)return;
       var v=view.CoreWebView2;
       LocalPages.Setup(v,env,"panel.html");
       view.AllowExternalDrop=false;
       v.ProcessFailed+=delegate{Fault();};
       v.NavigationCompleted+=delegate(object sender,CoreWebView2NavigationCompletedEventArgs e){if(!e.IsSuccess)Fault();};
       v.WebMessageReceived+=delegate(object sender,CoreWebView2WebMessageReceivedEventArgs e){
          if(closed||e.Source!=LocalPages.Prefix+"panel.html")return;
          string msg;
          try{msg=e.TryGetWebMessageAsString();}catch(ArgumentException){return;}
          if(String.IsNullOrEmpty(msg)||msg.Length>96)return;
          if(msg=="ready"){
             ready=true;Program.Log("panel ready");
             if(wanted)BeginInvoke(new Action(delegate{if(!closed&&wanted)Display(at);}));
             return;
          }
          if(!ready||!Visible)return;
          BeginInvoke(new Action(delegate{if(!closed)dispatch(msg);}));
       };
       v.Navigate(LocalPages.Prefix+"panel.html");
       Watchdog();
    }catch(Exception){Fault();}
 }
 async void Watchdog(){
   await Task.Delay(9500);
   if(!closed&&!ready)Fault();
 }
 void Display(Point at){
   Place(at);UpdateJson(pending);
   if(!Visible)Show();
   if(!Program.Test){Activate();view.Focus();}
 }
 void Fault(){if(!closed){Dismiss();fallback();}}
 protected override void Dispose(bool disposing){closed=true;wanted=false;base.Dispose(disposing);}
}
}
