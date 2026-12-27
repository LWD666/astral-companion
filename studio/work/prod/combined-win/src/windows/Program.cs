using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.IO;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Threading;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;

namespace Astral {
internal class Preferences {
 public string mode="companion",anchor="bottom",pose="signing";
 public bool visible=true,rest=false,outside=false,allowClick=true,launch=true,reduced=false;
 public bool foreground;
 public bool daylight=true;
 public bool isFirefly=false,scene=true,hourglass=true,particles=true,lights=true;
 public string theme="dark";public int depth=88;
 internal Surface.Placement layout;
 public Surface.Placement geometry{get{return layout;}}

 public int size=100,opacity=100,amount=100,offset=0,fps=30;
 internal Preferences Copy(){return (Preferences)MemberwiseClone();}
 internal void Clamp(){
   rest=false;foreground=false;layout=null;
   depth=Math.Max(10,Math.Min(100,depth));if(theme!="dark"&&theme!="light")theme="auto";
   if(pose!="song2"&&pose!="listen"&&pose!="idle"&&pose!="signing")pose="signing";
   if(mode!="focus")mode="companion";
   if(anchor!="top"&&anchor!="bottom")anchor="center";

   size=Math.Max(45,Math.Min(150,size));opacity=Math.Max(20,Math.Min(100,opacity));offset=Math.Max(0,Math.Min(110,offset));
   amount=Math.Max(0,Math.Min(130,amount));if(fps!=60)fps=30;
 }
}
internal static class Program {
 internal static string Base=AppDomain.CurrentDomain.BaseDirectory;
 internal static string Art=Path.GetFullPath(Path.Combine(Base,"web"));
 internal static string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AstralCompanion","Desktop");
 internal static string Config{get{return Path.Combine(Data,"preferences.json");}}
 internal static JavaScriptSerializer Json=new JavaScriptSerializer();
 internal static bool Test=false,LegacyDetected=false;
 internal static bool StartFirefly;
 internal const string StudioEvent=@"Local\AstralDeck-open-studio";
 internal static bool FireflyActive(){
    foreach(string key in new[]{@"Local\AstralCompanion-recovery",@"Local\AstralCompanion-follow",@"Local\AstralRobin-recovery",@"Local\AstralRobin-follow"}){
      try{
         Mutex prior;
         if(!Mutex.TryOpenExisting(key,out prior))continue;
         prior.Dispose();return true;
      }catch(UnauthorizedAccessException){return true;}catch(WaitHandleCannotBeOpenedException){return true;}
    }
    return false;
 }
 static bool Forward(){
    try{
       EventWaitHandle ev;
       if(!EventWaitHandle.TryOpenExisting(StudioEvent,out ev))return false;
       using(ev){return ev.Set();}
    }catch(UnauthorizedAccessException){return false;}
 }
 internal static void Studio(){
    using(var launch=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--studio"){
       UseShellExecute=false,WorkingDirectory=Base})){}
 }
 internal static string Proof=Path.GetFullPath(Path.Combine(Base,"proof"));
 internal static void Log(string s){
   if(Test)File.AppendAllText(Path.Combine(Proof,"native.txt"),DateTime.Now.ToString("HH:mm:ss.fff")+"  "+s+Environment.NewLine);
 }
 [STAThread] static int Main(string[] args){
   try{Native.SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{}
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   Test=args.Contains("--selftest");
   bool follow=args.Contains("--follow")||(!Test&&!args.Contains("--studio"));
   StartFirefly=Test&&args.Contains("--firefly");
   if(!Test&&args.Length<2&&!args.Contains("--on-login")&&Forward())return 0;
   if(!Test&&follow&&args.Length<2&&FireflyActive()){
     if(args.Contains("--on-login"))return 0;
     LegacyDetected=true;follow=false;
   }
   if(Test){
      Directory.CreateDirectory(Proof);
      Data=Path.GetFullPath(Path.Combine(Base,"test-profile"));
      File.WriteAllText(Path.Combine(Proof,"native.txt"),"Astral Companion · Native test"+Environment.NewLine);
      Log("test mode");
   }
   Directory.CreateDirectory(Data);
   if(!Test&&!follow&&args.Contains("--studio"))LegacyDetected=FireflyActive();
   if(follow&&!Test){
     if(args.Length==2&&args[1].StartsWith(@"Local\AstralDeck-"))Recovery.Attach(args[1]);
     else return Recovery.Run(args.Contains("--on-login"));
   }
   bool owner;
   using(var mutex=new Mutex(true,"Local\\AstralDeck-"+(Test?"qa":follow?"follow":"studio"),out owner)){
    if(!owner){
      if(!Test&&!follow)MessageBox.Show(follow?"陪伴窗已运行。请右击系统托盘中的星轨伴行图标。":"预览窗口已打开。","星轨伴行");
      return 0;
    }
    try{
      foreach(var file in new[]{"preview.html","overlay.html","splash.html","robin.mp4","common.js","firefly/preview.html","firefly/skin.js","panel.html"}){
        if(!File.Exists(Path.Combine(Art,file)))throw new FileNotFoundException("缺少 web/"+file+"。请先将 ZIP 全部解压，保留同目录的 web 文件夹。");
      }
      var view=new Surface(follow);
      Application.ThreadException+=delegate(object s,ThreadExceptionEventArgs e){view.Fail(e.Exception);};
      Application.Run(view);
    }catch(Exception ex){Log(ex.ToString());if(!Test&&!follow)MessageBox.Show(ex.Message,"Astral Companion");return 1;}
    finally{mutex.ReleaseMutex();}
   }
   return Environment.ExitCode;
 }
}
internal sealed class DummyWindow:Form {
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80|0x20;return p;}}
 public DummyWindow(){Opacity=.01;ShowInTaskbar=false;}
}
internal sealed partial class Surface:Form {
 CoreWebView2Environment environment;
 HeadSpot spot;
 LaunchFilm film;
 readonly OpeningCycle opening=new OpeningCycle();
 readonly Stopwatch startup=Stopwatch.StartNew();
 bool requestedLaunch;
 readonly Stopwatch signTime=new Stopwatch(),checkPrior=new Stopwatch();
 readonly Stopwatch seatQuiet=new Stopwatch(),seatGrowing=new Stopwatch();
 bool prior;
 
 WebView2 web;
 DirectPane plane;
 CoreWebView2 core;
 readonly Guard geometry=new Guard();
 EventWaitHandle readyFlag,painted;
 Preferences prefs;
 bool follow,ready,closing,active,locked;
 IntPtr target,simulated;
 IntPtr focusHook,displayedOn;
 Standby.Callback focusHandler;
 bool syncQueued,aligning;
 readonly Stopwatch settling=new Stopwatch();
 Rectangle destination;
 NotifyIcon tray;
 readonly System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer();
 readonly System.Windows.Forms.Timer deadline=new System.Windows.Forms.Timer();

 string state="";
 Preferences liveFrame;
 protected override bool ShowWithoutActivation{get{return follow||Program.Test;}}
 protected override CreateParams CreateParams {
   get{var p=base.CreateParams;if(follow)p.ExStyle|=0x08000000|0x80|0x20;return p;}
 }
 public Surface(bool overlay,Surface parent=null){
   follow=overlay;controller=parent;
   profiles=parent==null?Library.Load():parent.profiles;
   if(Program.StartFirefly)profiles.skin="firefly";
   prefs=profiles.Current;
   Text="星轨伴行   |   Astral Companion";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application;
   BackColor=Color.FromArgb(13,21,36);
   StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;
   var area=Screen.PrimaryScreen.WorkingArea;
   double dpi=1;
   try{dpi=Math.Max(1,Native.GetDpiForSystem()/96.0);}catch(EntryPointNotFoundException){}
   Size=new Size(Math.Min((int)(1300*dpi),(int)(area.Width*.89)),Math.Min((int)(876*dpi),(int)(area.Height*.9)));
   MinimumSize=new Size(Math.Min(Width,(int)(585*dpi)),Math.Min(Height,(int)(460*dpi)));
   if(Program.Test){StartPosition=FormStartPosition.Manual;Location=new Point(-11000,30);}
   if(follow)SetupOverlay();
   if(!overlay){web=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=Color.Transparent};Controls.Add(web);}
   if(!overlay&&Program.LegacyDetected){
      var info=new Label{Text="检测到原版正在运行，本次只打开欣赏窗。请先从原托盘退出，再启动双角色陪伴。",
         Font=new Font("Microsoft YaHei UI",10),Dock=DockStyle.Top,Height=(int)(42*dpi),
         TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.White,BackColor=Color.FromArgb(27,52,88)};
      Controls.Add(info);info.BringToFront();
      var tip=new System.Windows.Forms.Timer{Interval=9500};
      tip.Tick+=delegate{tip.Stop();tip.Dispose();info.Dispose();};tip.Start();
   }
   Shown+=async delegate{await Boot();};
   if(Program.Test){deadline.Interval=110000;deadline.Tick+=delegate{Fail(new TimeoutException("Test timeout"));};deadline.Start();}
 }
 void SetupOverlay(){
    follow=true; MinimumSize=Size.Empty;FormBorderStyle=FormBorderStyle.None;
    if(!Program.Test){
      readyFlag=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\AstralDeck-ready");
      painted=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\AstralDeck-painted");
    }
    ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(-20000,-20000,544,960);
    Opacity=0.01;plane=new DirectPane();
    if(!Program.Test)spot=new HeadSpot(HeadSign);
    tick.Interval=100;tick.Tick+=delegate{Track();};
    tray=new NotifyIcon{Icon=Icon,Text="星轨伴行 · 等待 Codex",Visible=!Program.Test};
    tray.MouseClick+=async delegate(object sender,MouseEventArgs e){
       if(e.Button==MouseButtons.Left)await TogglePanel();
    };
    RebuildMenu();
 }
 async Task Boot(){
   try{
    var options=new CoreWebView2EnvironmentOptions("--disable-background-networking --disable-component-update --no-first-run");
    var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Program.Data,"WebView2"),options);
    if(closing)return;
    if(follow){await plane.Open(env);core=plane.link.View.CoreWebView2;}
    else{await web.EnsureCoreWebView2Async(env);core=web.CoreWebView2;}
    environment=env;
    page=follow?OverlayPage:"preview.html?skin="+profiles.skin;
    LocalPages.Setup(core,env,page,delegate{return page;});
    if(!follow)web.AllowExternalDrop=false;
    await core.AddScriptToExecuteOnDocumentCreatedAsync(LocalPages.Bridge);
    if(closing)return;
    core.NavigationCompleted+=delegate(object sender,CoreWebView2NavigationCompletedEventArgs e){
       if(!e.IsSuccess&&!closing)Fail(new Exception(e.WebErrorStatus.ToString()));};
    core.ProcessFailed+=delegate(object sender,CoreWebView2ProcessFailedEventArgs e){
       if(!closing)Fail(new Exception("WebView2: "+e.ProcessFailedKind));};
    core.WebMessageReceived+=Message;
    Program.Log("WebView2 "+env.BrowserVersionString);
    core.Navigate(LocalPages.Prefix+page);
   }catch(Exception ex){Fail(ex);}
 }
async void Message(object sender,CoreWebView2WebMessageReceivedEventArgs e){
   if(closing||e.Source!=LocalPages.Prefix+page)return;
   try{
     string m;
     try{m=e.TryGetWebMessageAsString();}catch(ArgumentException){return;}
     if(String.IsNullOrEmpty(m)||m.Length>96)return;
     if(!follow&&ready&&m!="ready"&&m!="painted"&&m!="error"){
        BeginInvoke(new Action(delegate{HandleCommand(m,true);}));return;
     }
     if(m=="error")throw new Exception("无法加载本地 WebGL 2 画布。请检查显卡加速和资源完整性。");
     if(m=="ready"&&!ready){
       if(switching){FinishSwitch();return;}
       ready=true;Program.Log("ready "+(follow?"GPU overlay":"studio")+" "+profiles.skin);
       if(follow){
         if(Program.Test){await TestOverlay();}
         else{
           EnableStudioSignal();SaveProfile();RebuildMenu();target=Native.SingleClient();
           focusHandler=ForegroundChanged;
           focusHook=Standby.Watch(focusHandler);
           readyFlag.Set();Recovery.Note(focusHook!=IntPtr.Zero?"ready foreground events":"ready fallback");Track();tick.Start();
           if(prefs.visible&&target==IntPtr.Zero&&!Recovery.Managed){
             await Task.Delay(1100);
             if(!closing&&target==IntPtr.Zero&&!active&&film==null)ShowStudio();
           }
         }
       }else{
          if(controller!=null)controller.Sync();else Sync();
          if(Program.Test)await TestPreview();
       }
     }else if(m=="painted"&&follow&&active&&painted!=null){
       painted.Set();ObserveStage();if(!firstPaint){firstPaint=true;Recovery.Note("first paint");}
     }
   }catch(Exception ex){Fail(ex);}
 }
 void HeadSign(){
   if(!active||spot==null||!spot.Visible||!prefs.allowClick||film!=null||geometry.Slow||
      Native.GetForegroundWindow()!=displayedOn||!Native.Chat(displayedOn)||!clickSafe)return;
   PressSign();
 }
 void PressSign(){
   if(IsFirefly||!ready||closing||!active||film!=null){
      if(tray!=null&&!Program.Test)tray.ShowBalloonTip(2200,"晴歌 · 镜前签名","先让 Codex 保持前台并给右侧留出空白，再点签名。",ToolTipIcon.Info);
      return;
   }
   if(signTime.IsRunning&&signTime.ElapsedMilliseconds<180)return;
   signTime.Restart();if(spot!=null)spot.Hide();
   core.PostWebMessageAsJson("{\"command\":\"sign\"}");
 }
 void Configure(Preferences p){
    if(p.isFirefly){
       if(p.reduced){p.amount=0;p.particles=false;}
       core.PostWebMessageAsJson(Program.Json.Serialize(p));return;
    }
    core.PostWebMessageAsJson(Program.Json.Serialize(new {
      command="setup",options=new{active=p.visible&&!p.rest,foreground=p.foreground,fps=p.fps,
          amount=p.amount,pose=p.pose,opacity=p.opacity,scene=p.scene,depth=p.depth,daylight=p.daylight,focus=p.mode=="focus",layout=p.layout,reduced=p.reduced||(!Program.Test&&Native.ReducedMotion())}
    }));
 }
 void CloseFilm(){
    if(film==null)return;
    var temp=film;film=null;temp.Cancel();EndFilm(temp);
 }
 void EndFilm(LaunchFilm show){
    if(show.Shown||show.Completed||show.Skipped){
       opening.Presented();requestedLaunch=false;
    }else{
       opening.Retry(startup.ElapsedMilliseconds,show.Aborted);
       if(!opening.Pending&&!show.Aborted)requestedLaunch=false;
    }
    if(!Program.Test)Recovery.Note("splash "+show.Outcome+(show.Outcome=="failed"?" reason="+show.Why:"")+" elapsed="+startup.ElapsedMilliseconds);
 }
 void StartFilm(IntPtr owner,Rectangle area){
    if(!Program.Test)Recovery.Note("splash preparing "+profiles.skin+(requestedLaunch?" manual":" auto")+" elapsed="+startup.ElapsedMilliseconds);
    if(spot!=null)spot.Hide();
    // Reserve the future underlay viewport while it is still hidden. This
    // avoids a 3K WebView resize and reallocation during the logo animation.
    if(!IsFirefly&&!active&&!plane.Visible&&plane.link.View!=null&&area.Width>0&&area.Height>0){
       plane.Size=area.Size;
       plane.link.View.Bounds=new Rectangle(Point.Empty,area.Size);
       plane.link.Commit();
    }
    LaunchFilm show=null;
    show=new LaunchFilm(environment,owner,LaunchFilm.BoundsFor(area,IsFirefly),delegate{
       if(film!=show)return;
       film=null;EndFilm(show);if(!closing&&!Program.Test)Track();
    },IsFirefly);
    if(!IsFirefly)show.Underlay=delegate{
       return active&&plane.Visible&&displayedOn==owner&&plane.link.View.IsVisible?plane.Handle:IntPtr.Zero;
    };
    show.OnFade=delegate{
       var line="logo dissolve skinVisible="+(active&&plane.Visible&&displayedOn==owner)+" stacked="+show.AboveHost+" painted="+firstPaint;
       if(Program.Test)Program.Log(line);else Recovery.Note(line);
    };
    show.OnShown=delegate(CoreWebView2 v){
       // During a replay the rig may already be animating. Freeze only the
       // covered scene, keeping its last paint available for immediate skip.
       if(!IsFirefly&&active&&displayedOn==owner&&liveFrame!=null&&!liveFrame.rest&&!liveFrame.isFirefly){
          var held=liveFrame.Copy();held.rest=true;
          state="film";Configure(held);
       }
       FilmObserved(show,v);
    };
    film=show;show.Start();
 }
 bool clickSafe;
 readonly Stopwatch missing=new Stopwatch();
 // Z order is changed by Windows before our next background layout tick.
 // Reinsert this pane immediately. The callback never measures UIA, changes
 // focus, raises the client, or retains information about other windows.
 void ForegroundChanged(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint thread,uint timestamp){
    if(closing||returning||aligning||!ready||hwnd==IntPtr.Zero||hwnd!=target)return;
    if(!Program.Test&&Native.GetForegroundWindow()!=hwnd)return;
    aligning=true;
    try{
       if(active&&displayedOn==hwnd&&plane.Visible&&plane.link.View.IsVisible&&
          (Program.Test||Native.Chat(hwnd)))plane.Stack(hwnd);
       if(!syncQueued&&!Program.Test){
          syncQueued=true;
          BeginInvoke(new Action(delegate{syncQueued=false;Track();}));
       }
    }catch(InvalidOperationException){syncQueued=false;}
    finally{aligning=false;}
 }
 bool AlignOrWait(Rectangle bounds){
    if(plane.Stack(target)){settling.Reset();return true;}
    // If Windows is still moving the same unpinned client above the skin,
    // leave its last frame intact for one short transition, never over a dialog.
    if(!active||displayedOn!=target||Native.GetForegroundWindow()!=target||
       !Native.Chat(target)||DirectPane.Pinned(target)||DirectPane.Pinned(plane.Handle)||
       !plane.Visible||plane.Bounds!=bounds||!Above(target,plane.Handle))return false;
    if(!settling.IsRunning)settling.Start();
    return settling.ElapsedMilliseconds<350;
 }
 readonly Stopwatch hiddenFor=new Stopwatch(),noticeAge=new Stopwatch();
 readonly Stopwatch budgetAge=new Stopwatch();
 void UpdateBudget(){
   if(budgetAge.IsRunning&&budgetAge.ElapsedMilliseconds<12000)return;
   budgetAge.Restart();
   var low=Recovery.MemoryLow(geometry.LowMemory);
   if(low==geometry.LowMemory)return;
   geometry.LowMemory=low;
   Recovery.Note(low?"low memory: reduce load":"memory recovered: normal load");
   try{
     core.MemoryUsageTargetLevel=low?CoreWebView2MemoryUsageTargetLevel.Low:CoreWebView2MemoryUsageTargetLevel.Normal;
   }catch(NotImplementedException){}catch(System.Runtime.InteropServices.COMException){}
 }
 static void Limit(Preferences p,bool low,bool stalled,bool focused){
    if(low){p.fps=30;p.particles=false;}
    if(stalled||(low&&!focused))p.rest=true;
 }
 bool firstPaint,returning,reported;
 internal static bool ReleaseRenderer(bool hasTarget,long absentMs){
   return !hasTarget&&absentMs>=10000;
 }
 bool TryOpening(IntPtr h,int pid,Rectangle full,bool available,long now){
    if(opening.Observe(pid,prefs.launch&&prefs.visible)){
       geometry.Pause();savedScene=false;firstPaint=false;
       if(!Program.Test)Recovery.Note("client session "+profiles.skin+" auto="+opening.Pending+" reduced="+prefs.reduced+" systemReduced="+Native.ReducedMotion());
    }
    if(!opening.Due(now,full,available&&CanLaunch&&!prefs.reduced,requestedLaunch))return false;
    if(IsFirefly||displayedOn!=h){
       var hidden=prefs.Copy();hidden.visible=false;
       ApplyFrame(hidden,Rectangle.Empty,Rectangle.Empty,true);
    }
    StartFilm(h,full);return true;
 }
 void Track(){
   if(!ready||closing||returning)return;
   Recovery.Beat();
   var front=Program.Test?simulated:Native.GetForegroundWindow();
   if(!Program.Test&&target!=IntPtr.Zero&&!Native.OwnedByClient(target)){
      target=Native.SingleClient();locked=false;
   }
   if(Program.Test)target=simulated;
   else if(front!=target&&(!locked||target==IntPtr.Zero)&&Native.Chat(front)&&Native.ClientSizeOk(front))target=front;
   var h=target;
   bool candidate=Program.Test?(h!=IntPtr.Zero):Native.Chat(h);
   bool focused=front==h,focus=false;
   if(!Program.Test&&(!checkPrior.IsRunning||checkPrior.ElapsedMilliseconds>1800)){
      prior=Program.FireflyActive();checkPrior.Restart();
   }
   bool usable=candidate&&prefs.visible&&!SystemInformation.HighContrast&&!prior;
   if(film!=null){
      Native.Rect frameNow;
      if(usable&&focused&&Native.GetWindowRect(h,out frameNow)&&
          film.Check(h,LaunchFilm.BoundsFor(Rectangle.Intersect(frameNow.Area,Screen.FromHandle(h).WorkingArea),IsFirefly))){
         if(!film.Warm)return;
         // Prewarm the live skin below the logo while the video is still opaque.
      }else CloseFilm();
   }
   if(!Program.Test){
      UpdateBudget();
      if(h!=IntPtr.Zero)missing.Reset();
      else if(!missing.IsRunning)missing.Start();
      if(studio==null&&(panel==null||!panel.Visible)&&ReleaseRenderer(h!=IntPtr.Zero,missing.ElapsedMilliseconds)){
         returning=true;Environment.ExitCode=Recovery.IdleExit;
         BeginInvoke(new Action(Close));return;
      }
      int cadence=!usable?750:geometry.LowMemory?(focused?250:700):focused?125:400;
      if(tick.Interval!=cadence)tick.Interval=cadence;
   }
   // A transient, click-to-skip intro is independent of the persistent
   // character's right margin and the editor's UI Automation readiness.
   if(!Program.Test&&film==null){
      int pid=0;
      if(candidate&&Native.ClientSizeOk(h))Native.GetWindowThreadProcessId(h,out pid);
      Native.Rect hostRect;
      var full=candidate&&Native.GetWindowRect(h,out hostRect)?Rectangle.Intersect(hostRect.Area,Screen.FromHandle(h).WorkingArea):Rectangle.Empty;
      bool available=usable&&focused&&CanLaunch&&!prefs.reduced&&!Native.ReducedMotion()&&Native.ClientSizeOk(h)&&
         (panel==null||!panel.Visible)&&(tray.ContextMenuStrip==null||!tray.ContextMenuStrip.Visible);
      if(TryOpening(h,pid,full,available&&pid>0,startup.ElapsedMilliseconds))return;
   }
   if(!usable)geometry.Pause();
   var measured=usable&&!Program.Test?geometry.Read(h,destination,focused,!IsFirefly&&prefs.pose=="signing"):null;
   // If the measured content is moving, stay to the right for one complete
   // recheck cycle instead of alternating large/small on every refresh.
   if(!usable||IsFirefly||prefs.pose!="signing")seatQuiet.Reset();
   else if(measured!=null&&measured.moved)seatQuiet.Restart();
   var box=usable?Native.Fit(h,prefs,out focus,measured,Program.Test):Rectangle.Empty;
   var p=prefs.Copy();p.visible=!box.IsEmpty;p.mode=focus?"focus":"companion";p.foreground=focused;
   var bounds=box;
   Native.Rect frame;
   if(p.visible&&Native.GetWindowRect(h,out frame)){
      var area=Rectangle.Intersect(frame.Area,Screen.FromHandle(h).WorkingArea);
      bool outside=box.Left>=area.Right;
      {
         bounds=outside?box:area;
         double scale=Math.Max(1,Native.GetDpiForWindow(h)/96.0);
         var editor=measured==null?new Rectangle(area.Left+area.Width/3,area.Bottom-area.Height/7,area.Width*47/100,area.Height/12):measured.editor;
         int guard=measured==null?area.Right-area.Width/4:measured.guard;
         bool shifting=seatQuiet.IsRunning&&seatQuiet.ElapsedMilliseconds<(geometry.LowMemory?2200:1350);
         if(!outside)box=Native.Artwork(area,box,p,scale,focus,measured,shifting);
         p.layout=MapStage(bounds,box,editor,guard,scale,outside,measured==null?Rectangle.Empty:measured.popup);
         if(!IsFirefly&&measured!=null&&!outside)measured.Project(p.layout,bounds,box,scale,shifting);
      }
      SetActivity(p,focused,outside,!focused&&Native.Covered(front,bounds));
      Limit(p,geometry.LowMemory,geometry.Slow,focused);

   }else p.visible=false;
   if(!IsFirefly&&p.pose=="signing"&&active&&displayedOn==target&&!destination.IsEmpty&&
        box.Width>destination.Width*1.055)seatGrowing.Restart();
   clickSafe=!IsFirefly&&!Program.Test&&focused&&p.visible&&!p.rest&&measured!=null&&measured.Ok&&!measured.moved&&measured.popup.IsEmpty&&
        (!seatGrowing.IsRunning||seatGrowing.ElapsedMilliseconds>320)&&
        !geometry.Slow&&!measured.blocked&&prefs.allowClick&&film==null&&
        (!box.IntersectsWith(measured.editor)||(p.layout!=null&&p.layout.front!=null))&&
        !HeadSpot.Mask(box,p.pose).IntersectsWith(measured.editor)&&HeadSpot.Mask(box,p.pose).Left>=measured.guard;
   bool wasActive=active;
   ApplyFrame(p,bounds,box,candidate);
   if(film!=null&&!film.Check(h,film.Frame))CloseFilm();
   if(wasActive!=active)Sync();
   if(spot!=null){
     if(clickSafe&&active&&plane.Visible&&Native.GetForegroundWindow()==target&&
        (!signTime.IsRunning||signTime.ElapsedMilliseconds>=4300))
        spot.Align(plane,p.pose,box);
     else if(spot.Visible)spot.Hide();
   }
   if(!Program.Test&&prefs.visible){
      if(active){
         if(reported)Recovery.Note("overlay restored");
         reported=false;hiddenFor.Reset();
      }else if(!hiddenFor.IsRunning)hiddenFor.Start();
      else if(!reported&&hiddenFor.ElapsedMilliseconds>8000&&(!noticeAge.IsRunning||noticeAge.ElapsedMilliseconds>=300000)){
         reported=true;noticeAge.Restart();
         Recovery.Note("overlay paused: "+(!candidate?"client unavailable":!usable?"accessibility mode":geometry.Status));
      }
   }
 }
 static void SetActivity(Preferences p,bool focused,bool outside,bool covered){
   // The detached mode has no protected slot inside the host.
   if(focused)return;
   if(outside){p.visible=false;return;}
   p.fps=30;p.rest=covered;
 }
 void ApplyFrame(Preferences cfg,Rectangle bounds,Rectangle box,bool candidate){
   if(!cfg.visible){
     if(spot!=null&&spot.Visible)spot.Hide();
     if(active)Program.Log("hidden");
     if(painted!=null&&active)painted.Reset();
     if(plane.Visible||plane.link.View.IsVisible)plane.Suspend();
     destination=Rectangle.Empty;active=false;displayedOn=IntPtr.Zero;settling.Reset();liveFrame=null;
     if(state!="hidden"){
       tray.Text=!prefs.visible?"星轨伴行 · 已隐藏":!candidate?"星轨伴行 · 等待 Codex":"星轨伴行 · 检查右侧空间";
       state="hidden";
       Configure(cfg);
     }
     return;
   }
   // Keep the video in charge while the logo covers the stage. This copy is
   // presentation-only: the regular Track immediately after EndFilm restores
   // the saved frame rate even if the geometry remains identical.
   if(!cfg.isFirefly&&film!=null&&film.Warm){
      cfg=cfg.Copy();cfg.fps=Math.Min(cfg.fps,15);
   }
   var key=Program.Json.Serialize(cfg);
   if(active&&displayedOn==target&&bounds==plane.Bounds&&plane.Visible&&plane.link.View.IsVisible){
     if(!AlignOrWait(bounds)){cfg.visible=false;ApplyFrame(cfg,bounds,box,false);return;}
     if(state==key)return;
   }else{
     if(!plane.Position(bounds,target)){
       cfg.visible=false;ApplyFrame(cfg,bounds,box,false);return;
     }
     plane.link.View.NotifyParentWindowPositionChanged();
     settling.Reset();
   }
   destination=box;active=true;displayedOn=target;
   tray.Text=SkinCaption+" · "+(cfg.mode=="focus"?"专注":"动态陪伴")+"  ·  "+cfg.fps+" FPS";
   state=key;liveFrame=cfg.Copy();
   plane.Alpha(100);Configure(cfg);
 }
 void Changed(){
    SaveProfile();Sync();if(!follow)return;
    if(!Program.Test){Track();BeginInvoke(new Action(RebuildMenu));}
 }
 ToolStripMenuItem Item(ToolStripItemCollection items,string text,bool check,Action action){
    var m=new ToolStripMenuItem(text);m.Checked=check;
    m.Click+=delegate{action();};items.Add(m);return m;
 }
 void Selector(ToolStripItemCollection c,string label,string[] labels,int[] vals,int selected,Action<int> set){
   var m=Item(c,label,false,delegate{});
   for(int j=0;j<vals.Length;j++){
      int v=vals[j];Item(m.DropDownItems,labels==null?v.ToString():labels[j],selected==v,delegate{set(v);Changed();});
   }
 }
 void RebuildMenu(){
   var old=tray.ContextMenuStrip;
   var menu=new ContextMenuStrip();var it=menu.Items;
   Item(it,"快捷控制",false,async delegate{await TogglePanel();});
   Item(it,"打开独立欣赏窗",false,ShowStudio);
   it.Add(new ToolStripSeparator());
   Item(it,"知更鸟 · 晴歌",!IsFirefly,delegate{Switch("robin");}).Enabled=ready;
   Item(it,"流萤 · 末光",IsFirefly,delegate{Switch("firefly");}).Enabled=ready;
   if(!IsFirefly){
      Item(it,"海滩庆典背景",prefs.scene,delegate{prefs.scene=!prefs.scene;Changed();});
      Item(it,"浅色界面优化",prefs.daylight,delegate{prefs.daylight=!prefs.daylight;Changed();});
      Selector(it,"背景浓度 (%)",null,new[]{30,50,70,88,100},prefs.depth,v=>prefs.depth=v);
      Item(it,"镜前签名",false,PressSign);
      Item(it,"点按角色签名",prefs.allowClick,delegate{prefs.allowClick=!prefs.allowClick;Changed();});
      string[] poses={"signing","idle","listen","song2"};
      Selector(it,"常驻姿态",new[]{"镜前签名","扶镜回望","侧耳听海","举麦邀唱"},new[]{0,1,2,3},Array.IndexOf(poses,prefs.pose),v=>prefs.pose=poses[v]);
   }else{
      string[] themes={"auto","light","dark"};
      Selector(it,"主题",new[]{"跟随系统","黎明","星夜"},new[]{0,1,2},Array.IndexOf(themes,prefs.theme),v=>prefs.theme=themes[v]);
      Item(it,"星空与湖面",prefs.scene,delegate{prefs.scene=!prefs.scene;Changed();});
      Selector(it,"背景浓度 (%)",null,new[]{30,50,70,88,100},prefs.depth,v=>prefs.depth=v);
      Item(it,"沙漏与星砂",prefs.hourglass,delegate{prefs.hourglass=!prefs.hourglass;Changed();});
      Item(it,"星尘",prefs.particles,delegate{prefs.particles=!prefs.particles;Changed();});
      Item(it,"微光",prefs.lights,delegate{prefs.lights=!prefs.lights;Changed();});
   }
   Item(it,"重播开屏",false,Replay).Enabled=CanLaunch;
   Item(it,"启动时播放开屏",prefs.launch,delegate{prefs.launch=!prefs.launch;if(!prefs.launch)opening.Pending=false;Changed();}).Enabled=CanLaunch;
   it.Add(new ToolStripSeparator());
   Item(it,"显示陪伴层",prefs.visible,delegate{prefs.visible=!prefs.visible;Changed();});
   Item(it,"陪伴",prefs.mode=="companion",delegate{prefs.mode="companion";prefs.visible=true;Changed();});
   Item(it,"专注",prefs.mode=="focus",delegate{prefs.mode="focus";prefs.visible=true;Changed();});
   Item(it,"减少动态效果",prefs.reduced,delegate{prefs.reduced=!prefs.reduced;Changed();});
   Item(it,"有空间时优先停靠在窗外",prefs.outside,delegate{prefs.outside=!prefs.outside;Changed();});
    Item(it,"锁定下次激活的 Codex 窗口",locked,delegate{locked=!locked;target=IntPtr.Zero;Changed();});
   Selector(it,"大小 (%)",null,new[]{55,75,100,125,150},prefs.size,v=>prefs.size=v);
   Selector(it,"不透明度 (%)",null,new[]{40,60,80,90,100},prefs.opacity,v=>prefs.opacity=v);
   Selector(it,"动作幅度 (%)",null,new[]{0,40,65,85,100,130},prefs.amount,v=>prefs.amount=v);
   Selector(it,"靠右边距 (px)",null,new[]{0,12,30,60},prefs.offset,v=>prefs.offset=v);
   string[] anchors={"top","center","bottom"};
   Selector(it,"高度",new[]{"上","中","下"},new[]{0,1,2},Array.IndexOf(anchors,prefs.anchor),v=>prefs.anchor=anchors[v]);
   Selector(it,"帧率",null,new[]{30,60},prefs.fps,v=>prefs.fps=v);
   it.Add(new ToolStripSeparator());
   Item(it,"当前角色恢复默认",false,ResetCurrent);
   Item(it,"退出陪伴",false,delegate{Recovery.Note("tray quit");Recovery.Quit();Close();});
   tray.ContextMenuStrip=menu;if(old!=null)old.Dispose();
 }
 internal void Fail(Exception ex){
   if(closing)return;
   Program.Log(ex.ToString());Environment.ExitCode=1;
   if(!Program.Test&&follow){Recovery.Note("failure "+ex.GetType().Name);BeginInvoke(new Action(Close));return;}
   if(!Program.Test)MessageBox.Show("请确认系统已安装 Microsoft Edge WebView2 Runtime。\n"+ex.Message,"星轨伴行 · 启动提示");
   Close();
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
    if(follow&&!Program.Test&&(e.CloseReason==CloseReason.WindowsShutDown||Environment.ExitCode==0))Recovery.Quit();
    closing=true;deadline.Stop();tick.Stop();
    if(focusHook!=IntPtr.Zero){Standby.UnhookWinEvent(focusHook);focusHook=IntPtr.Zero;}
    GC.KeepAlive(focusHandler);
    ReleaseUi();CloseFilm();if(spot!=null)spot.Dispose();
    if(tray!=null){tray.Visible=false;tray.Dispose();}
    if(readyFlag!=null){readyFlag.Reset();readyFlag.Dispose();}
    if(painted!=null)painted.Dispose();
    if(plane!=null)plane.Dispose();
    if(web!=null)web.Dispose();base.OnFormClosing(e);
 }



 static bool Above(IntPtr high,IntPtr low){
    for(int i=0;i<512&&low!=IntPtr.Zero;i++){low=Native.GetWindow(low,3);if(low==high)return true;}
    return false;
 }
}
}
