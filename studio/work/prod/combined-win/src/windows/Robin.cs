using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
namespace Astral {
// Lives for the renderer lifetime. A quick host restart can happen while it
// stays alive. Losing focus or changing chats never starts a second intro.
internal sealed class OpeningCycle {
   internal int ProcessId{get;private set;}
   internal bool Pending;
   int failures;
   long eligibleSince=-1, retryAt;
   Rectangle stable;
   internal bool Observe(int pid,bool enabled) {
      if(pid<=0||pid==ProcessId)return false;
      ProcessId=pid;Pending=enabled;failures=0;eligibleSince=-1;retryAt=0;
      return true;
   }
   internal bool Due(long now,Rectangle area,bool foreground,bool manual){
      if(!foreground||area.Width<450||area.Height<300||(!Pending&&!manual)){
         eligibleSince=-1;return false;
      }
      if(stable!=area||eligibleSince<0){stable=area;eligibleSince=now;}
      return now>=retryAt&&now-eligibleSince>=250;
   }
   internal void ResetTimer(){eligibleSince=-1;}
   internal void Presented(){Pending=false;failures=0;retryAt=0;ResetTimer();}
   internal void Retry(long now,bool interrupted){
      ResetTimer();
      if(interrupted){retryAt=now+275;return;}
      if(++failures>=3){Pending=false;failures=0;retryAt=0;}
      else retryAt=now+670*failures;
   }
}
internal static class LocalPages {
 internal const string Host="astral-companion.invalid";
 internal const string Prefix="https://astral-companion.invalid/";
 internal static bool Allowed(string value){
   if(String.IsNullOrEmpty(value))return false;
   return value.StartsWith(Prefix,StringComparison.OrdinalIgnoreCase)||
     value.StartsWith("data:image/",StringComparison.OrdinalIgnoreCase)||
     value.StartsWith("blob:"+Prefix,StringComparison.OrdinalIgnoreCase);
 }
 internal static void Setup(CoreWebView2 core,CoreWebView2Environment env,string page,Func<string> current=null){
   var s=core.Settings;
   s.AreDefaultContextMenusEnabled=false;s.AreDevToolsEnabled=false;
   s.AreBrowserAcceleratorKeysEnabled=false;s.AreDefaultScriptDialogsEnabled=false;s.AreHostObjectsAllowed=false;
   s.IsStatusBarEnabled=false;s.IsZoomControlEnabled=false;s.IsWebMessageEnabled=true;
   core.NewWindowRequested+=delegate(object sender,CoreWebView2NewWindowRequestedEventArgs e){e.Handled=true;};
   core.PermissionRequested+=delegate(object sender,CoreWebView2PermissionRequestedEventArgs e){e.State=CoreWebView2PermissionState.Deny;};
   core.DownloadStarting+=delegate(object sender,CoreWebView2DownloadStartingEventArgs e){e.Cancel=true;};
   core.SetVirtualHostNameToFolderMapping(Host,Program.Art,CoreWebView2HostResourceAccessKind.DenyCors);
   core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
   core.WebResourceRequested+=delegate(object sender,CoreWebView2WebResourceRequestedEventArgs e){
      if(!Allowed(e.Request.Uri))e.Response=env.CreateWebResourceResponse(null,403,"Local only","Content-Type: text/plain");
   };
   core.NavigationStarting+=delegate(object sender,CoreWebView2NavigationStartingEventArgs e){
      if(e.Uri!=Prefix+(current==null?page:current()))e.Cancel=true;
   };
 }
 // Headless test and live settings use the same message format. No host object
 // or script API is exposed to any page. No evaluation of page-supplied data.
 internal const string Bridge=@"(()=>{
   if(location.pathname.startsWith('/firefly/'))return;
   const post=m=>window.chrome.webview.postMessage(m);
   let count=0;
   const poll=setInterval(()=>{
     const r=location.pathname.endsWith('/preview.html')?(window.Astral||window.Robin):window.Robin;
     if(r&&r.ready===true){
       clearInterval(poll);
       window.chrome.webview.addEventListener('message',e=>{
          const p=e.data;
          if(p&&p.command==='sign'){r.sign();return}
          if(p&&p.command==='setup'){
            r.configure(p.options);
            if(p.options.active)requestAnimationFrame(()=>post('painted'));
          }
       });
       post('ready');
     }else if((r&&r.error)||++count>700){clearInterval(poll);post('error')}
   },45);
 })()";
}
// A transparent DirectComposition window always passes through. This separate,
// no-activate window is limited to a small ellipse *inside* Robin's head. It
// receives only its own local button messages. It never polls global input.
internal sealed class HeadSpot:Form {
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 readonly Action fire;
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x8000000|0x80;return c;}}
 protected override void WndProc(ref Message m){
    if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
    base.WndProc(ref m);
 }
 internal HeadSpot(Action onSign){
    fire=onSign;Text="晴歌 · 点按签名";AccessibleName=Text;
    AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
    StartPosition=FormStartPosition.Manual;Location=new Point(-22000,-22000);
    Opacity=1.0/255;BackColor=Color.White;Cursor=Cursors.Hand;
    MouseClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)fire();};
 }
 internal static Rectangle Mask(Rectangle area,string pose){
    // The head on the 1536 x 1024 plate. Other poses use the centre of the
    // figure, inside its narrower "contain" frame. Physical pixel units.
    bool sign=pose=="signing";
    int w=Math.Max(1,(int)(area.Width*(sign?.146:.096)));
    int h=Math.Max(1,(int)(area.Height*(sign?.236:.17)));
    return new Rectangle(area.Left+(int)(area.Width*(sign?.654:.50))-w/2,
       area.Top+(int)(area.Height*(sign?.216:.39))-h/2,w,h);
 }
 internal void Align(DirectPane pane,string pose,Rectangle actor){
    var box=Mask(actor,pose);
    if(!pane.Bounds.Contains(box)){Hide();return;}
    if(box.Width<16||box.Height<16||!pane.Visible||DirectPane.Pinned(pane.Handle)){Hide();return;}
    if(Size!=box.Size||Region==null){
      Size=box.Size;
      using(var path=new GraphicsPath()){
         path.AddEllipse(0,0,box.Width,box.Height);
         var old=Region;Region=new Region(path);if(old!=null)old.Dispose();
      }
    }
    if(!Visible){Location=new Point(-22000,-22000);Show();}
    var before=Native.GetWindow(pane.Handle,3);
    if(before==Handle&&!DirectPane.Pinned(Handle)){if(Bounds!=box)Bounds=box;return;}
    if(before!=IntPtr.Zero&&DirectPane.Pinned(before))before=IntPtr.Zero;
    if(!SetWindowPos(Handle,before,box.X,box.Y,box.Width,box.Height,0x210)||
       Native.GetWindow(pane.Handle,3)!=Handle||DirectPane.Pinned(Handle))Hide();
 }
}
// The splash is transient, local and dismissable. It is kept below other
// windows. No foreground switch, global keyboard hook or click replay.
internal sealed class LaunchFilm:IDisposable {
 readonly CoreWebView2Environment environment;
 readonly DirectPane pane=new DirectPane(true);
 readonly Timer timeout=new Timer();
 readonly Action finished;
 readonly IntPtr host;
 readonly string page;
 readonly bool firefly;
 internal bool Completed{get;private set;}
 internal bool Shown{get;private set;}
 internal bool Aborted{get;private set;}
 internal bool Skipped{get;private set;}
 internal string Outcome{get{return Completed?"completed":Skipped?"skipped":Aborted?"interrupted":"failed";}}
 internal string Why="timeout";
 internal bool Warm{get;private set;}
 internal bool Fading{get;private set;}
 internal Action OnFade;
 internal void Skip(){if(!gone){Skipped=true;Finish();}}
 internal int[] Stats{get;private set;}
 internal Func<IntPtr> Underlay;
 IntPtr Behind{get{
    var dest=Underlay==null?IntPtr.Zero:Underlay();
    return dest!=IntPtr.Zero&&Native.GetWindow(host,3)==dest?dest:host;
 }}
 internal bool AboveHost{get{return pane.Visible&&Native.GetWindow(Behind,3)==pane.Handle;}}
 internal CoreWebView2 Page{get{return pane.link.View==null?null:pane.link.View.CoreWebView2;}}
 internal Action<CoreWebView2> OnShown;
 internal void Cancel(){Aborted=true;Dispose();}
 internal readonly Rectangle Frame;
 internal Rectangle PaneBounds{get{return pane.Bounds;}}
 internal Size VideoSurface{get{return pane.link.VideoSurface;}}
 bool gone,attaching,disposed;
 internal LaunchFilm(CoreWebView2Environment env,IntPtr anchor,Rectangle area,Action onEnd,bool isFirefly=false){
   firefly=isFirefly;page=firefly?"firefly-splash.html":"splash.html";
   environment=env;host=anchor;Frame=area;finished=onEnd;
   pane.ClickToDismiss+=Skip;
   timeout.Interval=12500;timeout.Tick+=delegate{Finish();};
 }
 internal static Rectangle BoundsFor(Rectangle client,bool isFirefly=false){
   // Use all of the target's intersection with the work area. Letterboxing
   // the native window itself exposed the host at both edges of a 16:10 panel.
   if(!isFirefly)return client;
   int w=Math.Min(client.Width,(int)(client.Height*16.0/9)),h=w*9/16;
   return new Rectangle(client.Left+(client.Width-w)/2,client.Top+(client.Height-h)/2,w,h);
 }
 internal bool Check(IntPtr anchor,Rectangle area){
   if(gone)return true;
   return host==anchor&&Frame==area&&(!pane.Visible||pane.Stack(Behind));
 }
 internal async void Start(){
   try{
     timeout.Start();
     attaching=true;
     try{await pane.Open(environment);}finally{attaching=false;if(gone&&!pane.IsDisposed)pane.Dispose();}
     if(gone)return;
     var v=pane.link.View.CoreWebView2;
     LocalPages.Setup(v,environment,page);
     v.WebMessageReceived+=delegate(object sender,CoreWebView2WebMessageReceivedEventArgs e){
        if(gone||e.Source!=LocalPages.Prefix+page)return;
        string msg;try{msg=e.TryGetWebMessageAsString();}catch(ArgumentException){return;}
        if(String.IsNullOrEmpty(msg)||msg.Length>130)return;
        if(!firefly&&msg.StartsWith("robin:display:",StringComparison.Ordinal)){
           if(!System.Text.RegularExpressions.Regex.IsMatch(msg,@"^robin:display:[0-9]{1,5}x[0-9]{1,5} viewport=[0-9]{1,5}x[0-9]{1,5}$"))return;
           if(Program.Test)Program.Log(msg);else Recovery.Note(msg);return;
        }
        if(msg.StartsWith("robin:timing:",StringComparison.Ordinal)){if(Program.Test)Program.Log(msg);else if(msg.Length<90&&System.Text.RegularExpressions.Regex.IsMatch(msg,@"^robin:timing:(stage|warm|fade) drops=[0-9]+ gap=[0-9]+ stalls=[0-9]+ elapsed=[0-9]+$"))Recovery.Note(msg);return;}
        if(msg=="robin:buffered"||msg=="robin:stream"){Program.Log(msg);return;}
        if(msg=="robin:warm"&&!firefly){
           Warm=true;Program.Log("start skin underneath logo");return;
        }
        if(msg=="robin:fade"&&!firefly&&!Fading){
           Fading=true;if(OnFade!=null)OnFade();return;
        }
        if(msg.StartsWith("robin:frames:",StringComparison.Ordinal)&&!firefly){
           var a=msg.Substring(13).Split(',');var values=new int[9];
           if(a.Length!=9)return;
           for(int i=0;i<9;i++)if(!Int32.TryParse(a[i],out values[i])||values[i]<-100||values[i]>60000)return;
           Stats=values;
           string report="video frames="+values[0]+" dropped="+values[1]+" callbacks="+values[2]+" firstMs="+values[3]+
              " maxCallbackGapMs="+values[4]+" waits="+values[5]+" durationMs="+values[6]+" warm="+values[7]+" fade="+values[8];
           if(Program.Test)Program.Log(report);else Recovery.Note(report);
           return;
        }
        if(msg.StartsWith("robin:fail-",StringComparison.Ordinal)&&!firefly){Why="video failed";Finish();return;}
        if(msg=="robin:done"){
           Completed=Shown;if(!Shown)Why="stopped before present";Program.Log(page+" robin:done");Finish();
        }};
     v.ProcessFailed+=delegate{Why="web process";Finish();};
     v.NavigationCompleted+=async delegate(object sender,CoreWebView2NavigationCompletedEventArgs e){
       if(gone)return;
       try{
         if(!e.IsSuccess){Why="navigation";Finish();return;}
         for(int i=0;i<250&&!gone;i++){
           var ready=await v.ExecuteScriptAsync("!!(window.Robin&&Robin.ready&&Robin.playing)");
           if(gone)return;
           if(ready=="true"){
             if(!Program.Test&&Native.GetForegroundWindow()!=host){Aborted=true;Finish();return;}
             if(!pane.Position(Frame,Behind)){Why="layer position";Finish();return;}
             pane.link.View.NotifyParentWindowPositionChanged();
             timeout.Stop();timeout.Interval=firefly?11200:11000;timeout.Start();Program.Log("splash displayed");
             if(!firefly){
                var actual=pane.Bounds;
                var info="movie pane="+actual.Width+"x"+actual.Height+" edges="+
                    (actual.Left-Frame.Left)+","+(actual.Top-Frame.Top)+","+(Frame.Right-actual.Right)+","+(Frame.Bottom-actual.Bottom)+
                    " surface="+VideoSurface.Width+"x"+VideoSurface.Height;
                if(Program.Test)Program.Log(info);else Recovery.Note(info);
             }
             string result=await v.ExecuteScriptAsync("!!(window.Robin&&Robin.playing&&Robin.present&&(Robin.present(),true))");
             if(gone)return;
             if(result!="true"){Why="present";Finish();return;}
             Shown=true;
             if(OnShown!=null)OnShown(v);
             return;
           }
           await Task.Delay(24);
         }
         Why="page readiness";Finish();
       }catch(Exception ex){Why=ex.GetType().Name;Finish();}
     };
     if(firefly)pane.link.View.Bounds=new Rectangle(Point.Empty,Frame.Size);
     else pane.link.PrepareVideo(Frame.Size);
     v.Navigate(LocalPages.Prefix+page);
   }catch(Exception ex){Why=ex.GetType().Name;Finish();}
 }
 void Finish(){
   if(gone)return;
   gone=true;timeout.Stop();
   if(pane.Visible)pane.Hide();
   // WebView2 forbids disposal from inside a WebMessageReceived callback.
   if(pane.IsHandleCreated&&!pane.IsDisposed){
     try{pane.BeginInvoke(new Action(delegate{Dispose();finished();}));return;}catch(InvalidOperationException){}
   }
   Dispose();finished();
 }
 public void Dispose(){
   if(disposed)return;
   disposed=true;
   gone=true;timeout.Stop();timeout.Dispose();
   if(!attaching&&!pane.IsDisposed)pane.Dispose();
 }
}
}
