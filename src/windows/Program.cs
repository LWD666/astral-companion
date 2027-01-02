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
 public string mode="companion",anchor="bottom",theme="dark";
 public Surface.Placement geometry;
 public int depth=88;
 public bool scene=true,rest=false;
 public bool visible=true,lights=true,particles=true,outside=false,hourglass=true;
 public int size=100,opacity=100,amount=100,offset=0,fps=60;
 internal Preferences Copy(){return (Preferences)MemberwiseClone();}
 internal void Clamp(){
   geometry=null;rest=false;
   depth=Math.Max(10,Math.Min(100,depth));
   if(mode!="focus")mode="companion";
   if(anchor!="top"&&anchor!="bottom")anchor="center";
   if(theme!="light"&&theme!="dark")theme="auto";
   size=Math.Max(45,Math.Min(150,size));opacity=Math.Max(20,Math.Min(100,opacity));offset=Math.Max(0,Math.Min(110,offset));
   amount=Math.Max(0,Math.Min(130,amount));if(fps!=60)fps=30;
 }
}
internal static class Program {
 internal static string Base=AppDomain.CurrentDomain.BaseDirectory;
 internal static string Art=Path.GetFullPath(Path.Combine(Base,"web"));
 internal static string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AstralCompanion","Firefly");
 internal static string Config{get{return Path.Combine(Data,"preferences.json");}}
 internal static JavaScriptSerializer Json=new JavaScriptSerializer();
 internal static bool Test=false,Bench=false,LongTest=false;
 internal static string Proof=Path.GetFullPath(Path.Combine(Base,"proof"));
 internal static void Log(string s){
   if(Test)File.AppendAllText(Path.Combine(Proof,"native.txt"),DateTime.Now.ToString("HH:mm:ss.fff")+"  "+s+Environment.NewLine);
 }
 internal static Preferences Read(){
   try{
     string src=Config;
     var obj=Json.Deserialize<Preferences>(File.ReadAllText(src));obj.Clamp();return obj;
   }
   catch{return new Preferences();}
 }
 internal static void Save(Preferences p){
   if(Test)return;
   var tmp=Config+".tmp";File.WriteAllText(tmp,Json.Serialize(p));
   for(int i=0;i<5;i++){
     try{if(File.Exists(Config))File.Replace(tmp,Config,null);else File.Move(tmp,Config);return;}
     catch(IOException){Thread.Sleep(35*(i+1));}
   }
   throw new IOException("未能保存本机设置");
 }
 [STAThread] static int Main(string[] args){
   try{Native.SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{}
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   Test=args.Contains("--selftest");Bench=Test&&args.Contains("--pacing");LongTest=Bench&&args.Contains("--long");
   bool follow=args.Contains("--follow")||(!Test&&!args.Contains("--studio"));
   if(Test){
      Directory.CreateDirectory(Proof);
      Data=Path.GetFullPath(Path.Combine(Base,"test-profile"));
      File.WriteAllText(Path.Combine(Proof,"native.txt"),"Astral Companion · Native test"+Environment.NewLine);
      Log("test mode");
   }
   Directory.CreateDirectory(Data);
   if(follow&&!Test){
     if(args.Length==2&&args[1].StartsWith(@"Local\Astral-"))Recovery.Attach(args[1]);
     else return Recovery.Run(args.Contains("--on-login"));
   }
   bool owner;
   using(var mutex=new Mutex(true,"Local\\AstralCompanion-"+(Test?"qa":follow?"follow":"studio"),out owner)){
    if(!owner){
      if(!Test&&!follow)MessageBox.Show(follow?"陪伴窗已运行。请右击系统托盘中的星轨伴行图标。":"预览窗口已打开。","星轨伴行");
      return 0;
    }
    try{
      foreach(var file in new[]{"preview.html","skin.js","engine.js","hour.js","motion.js","wings.js","ambient.js","settings.js","preview.js","preview.css","settings.css","mark.png"}){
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
internal sealed class Surface:Form {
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
 protected override bool ShowWithoutActivation{get{return follow||Program.Test;}}
 protected override CreateParams CreateParams {
   get{var p=base.CreateParams;if(follow)p.ExStyle|=0x08000000|0x80|0x20;return p;}
 }
 public Surface(bool overlay){
   follow=overlay;prefs=Program.Test?new Preferences():Program.Read();
   Text="星轨伴行 · 流萤 · 末光   |   Astral Companion";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application;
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
   Shown+=async delegate{await Boot();};
   if(Program.Test){deadline.Interval=Program.Bench?230000:55000;deadline.Tick+=delegate{Fail(new TimeoutException("Test timeout"));};deadline.Start();}
 }
 void SetupOverlay(){
    follow=true; MinimumSize=Size.Empty;FormBorderStyle=FormBorderStyle.None;
    if(!Program.Test){
      readyFlag=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\AstralCompanion-ready");
      painted=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\AstralCompanion-painted");
    }
    ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(-20000,-20000,544,960);
    Opacity=0.01;plane=new DirectPane();tick.Interval=100;tick.Tick+=delegate{Track();};
    tray=new NotifyIcon{Icon=Icon,Text="星轨伴行 · 等待 Codex",Visible=!Program.Test};
    tray.DoubleClick+=delegate{prefs.visible=!prefs.visible;Changed();};
    RebuildMenu();
 }
 async Task Boot(){
   try{
    var options=new CoreWebView2EnvironmentOptions("--disable-background-networking --disable-component-update --no-first-run");
    var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Program.Data,"WebView2"),options);
    if(closing)return;
    if(follow){await plane.Open(env);core=plane.link.View.CoreWebView2;}
    else{await web.EnsureCoreWebView2Async(env);core=web.CoreWebView2;}
    var s=core.Settings;s.AreDefaultContextMenusEnabled=false;s.AreDevToolsEnabled=false;
    s.AreBrowserAcceleratorKeysEnabled=false;s.AreDefaultScriptDialogsEnabled=false;s.AreHostObjectsAllowed=false;
    s.IsStatusBarEnabled=false;s.IsZoomControlEnabled=false;
    core.NewWindowRequested+=delegate(object sender,CoreWebView2NewWindowRequestedEventArgs e){e.Handled=true;};
    core.PermissionRequested+=delegate(object sender,CoreWebView2PermissionRequestedEventArgs e){e.State=CoreWebView2PermissionState.Deny;};
    core.SetVirtualHostNameToFolderMapping("companion.invalid",Program.Art,CoreWebView2HostResourceAccessKind.DenyCors);
    core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
    core.WebResourceRequested+=delegate(object sender,CoreWebView2WebResourceRequestedEventArgs e){
       if(!e.Request.Uri.StartsWith("https://companion.invalid/",StringComparison.OrdinalIgnoreCase)&&
          !e.Request.Uri.StartsWith("data:image/png;",StringComparison.OrdinalIgnoreCase)&&
          !e.Request.Uri.StartsWith("data:image/webp;",StringComparison.OrdinalIgnoreCase))
          e.Response=env.CreateWebResourceResponse(null,403,"Local only","Content-Type: text/plain");
    };
    core.NavigationStarting+=delegate(object sender,CoreWebView2NavigationStartingEventArgs e){
       if(!e.Uri.StartsWith("https://companion.invalid/preview.html",StringComparison.Ordinal))e.Cancel=true;};
    core.NavigationCompleted+=delegate(object sender,CoreWebView2NavigationCompletedEventArgs e){
       if(!e.IsSuccess&&!closing)Fail(new Exception(e.WebErrorStatus.ToString()));};
    core.ProcessFailed+=delegate(object sender,CoreWebView2ProcessFailedEventArgs e){
       if(!closing)Fail(new Exception("WebView2: "+e.ProcessFailedKind));};
    core.WebMessageReceived+=Message;
    Program.Log("WebView2 "+env.BrowserVersionString);
    core.Navigate("https://companion.invalid/preview.html"+(follow?"?overlay":""));
   }catch(Exception ex){Fail(ex);}
 }
async void Message(object sender,CoreWebView2WebMessageReceivedEventArgs e){
   if(closing||!e.Source.StartsWith("https://companion.invalid/preview.html",StringComparison.Ordinal))return;
   try{
     var m=e.TryGetWebMessageAsString();
     if(m=="error")throw new Exception("无法加载本地 WebGL 2 画布。请检查显卡加速和资源完整性。");
     if(m=="ready"){
       ready=true;Program.Log("ready "+(follow?"GPU overlay":"studio"));
       if(follow){
         if(Program.Bench)await BenchOverlay();else if(Program.Test){await TestOverlay();}
         else{
           target=Native.SingleClient();
           focusHandler=ForegroundChanged;
           focusHook=Standby.Watch(focusHandler);
           readyFlag.Set();Recovery.Note(focusHook!=IntPtr.Zero?"ready foreground events":"ready fallback");Track();tick.Start();
           if(prefs.visible&&!active&&!SystemInformation.HighContrast&&!File.Exists(Program.Config)&&!Recovery.Managed){
             await Task.Delay(1600);
             if(!closing&&prefs.visible&&!active&&!File.Exists(Program.Config)){
               Program.Save(prefs);
               tray.ShowBalloonTip(6500,"星轨伴行 · 流萤","当前没有可用的 Codex 区域，先打开独立欣赏窗。关闭欣赏窗后仍会跟随 Codex。右击托盘图标可退出。",ToolTipIcon.Info);
               Process.Start(Application.ExecutablePath,"--studio");
             }
           }
         }
       }else if(Program.Test)await TestPreview();
     }else if(m=="painted"&&follow&&active&&painted!=null){
       painted.Set();if(!firstPaint){firstPaint=true;Recovery.Note("first paint");}
     }
   }catch(Exception ex){Fail(ex);}
 }
 internal sealed class Placement {
   public int[] client,actor,composer,popup;
   public int protectedRight;
   public bool external;
   public double scale;
 }
 static Placement MapStage(Rectangle client,Rectangle box,Rectangle input,int keep,double scale,bool external,Rectangle menu){
   return new Placement{
    client=new[]{client.Width,client.Height},actor=new[]{box.X-client.Left,box.Y-client.Top,box.Width,box.Height},
    composer=new[]{input.Left-client.Left,input.Top-client.Top,input.Right-client.Left,input.Bottom-client.Top},
    scale=scale,protectedRight=keep-client.Left,external=external,
    popup=menu.IsEmpty?null:new[]{menu.Left-client.Left,menu.Top-client.Top,menu.Right-client.Left,menu.Bottom-client.Top}
   };
 }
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
 bool firstPaint,returning,reported;
 internal static bool ReleaseRenderer(bool hasTarget,long absentMs){
   return !hasTarget&&absentMs>=10000;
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
   bool usable=candidate&&prefs.visible&&!SystemInformation.HighContrast;
   if(!Program.Test){
      if(h!=IntPtr.Zero)missing.Reset();
      else if(!missing.IsRunning)missing.Start();
      if(ReleaseRenderer(h!=IntPtr.Zero,missing.ElapsedMilliseconds)){
         returning=true;Environment.ExitCode=Recovery.IdleExit;
         BeginInvoke(new Action(Close));return;
      }
      int cadence=!usable?750:focused?125:400;
      if(tick.Interval!=cadence)tick.Interval=cadence;
   }
   if(!usable)geometry.Pause();
   var measured=usable&&!Program.Test?geometry.Read(h,destination,focused):null;
   var box=usable?Native.Fit(h,prefs,out focus,measured,Program.Test):Rectangle.Empty;
   var p=prefs.Copy();p.visible=!box.IsEmpty;p.mode=focus?"focus":"companion";
   var bounds=Rectangle.Empty;
   Native.Rect frame;
   if(p.visible&&Native.GetWindowRect(h,out frame)){
      var area=Rectangle.Intersect(frame.Area,Screen.FromHandle(h).WorkingArea);
      bool outside=box.Left>=area.Right;
      bounds=outside?box:area;
      double dpi=Math.Max(1,Native.GetDpiForWindow(h)/96.0);
      var editor=measured==null?new Rectangle(area.Left+area.Width/3,area.Bottom-area.Height/7,area.Width*47/100,area.Height/12):measured.editor;
      int guard=measured==null?area.Right-area.Width/4:measured.guard;
      p.geometry=MapStage(bounds,box,editor,guard,dpi,outside,measured==null?Rectangle.Empty:measured.popup);
      SetActivity(p,focused,outside,!focused&&Native.Covered(front,bounds));
   }else p.visible=false;
   ApplyFrame(p,bounds,box,candidate);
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
     if(active)Program.Log("hidden");
     if(painted!=null&&active)painted.Reset();
     if(plane.Visible||plane.link.View.IsVisible)plane.Suspend();
     destination=Rectangle.Empty;active=false;displayedOn=IntPtr.Zero;settling.Reset();
     if(state!="hidden"){
       tray.Text=!prefs.visible?"星轨伴行 · 已隐藏":!candidate?"星轨伴行 · 等待 Codex":"星轨伴行 · 检查右侧空间";
       state="hidden";
       plane.link.View.CoreWebView2.PostWebMessageAsJson(Program.Json.Serialize(cfg));
     }
     return;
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
   tray.Text="星轨伴行 · "+(cfg.mode=="focus"?"专注":"动态陪伴")+"  ·  "+cfg.fps+" FPS";
   state=key;
   plane.link.View.CoreWebView2.PostWebMessageAsJson(key);
 }
 async Task InspectTiming(){
   if(!ready||closing){MessageBox.Show("请先让 Codex 回到前台。","星轨伴行 · 渲染状态");return;}
   try{
    string json=await plane.link.View.CoreWebView2.ExecuteScriptAsync("presentation.stats()");
    var q=Program.Json.Deserialize<Dictionary<string,object>>(json);
    MessageBox.Show("近期平均 "+q["cadence"]+" FPS  ·  目标 "+q["cap"]+" FPS\n最近 "+q["interv"]+" 个帧间隔中，95% 不超过 "+q["p95"]+" 毫秒。\n超过 50 毫秒的间隔有 "+q["over50"]+" 个。\n\nGPU 直接合成，统计来自星轨伴行画布，包含的只是绘制时间。","星轨伴行 · 本机渲染状态");
   }catch(Exception){MessageBox.Show("请保持客户端在前台几秒再试。","星轨伴行");}
 }

 void Changed(){
    prefs.Clamp();Program.Save(prefs);Track();BeginInvoke(new Action(RebuildMenu));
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
   Item(it,"显示陪伴层",prefs.visible,delegate{prefs.visible=!prefs.visible;Changed();});
   Item(it,"陪伴",prefs.mode=="companion",delegate{prefs.mode="companion";prefs.visible=true;Changed();});
   Item(it,"专注",prefs.mode=="focus",delegate{prefs.mode="focus";prefs.visible=true;Changed();});
   Item(it,"打开独立欣赏窗",false,delegate{Process.Start(Application.ExecutablePath,"--studio");});
   Item(it,"星空与湖面",prefs.scene,delegate{prefs.scene=!prefs.scene;Changed();});
   Selector(it,"背景浓度 (%)",null,new[]{30,50,70,88,100},prefs.depth,v=>prefs.depth=v);
   Item(it,"沙漏与星砂",prefs.hourglass,delegate{prefs.hourglass=!prefs.hourglass;Changed();});
   it.Add(new ToolStripSeparator());
   Item(it,"有空间时优先停靠在窗外",prefs.outside,delegate{prefs.outside=!prefs.outside;Changed();});
    Item(it,"锁定下次激活的 Codex 窗口",locked,delegate{locked=!locked;target=IntPtr.Zero;Changed();});
   Selector(it,"大小 (%)",null,new[]{55,75,100,125,150},prefs.size,v=>prefs.size=v);
   Selector(it,"不透明度 (%)",null,new[]{40,60,80,90,100},prefs.opacity,v=>prefs.opacity=v);
   Selector(it,"动作幅度 (%)",null,new[]{0,40,65,85,100,130},prefs.amount,v=>prefs.amount=v);
   Selector(it,"靠右边距 (px)",null,new[]{0,12,30,60},prefs.offset,v=>prefs.offset=v);
   string[] anchors={"top","center","bottom"},themes={"auto","light","dark"};
   Selector(it,"高度",new[]{"上","中","下"},new[]{0,1,2},Array.IndexOf(anchors,prefs.anchor),v=>prefs.anchor=anchors[v]);
   Selector(it,"主题",new[]{"跟随系统","浅色","深色"},new[]{0,1,2},Array.IndexOf(themes,prefs.theme),v=>prefs.theme=themes[v]);
   Selector(it,"帧率",null,new[]{30,60},prefs.fps,v=>prefs.fps=v);
   Item(it,"星尘",prefs.particles,delegate{prefs.particles=!prefs.particles;Changed();});
   Item(it,"微光",prefs.lights,delegate{prefs.lights=!prefs.lights;Changed();});
   it.Add(new ToolStripSeparator());
    Item(it,"查看帧率与停顿",false,async delegate{await InspectTiming();});
   Item(it,"恢复默认",false,delegate{prefs=new Preferences();Changed();});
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
    if(tray!=null){tray.Visible=false;tray.Dispose();}
    if(readyFlag!=null){readyFlag.Reset();readyFlag.Dispose();}
    if(painted!=null)painted.Dispose();
    if(plane!=null)plane.Dispose();
    if(web!=null)web.Dispose();base.OnFormClosing(e);
 }


 internal static void Require(bool ok,string label){
   Program.Log(label+": "+(ok?"OK":"FAIL"));if(!ok)throw new Exception(label);
 }
 async Task TestPreview(){
    Program.Log("preview client "+ClientSize);
    var skin=await web.CoreWebView2.ExecuteScriptAsync("AstralName==='流萤 · 末光' && AstralRig.parts.length===54 && AstralGlass.wings.layers.length===7 && !!preview.stage.hour && !!preview.stage.wings");
    Require(skin=="true","Firefly runtime and effects");
    await Task.Delay(4550);
    string result=await web.CoreWebView2.ExecuteScriptAsync("[document.body.dataset.ready,preview.stage.frames,preview.stage.gl.getError()]");
    Program.Log("js state / frames / glError "+result);
    Require(result.Contains("true")&&result.EndsWith(",0]"),"JS ready and no WebGL error");
    using(var ms=new MemoryStream()){
      await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,ms);
      ms.Position=0;
      using(var b=new Bitmap(ms)){
        int n;int colors=PixelTest.Count(b,out n);Program.Log("CapturePreview distinct "+colors);
        Require(colors>300,"WebView pixels");b.Save(Path.Combine(Program.Proof,"Windows-Studio.png"),ImageFormat.Png);
      }
    }
    using(var native=new Bitmap(Width,Height)){
      bool captured;
      using(var g=Graphics.FromImage(native)){var dc=g.GetHdc();captured=Native.PrintWindow(Handle,dc,2);g.ReleaseHdc(dc);}
      int n;int colors=PixelTest.Count(native,out n);Program.Log("PrintWindow distinct "+colors);
      if(captured&&colors>300)native.Save(Path.Combine(Program.Proof,"Windows-Form.png"),ImageFormat.Png);
      Require(captured&&colors>300,"WinForms pixels");
    }
    Hide();Require(!Visible,"Hide");Show();Require(Visible,"Show");
    await Task.Delay(280); Program.Log("PASS studio");Close();
 }
async Task<string> Timing(){
   return await plane.link.View.CoreWebView2.ExecuteScriptAsync("JSON.stringify(presentation.stats())")
        .ContinueWith(a=>Program.Json.Deserialize<string>(a.Result));
 }
 async Task CheckCanvas(string tag){
    using(var ms=new MemoryStream()){
      // Only this program's transparent WebView. There is no window capture here.
      await plane.link.View.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,ms);
      ms.Position=0;
      using(var b=new Bitmap(ms)){
        int count;int colors=PixelTest.Count(b,out count);
        Program.Log(tag+" WebView size "+b.Size+" colors "+colors+" nonempty samples "+count);
        b.Save(Path.Combine(Program.Proof,tag+".png"),ImageFormat.Png);
        Require(colors>=200,"WebGL pixels");
      }
    }
 }
async Task BenchOverlay(){
    // Synthetic 2x geometry. Offscreen; no application discovery, user input, or screen capture.
    var scene=new Rectangle(-18600,20,3072,1824);
    var actor=new Rectangle(scene.Right-1006,scene.Bottom-1029,995,955);
    var editor=new Rectangle(scene.Left+1114,scene.Bottom-200,1425,80);
    var test=new Preferences{theme="dark",geometry=MapStage(scene,actor,editor,2586+scene.Left,2,false,Rectangle.Empty)};
    int secs=Program.LongTest?90:25;
    int n=0;
    foreach(int fps in new int[]{30,60,0,60}){
      string tag=(++n==4)?"restored":fps==0?"suspended":fps.ToString();
      test.fps=fps>0?fps:60;test.visible=fps>0;
      ApplyFrame(test,scene,actor,true);await Task.Delay(2100);
      await core.ExecuteScriptAsync("presentation.resetStats()");
      var count=Program.Json.Deserialize<Dictionary<string,object>>(await Timing());
      int initial=Convert.ToInt32(count["frames"]);
      var tm=Stopwatch.StartNew();
      int duration=n==4?12:fps==0?9:fps==30?27:secs;
      Program.Log("PHASE "+tag+" "+initial);
      await Task.Delay(duration*1000);
      string json=await Timing();double elapsed=tm.Elapsed.TotalSeconds;
      var stats=Program.Json.Deserialize<Dictionary<string,object>>(json);
      int measured=Convert.ToInt32(stats["frames"])-initial;
      Program.Log("RESULT "+tag+" "+measured+" "+elapsed.ToString(System.Globalization.CultureInfo.InvariantCulture)+" "+json);
      Require(fps==0?measured==0:measured>5,"frame delivery "+tag);
    }
    Program.Log("PASS GPU pacing");Close();
 }


 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 void CheckActivation(Form sample,Rectangle scene,Rectangle actor,Preferences test){
    int hides=0,covered=0;
    EventHandler visibility=delegate{if(!plane.Visible)hides++;};
    plane.VisibleChanged+=visibility;
    var watch=Stopwatch.StartNew();
    for(int i=0;i<12;i++){
       // Only the synthetic, offscreen client moves. NOACTIVATE | NOSIZE | NOMOVE.
       if(!SetWindowPos(sample.Handle,IntPtr.Zero,0,0,0,0,0x213))throw new Exception("test order");
       if(Above(sample.Handle,plane.Handle))covered++;
       ForegroundChanged(IntPtr.Zero,3,sample.Handle,0,0,0,0);
       if(Native.GetWindow(sample.Handle,3)!=plane.Handle||!plane.Visible||!plane.link.View.IsVisible||
          DirectPane.Pinned(plane.Handle)||Native.GetForegroundWindow()==plane.Handle)
          throw new Exception("foreground ordering");
       ApplyFrame(test,scene,actor,true);
    }
    plane.VisibleChanged-=visibility;
    Program.Log("synthetic raises="+covered+" hides="+hides+" loop ms="+watch.ElapsedMilliseconds);
    Require(covered==12&&hides==0,"12 returns restored without hiding or pinning");
 }
 async Task CheckThumbnailRow(Form sample,Rectangle scene,Rectangle actor,Rectangle editor,Preferences test){
    var client=new Rectangle(-14800,40,3072,1824);
    var row=new Rectangle(client.Left+2547,client.Top+524,557,164);
    int top=client.Top+574,bottom=client.Top+1750;
    Native.AvoidEdge(row,2,ref top,ref bottom);
    var body=new Rectangle(client.Right-953,bottom-906,943,906);
    Require(body.Top>=top&&!body.IntersectsWith(row),"thumbnail row clears actor");
    var input=new Rectangle(client.Left+1114,client.Top+1624,1425,80);
    var cfg=new Preferences{rest=true,geometry=MapStage(client,body,input,client.Left+2585,2,false,Rectangle.Empty)};
    ApplyFrame(cfg,client,body,true);await Task.Delay(850);
    Require(plane.Region==null&&plane.Visible&&plane.Bounds==client,"full native pane, no rectangular exclusion");
    using(var stream=new MemoryStream()){
       await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,stream);
       stream.Position=0;
       using(var img=new Bitmap(stream)){
          Require(img.Size==client.Size,"3072 x 1824 composition");
          int samples=0,transparent=0;
          var colors=new HashSet<int>();
          // Regression fixture for a clipped thumbnail strip at 200% scaling.
          for(int x=2543;x<3072;x+=8)for(int y=520;y<692;y+=8){
             var c=img.GetPixel(x,y);
             samples++;if(c.A==0)transparent++;colors.Add(c.ToArgb());
          }
          Program.Log("thumbnail strip samples="+samples+" transparent="+transparent+" colors="+colors.Count);
          Require(transparent==0&&colors.Count>10,"continuous sky behind clipped thumbnails");
       }
    }
    ApplyFrame(test,scene,actor,true);await Task.Delay(360);
    Require(plane.Region==null&&plane.Visible&&plane.Bounds==scene,"no residual clip after scrolling");
    CheckActivation(sample,scene,actor,test);
 }
 async Task TestStack(Form sample,Rectangle scene,Rectangle actor,Rectangle editor,Preferences test){
    Require(!DirectPane.Pinned(plane.Handle)&&Native.GetWindow(sample.Handle,3)==plane.Handle,"normal z-order above client");
    var guard=new Guard();
    var good=new Clearance{owner=sample.Handle,window=scene,editor=editor,guard=scene.Left+1277,reason="ready"};
    guard.Snapshot(sample.Handle,scene,true);guard.Accept(good);
    guard.Accept(null);
    Require(guard.Snapshot(sample.Handle,scene,true)==good,"short geometry miss retained");
    using(var other=new DummyWindow()){
       other.StartPosition=FormStartPosition.Manual;other.Bounds=new Rectangle(scene.X+900,scene.Y+260,510,460);other.Show();
       // Other applications may legitimately change focus during an offscreen test.
       // Observe activation of our own pane instead of freezing the desktop.
       bool stoleFocus=false;
       EventHandler activation=delegate{stoleFocus=true;};
       plane.Activated+=activation;
       var n=plane.Handle;
       for(int i=0;i<30;i++){
         SetActivity(test,false,false,false);ApplyFrame(test,scene,actor,true);
         if(!plane.Visible||Native.GetForegroundWindow()==n||Native.GetWindow(sample.Handle,3)!=n||!plane.link.View.IsVisible||
            !Above(other.Handle,n)||DirectPane.Pinned(n)||guard.Snapshot(sample.Handle,scene,false)!=good)
           throw new Exception("z order under foreground window");
         await Task.Delay(105);
       }
       plane.Activated-=activation;
       Require(plane.Handle==n&&plane.Visible&&!stoleFocus&&Native.GetForegroundWindow()!=n,"second window above skin; no activation; 30 polls");
       SetActivity(test,false,false,true);ApplyFrame(test,scene,actor,true);await Task.Delay(320);
       var frozen=await Timing();await Task.Delay(480);Require(frozen==await Timing()&&plane.Visible,"covered retains last pose");
       test.rest=false;test.fps=60;SetActivity(test,true,false,false);
       other.Close();ApplyFrame(test,scene,actor,true);await Task.Delay(420);
       Require(plane.Visible&&await Timing()!=frozen&&guard.Snapshot(sample.Handle,scene,true)==good,"focus restored and frames advancing");
    }
    using(var menu=new DummyWindow()){
       menu.Owner=sample;menu.StartPosition=FormStartPosition.Manual;menu.Bounds=new Rectangle(scene.X+936,scene.Y+332,275,230);menu.Show();
       ApplyFrame(test,scene,actor,true);await Task.Delay(180);
       Require(plane.Visible&&Above(menu.Handle,plane.Handle)&&Above(plane.Handle,sample.Handle),"owned popup above companion");
       menu.Close();
    }
    var dialog=new Clearance{owner=sample.Handle,window=scene,blocked=true,reason="dialog"};
    guard.Accept(dialog);
    Require(guard.Snapshot(sample.Handle,scene,true)==null,"confirmed obstruction invalidates geometry");
    guard.Accept(good);
    Require(guard.Snapshot(sample.Handle,actor,false)==null,"resized inactive client invalidates geometry");
 }
 static bool Above(IntPtr high,IntPtr low){
    for(int i=0;i<512&&low!=IntPtr.Zero;i++){low=Native.GetWindow(low,3);if(low==high)return true;}
    return false;
 }
 async Task TestOverlay(){
    Require(Native.CodexImage(@"C:\Program Files\WindowsApps\OpenAI.Codex_26.1209_x64__test\app\ChatGPT.exe")&&
        Native.CodexImage(@"C:\Program Files\WindowsApps\OpenAI.Codex_26.1212_x64__test\app\ChatGPT.exe")&&
        !Native.CodexImage(@"C:\Program Files\WindowsApps\OpenAI.ChatGPT_26.1212_x64__test\app\ChatGPT.exe"),
        "package update and separate ChatGPT rejected");
    Require(!ReleaseRenderer(true,20000)&&!ReleaseRenderer(false,9999)&&ReleaseRenderer(false,10000),"client relaunch grace");
    var voiceFrame=new Rectangle(-3840,0,3840,2064);
    var waveform=new Rectangle(-2308,1960,1225,56);
    var voiceButtons=new List<Rectangle>{
       new Rectangle(-2380,1960,57,56),new Rectangle(-1068,1960,57,56),new Rectangle(-996,1960,57,56)
    };
    Require(Clearance.VoiceComposer(voiceFrame,waveform,voiceButtons,2)==new Rectangle(-2396,1944,1473,88),
            "voice controls anchor the composer mask");
    voiceButtons.RemoveAt(2);
    Require(Clearance.VoiceComposer(voiceFrame,waveform,voiceButtons,2).IsEmpty,
            "unrelated footer buttons do not replace the composer");
    var frame=new Rectangle(0,0,3072,1824);
    var edge=new Rectangle(2829,956,275,164);
    int top=574,bottom=1750;
    Native.AvoidEdge(edge,2,ref top,ref bottom);
    Require(Clearance.EdgeButton(frame,edge,2)&&top==1140&&bottom==1750&&
       Clearance.Adjacent(new Rectangle(2547,956,275,164),edge,2)&&
       !Clearance.Adjacent(new Rectangle(2547,740,275,164),edge,2)&&
       !Clearance.EdgeButton(frame,new Rectangle(2340,200,732,1520),2)&&
       !Clearance.EdgeButton(frame,new Rectangle(2010,930,275,164),2),
       "edge button avoided, side panel and inline button still protected");
    int retries=0;
    Require(Recovery.Retry(ref retries,TimeSpan.Zero)&&Recovery.Retry(ref retries,TimeSpan.Zero)&&
        Recovery.Retry(ref retries,TimeSpan.Zero)&&!Recovery.Retry(ref retries,TimeSpan.Zero)&&
        Recovery.Retry(ref retries,TimeSpan.FromMinutes(5))&&retries==1,"bounded restart and reset");
    var skin=await plane.link.View.CoreWebView2.ExecuteScriptAsync("AstralName==='流萤 · 末光' && AstralRig.parts.length===54 && AstralGlass.wings.layers.length===7");
    Require(skin=="true","Firefly overlay runtime");
    // This test never selects the user's client. The test anchor and its
    // transparent companion remain off-screen together.
    using(var sample=new DummyWindow()){
      sample.Text="Astral · synthetic";sample.StartPosition=FormStartPosition.Manual;
      sample.Bounds=new Rectangle(-15000,50,1600,928);
      sample.Show(); simulated=sample.Handle;
      var scene=new Rectangle(-14800,40,1524,826);
      var actor=new Rectangle(scene.Left+1027,scene.Top+354,489,469);
      var editor=new Rectangle(scene.Left+509,scene.Top+715,737,54);
      target=sample.Handle;
      var test=new Preferences{theme="dark",geometry=MapStage(scene,actor,editor,1277+scene.Left,1,false,Rectangle.Empty)};
      SetActivity(test,false,false,true);
      ApplyFrame(test,scene,actor,true);await Task.Delay(960);
      var held=await Timing();
      var metrics=Program.Json.Deserialize<Dictionary<string,object>>(held);
      await Task.Delay(480);
      Require(Convert.ToInt32(metrics["frames"])>0&&held==await Timing()&&plane.Visible,"covered cold start painted once then paused");
      test.rest=false;test.fps=60;
      ApplyFrame(test,scene,actor,true);
      await Task.Delay(2200);
      Program.Log("DirectComposition "+await Timing());
      await CheckCanvas("Windows-Alpha");
      await CheckThumbnailRow(sample,scene,actor,editor,test);
      Require(plane.Visible&&plane.Bounds==scene,"window bounds");
      await TestStack(sample,scene,actor,editor,test);
      Require(Native.WindowFromPoint(new Point(plane.Left+190,plane.Top+55))!=plane.Handle,"offscreen click through");
      var shifted=new Rectangle(scene.X+68,scene.Y+31,scene.Width-56,scene.Height-21);
      var shiftedActor=new Rectangle(shifted.Right-450,shifted.Bottom-434,450,432);
      test.geometry=MapStage(shifted,shiftedActor,editor,shifted.Right-220,1,false,Rectangle.Empty);
      ApplyFrame(test,shifted,shiftedActor,true);await Task.Delay(740);
      Require(plane.Bounds==shifted&&plane.link.View.Bounds.Size==shifted.Size,"resize");
      test.amount=0;ApplyFrame(test,shifted,shiftedActor,true);await Task.Delay(500);
      var snapshot=await Timing();await Task.Delay(680);
      Require(snapshot==await Timing(),"still frame");
      test.amount=100;test.mode="focus";ApplyFrame(test,shifted,shiftedActor,true);await Task.Delay(380);
      test.visible=false;ApplyFrame(test,Rectangle.Empty,Rectangle.Empty,false);
      Require(!plane.Visible&&!plane.link.View.IsVisible,"suspend");
      await Task.Delay(540);snapshot=await Timing();await Task.Delay(520);
      Require(snapshot==await Timing(),"paused");
      test.visible=true;test.mode="companion";test.theme="light";
      ApplyFrame(test,shifted,shiftedActor,true);await Task.Delay(1100);
      Require(plane.Visible&&snapshot!=await Timing(),"restored");
      await CheckCanvas("Windows-Dawn");
      sample.Close();simulated=IntPtr.Zero;Track();Require(!plane.Visible,"closed target");
    }
    Program.Log("PASS GPU overlay");Close();
 }
}
}
