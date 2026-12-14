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
 public int depth=88,panelMode=0;
 public bool scene=true,rest=false;
 public bool visible=true,lights=true,particles=true,outside=false,hourglass=true;
 public int size=100,opacity=100,amount=100,offset=0,fps=60;
 internal Preferences Copy(){return (Preferences)MemberwiseClone();}
 internal void Clamp(){
   geometry=null;rest=false;
   if(panelMode<0||panelMode>2)panelMode=0;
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
   bool owner;
   using(var mutex=new Mutex(true,"Local\\AstralCompanion-"+(Test?"qa":follow?"follow":"studio"),out owner)){
    if(!owner){
      if(!Test)MessageBox.Show(follow?"陪伴窗已运行。请右击系统托盘中的星轨伴行图标。":"预览窗口已打开。","星轨伴行");
      return 0;
    }
    try{
      foreach(var file in new[]{"preview.html","skin.js","engine.js","hour.js","motion.js","wings.js","ambient.js","settings.js","preview.js","preview.css","settings.css","mark.png"}){
        if(!File.Exists(Path.Combine(Art,file)))throw new FileNotFoundException("缺少 web/"+file+"。请先将 ZIP 全部解压，保留同目录的 web 文件夹。");
      }
      var view=new Surface(follow);
      Application.ThreadException+=delegate(object s,ThreadExceptionEventArgs e){view.Fail(e.Exception);};
      Application.Run(view);
    }catch(Exception ex){Log(ex.ToString());if(!Test)MessageBox.Show(ex.Message,"Astral Companion");return 1;}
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
 IntPtr foregroundHook;
 Native.WinEvent onForeground;
 bool trackPending,parkedPaint,desktopPaused;
 Preferences displayed;
 Rectangle destination;
 NotifyIcon tray;
 readonly System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer();
 readonly System.Windows.Forms.Timer cardTick=new System.Windows.Forms.Timer();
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
    cardTick.Interval=32;cardTick.Tick+=async delegate{
      if(closing||target==IntPtr.Zero||Native.GetForegroundWindow()!=target)return;
      if(await geometry.PollCard(target))Track();
    };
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
           if(!locked&&prefs.visible&&!SystemInformation.HighContrast)target=Native.SingleClient();
           // EVENT_SYSTEM_FOREGROUND, out of process. No input hooks.
           // Re-stack on activation instead of waiting up to 100ms for a poll.
           onForeground=delegate{
             if(closing||trackPending||!IsHandleCreated)return;
             trackPending=true;
             BeginInvoke(new Action(delegate{trackPending=false;Track();}));
           };
           foregroundHook=Native.SetWinEventHook(3,3,IntPtr.Zero,onForeground,0,0,2);
           geometry.Completed=Track;
           readyFlag.Set();Track();tick.Start();
           if(prefs.visible&&!active&&!SystemInformation.HighContrast&&!File.Exists(Program.Config)){
             await Task.Delay(1600);
             if(!closing&&prefs.visible&&!active&&!File.Exists(Program.Config)){
               Program.Save(prefs);
               tray.ShowBalloonTip(6500,"星轨伴行 · 流萤","当前没有可用的 Codex 区域，先打开独立欣赏窗。关闭欣赏窗后仍会跟随 Codex。右击托盘图标可退出。",ToolTipIcon.Info);
               Process.Start(Application.ExecutablePath,"--studio");
             }
           }
         }
       }else if(Program.Test)await TestPreview();
     }else if(m=="painted"&&follow&&active&&painted!=null)painted.Set();
   }catch(Exception ex){Fail(ex);}
 }
 internal sealed class Placement {
   public int[] client,actor,composer,popup,panel;
   public int protectedRight,panelMode;
   public bool external,document;
   public double scale;
 }
 static int[] LocalBox(Rectangle client,Rectangle box){
   return box.IsEmpty?null:new[]{box.Left-client.Left,box.Top-client.Top,box.Right-client.Left,box.Bottom-client.Top};
 }
 static Placement MapStage(Rectangle client,Rectangle box,Rectangle input,int keep,double scale,bool external,Rectangle menu,Rectangle panel=default(Rectangle)){
   return new Placement{
    client=new[]{client.Width,client.Height},actor=new[]{box.X-client.Left,box.Y-client.Top,box.Width,box.Height},
    composer=new[]{input.Left-client.Left,input.Top-client.Top,input.Right-client.Left,input.Bottom-client.Top},
    scale=scale,protectedRight=keep-client.Left,external=external,
    popup=LocalBox(client,menu),panel=LocalBox(client,panel)
   };
 }
 static Placement PlaceScene(Rectangle area,Rectangle box,Clearance measured,double dpi,bool outside){
   // Until UIA is ready use a conservative reading column. Never reuse
   // another HWND's editor, and never let its absence clear the scene.
   int edge=area.Left+(int)Math.Round(area.Width*.765);
   var editor=new Rectangle(area.Left+(int)(area.Width*.40),area.Bottom-(int)(116*dpi),
                            (int)(area.Width*.36),(int)(72*dpi));
   if(measured!=null&&!measured.composer.IsEmpty){
     editor=measured.composer;
     edge=Math.Max(edge,measured.guard);
   }
   var placement=MapStage(area,box,editor,edge,dpi,outside,measured==null?Rectangle.Empty:measured.popup,
                           measured==null?Rectangle.Empty:measured.panel);
   placement.document=measured!=null&&measured.document;
   return placement;
 }
 void Track(){
   if(!ready||closing)return;
   var front=Program.Test?simulated:Native.GetForegroundWindow();
   if(target!=IntPtr.Zero&&!Native.IsWindow(target)){target=IntPtr.Zero;locked=false;}
   if(Program.Test)target=simulated;
   else if(front!=target&&(!locked||target==IntPtr.Zero)&&Native.Chat(front)&&Native.ClientSizeOk(front))target=front;
   var h=target;
   bool candidate=Program.Test?(h!=IntPtr.Zero):Native.Chat(h);
   bool focused=front==h,focus=false;
   // The desktop can become foreground before the shell marks the host
   // iconic. Menus and taskbar activation must not put our pane back.
   if(focused&&candidate)desktopPaused=false;
   else if(!Program.Test&&!desktopPaused&&Native.DesktopActive(front))desktopPaused=true;
   bool usable=candidate&&!desktopPaused&&prefs.visible&&!SystemInformation.HighContrast;
   if(!usable)geometry.Pause();
   var measured=usable&&!Program.Test?geometry.Read(h,destination,focused):null;
   cardTick.Interval=geometry.PanelInterval;
   cardTick.Enabled=usable&&focused&&!Program.Test&&geometry.WatchingCard;
   var p=prefs.Copy();p.visible=false;
   var bounds=Rectangle.Empty;var box=Rectangle.Empty;
   Native.Rect frame;
   if(usable&&Native.GetWindowRect(h,out frame)){
      var work=Screen.FromHandle(h).WorkingArea;
      var area=Rectangle.Intersect(frame.Area,work);
      double dpi=Math.Max(1,Native.GetDpiForWindow(h)/96.0);
      box=Native.Fit(area,dpi,work.Right-area.Right,prefs,out focus);
      if(!box.IsEmpty){
        bool outside=box.Left>=area.Right;
        bounds=outside?box:area;
        p.visible=true;p.mode=focus?"focus":"companion";
        if(measured!=null&&(measured.owner!=h||measured.window!=frame.Area))measured=null;
        p.geometry=PlaceScene(bounds,box,measured,dpi,outside);
        SetActivity(p,focused,outside,!focused&&Native.Covered(front,bounds));
      }
   }
   if(!p.visible&&prefs.visible&&h!=IntPtr.Zero&&!SystemInformation.HighContrast&&displayed!=null){
     Park();return;
   }
   ApplyFrame(p,bounds,box,candidate);
 }
 // Keep the WebView and scene alive, but remove both native windows.
 // Hiding the form alone leaves the WebView2 input window above Explorer.
 void Park(){
   plane.Suspend();
   if(state=="parked")return;
   if(painted!=null){parkedPaint=painted.WaitOne(0);painted.Reset();}
   if(displayed!=null){
     var still=displayed.Copy();still.rest=true;
     core.PostWebMessageAsJson(Program.Json.Serialize(still));
   }
   state="parked";active=false;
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
     if(painted!=null)painted.Reset();
     displayed=null;parkedPaint=false;
     if(plane.Visible||plane.link.View.IsVisible)plane.Suspend();
     destination=Rectangle.Empty;active=false;
     if(state!="hidden"){
       tray.Text=!prefs.visible?"星轨伴行 · 已隐藏":!candidate?"星轨伴行 · 等待 Codex":"星轨伴行 · 检查右侧空间";
       state="hidden";
       plane.link.View.CoreWebView2.PostWebMessageAsJson(Program.Json.Serialize(cfg));
     }
     return;
   }
   if(cfg.geometry!=null)cfg.geometry.panelMode=cfg.panelMode;
   var key=Program.Json.Serialize(cfg);
   if(state==key&&active&&bounds==plane.Bounds&&plane.Visible&&plane.link.View.IsVisible){
     if(plane.Stack(target))return;
     Park();return;
   }
   bool jump=plane.Bounds!=bounds;
   if(!plane.Position(bounds,target)){
     Park();return;
   }
   destination=box;active=true;
   tray.Text="星轨伴行 · "+(cfg.mode=="focus"?"专注":"动态陪伴")+"  ·  "+cfg.fps+" FPS";
   state=key;displayed=cfg.Copy();
   plane.link.View.CoreWebView2.PostWebMessageAsJson(key);
   if(parkedPaint&&painted!=null)painted.Set();
   parkedPaint=false;
   if(jump)plane.link.View.NotifyParentWindowPositionChanged();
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
   Selector(it,"右栏显示",new[]{"流萤青边框","透明无边框","原景（保留背景）"},new[]{0,1,2},prefs.panelMode,v=>prefs.panelMode=v);
   Item(it,"沙漏与星砂",prefs.hourglass,delegate{prefs.hourglass=!prefs.hourglass;Changed();});
   it.Add(new ToolStripSeparator());
   Item(it,"有空间时优先停靠在窗外",prefs.outside,delegate{prefs.outside=!prefs.outside;Changed();});
   var pin=Item(it,"仅跟随下次激活的窗口",locked,delegate{
     locked=!locked;
     if(locked)target=IntPtr.Zero;
     Track();BeginInvoke(new Action(RebuildMenu));
   });
   menu.Opening+=delegate{
     pin.Checked=locked;
     pin.Text=!locked?"仅跟随下次激活的窗口":target==IntPtr.Zero?
       "等待锁定窗口（点击取消）":"已锁定单个窗口（点击恢复自动跟随）";
   };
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
   Item(it,"退出陪伴",false,Close);
   tray.ContextMenuStrip=menu;if(old!=null)old.Dispose();
 }
 internal void Fail(Exception ex){
   if(closing)return;
   Program.Log(ex.ToString());Environment.ExitCode=1;
   if(!Program.Test)MessageBox.Show("请确认系统已安装 Microsoft Edge WebView2 Runtime。\n"+ex.Message,"星轨伴行 · 启动提示");
   Close();
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
    closing=true;deadline.Stop();tick.Stop();cardTick.Dispose();geometry.Pause();geometry.Completed=null;
    if(foregroundHook!=IntPtr.Zero){Native.UnhookWinEvent(foregroundHook);foregroundHook=IntPtr.Zero;}
    onForeground=null;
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


 static void TestComposer(){
    // Two layouts observed on the same 125% DPI desktop, without any content.
    var frame=new Rectangle(0,0,2560,1380);
    var row=new Rectangle(1090,662,800,56);
    var compact=new Rectangle(1141,677,426,26);
    var wide=new Rectangle(1081,1310,642,45);
    var groups=new List<Rectangle>{frame,row};
    var buttons=new List<Rectangle>{new Rectangle(1100,672,35,36),new Rectangle(1572,672,218,36)};
    Require(Clearance.ComposerBounds(frame,1.25,compact,groups,buttons)==row,"compact composer protects buttons");
    Require(Clearance.ComposerBounds(frame,1.25,wide,groups,buttons)==wide,"wide composer unchanged");
    var search=new Rectangle(1141,80,426,26);
    Require(Clearance.ComposerBounds(frame,1.25,search,groups,buttons).IsEmpty,"ignore top search box");
    buttons.RemoveAt(0);
    Require(Clearance.ComposerBounds(frame,1.25,compact,groups,buttons).IsEmpty,"ignore unconfirmed narrow field");
    var bottom=new Rectangle(1045,1255,890,50);
    var page=new Clearance{window=frame,editor=bottom,composer=bottom};
    var tools=new List<Rectangle>{new Rectangle(2197,417,325,36),new Rectangle(2197,455,325,35)};
    page.SetMargin(1950,tools,1.25);
    Require(page.Ok&&page.guard==1964&&page.panel.Bottom==490,"isolate short right toolbar");
    tools.Add(new Rectangle(2197,490,325,820));
    page.SetMargin(1950,tools,1.25);
    Require(page.Ok&&page.panel.Bottom==1310,"full right panel protected without resize");
    tools.Clear();
    page.SetMargin(1950,tools,1.25);
    Require(page.Ok&&page.panel.IsEmpty,"closing tools clears only the mask");
    page.SetMargin(2522,tools,1.25);
    Require(page.blocked,"wide reading column remains protected");
    var card=new Rectangle(2171,107,377,582);
    Require(Clearance.SideBox(frame,card,1.25,true)&&
            Clearance.SideBox(frame,new Rectangle(2234,165,238,24),1.25,false)&&
            !Clearance.SideBox(frame,new Rectangle(2463,56,36,36),1.25,false),"right card and top file row, excluding title bar");
    var partial=new Clearance{owner=new IntPtr(1),window=frame};
    partial.SetMargin(0,new List<Rectangle>{card},1.25);
    var guard=new Guard();
    guard.Snapshot(partial.owner,frame,true);guard.Accept(partial);
    Require(guard.Snapshot(partial.owner,frame,true)==partial&&partial.panel==card,"panel without editor");
    guard.Snapshot(new IntPtr(2),frame,true);
    Require(guard.PendingCard()==null,"no card leakage across windows");
    guard.Snapshot(partial.owner,frame,true);
    Require(guard.PendingCard().panel==card,"preserve card during rapid return");
    guard.Snapshot(partial.owner,bottom,true);
    Require(guard.PendingCard()==null,"window resize discards card");
    var pane=new Rectangle(1276,102,1284,1278);
    var panes=new List<Rectangle>{pane};
    var tabs=new List<int>{1285};
    Require(Clearance.SplitCandidate(frame,pane,1.25)&&!Clearance.SplitCandidate(frame,frame,1.25)&&
            !Clearance.SplitCandidate(frame,card,1.25),"split candidate excludes the root and narrow cards");
    panes.Add(new Rectangle(1275,45,1285,1335));
    Require(Clearance.SplitArea(frame,panes,tabs,Rectangle.Empty,1.25)==pane,
            "split starts below tabs without an editor");
    var rows=new List<Rectangle>{new Rectangle(2172,120,375,35),new Rectangle(2172,157,375,36),
        new Rectangle(2197,157,325,36),new Rectangle(2172,435,375,148)};
    Require(Clearance.CardBounds(frame,rows,1.25)==new Rectangle(2171,107,377,489),"frame follows card padding");
    rows.Insert(0,new Rectangle(2172,107,375,489));
    bool wrapper;
    Require(Clearance.CardBounds(frame,rows,1.25,out wrapper)==new Rectangle(2171,107,377,489)&&wrapper,
            "exposed card container counted only once");
    Require(Clearance.SplitArea(frame,panes,tabs,bottom,1.25).IsEmpty,"restored editor overrides stale preview tab");
    tabs.Clear();
    Require(Clearance.SplitArea(frame,panes,tabs,bottom,1.25).IsEmpty,"reject overlapping chat editor");
    var narrow=new Rectangle(-1600,12,1400,900);
    var side=new Rectangle(-1030,92,830,820);
    Require(Clearance.SplitCandidate(narrow,side,1.25)&&
            Clearance.SplitArea(narrow,new List<Rectangle>{side},tabs,new Rectangle(-1500,812,420,64),1.25)==
            side,"split left of center on a secondary screen");
 }
 static bool Mint(Color c){
    return c.A==255&&Math.Abs(c.R-57)<3&&Math.Abs(c.G-199)<3&&Math.Abs(c.B-175)<3;
 }
 async Task TestReadingMask(Preferences cfg,Rectangle scene,Rectangle actor){
    // Capture only this transparent WebView on synthetic offscreen windows.
    var card=new Rectangle(2171,107,377,489);
    var tall=new Rectangle(2171,107,377,1203);
    var split=new Rectangle(1276,102,1284,1278);
    foreach(var box in new[]{card,tall,split,split,split,Rectangle.Empty}){
      cfg.geometry.panel=box.IsEmpty?null:new[]{box.Left,box.Top,box.Right,box.Bottom};
      cfg.geometry.document=box==split;
      ApplyFrame(cfg,scene,actor,true);await Task.Delay(240);
      using(var ms=new MemoryStream()){
        await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,ms);
        ms.Position=0;
        using(var image=new Bitmap(ms)){
          if(box.IsEmpty){
            Require(image.GetPixel(2290,170).A>0&&image.GetPixel(2360,1020).A>0,
                    "panel closed restores the whole scene");
            break;
          }
          int peak=0;
          for(int y=box.Top+3;y<box.Bottom-3;y+=5)
            for(int x=box.Left+3;x<box.Right-3;x+=5){
              if(box!=split&&(x<box.Left+21||x>box.Right-21)&&(y<box.Top+21||y>box.Bottom-21))continue;
              peak=Math.Max(peak,(int)image.GetPixel(x,y).A);
            }
          int midX=box.Left+box.Width/2,midY=box.Top+box.Height/2;
          bool rim=Mint(image.GetPixel(midX,box.Top))&&Mint(image.GetPixel(midX,box.Bottom-1))&&
                   Mint(image.GetPixel(box.Left,midY))&&Mint(image.GetPixel(box.Right-1,midY));
          Program.Log("reading mask height "+box.Height+" mode "+cfg.panelMode+" peak alpha "+peak+" solid rim "+rim);
          Require((cfg.panelMode==2?peak>40:peak==0)&&rim==(cfg.panelMode==0),"reading mask and border");
          Require(image.GetPixel(box.Left-4,midY).A>0&&image.GetPixel(800,540).A>0,
                  "no feathering outside the reading area");
          if(box==card)Require(image.GetPixel(box.Left+1,box.Top+1).A>0&&
             !Mint(image.GetPixel(box.Left+1,box.Top+1))&&image.GetPixel(midX,box.Bottom+4).A>0,
             "rounded card and immediate background below");
          if(cfg.size==100&&cfg.panelMode==0&&(box==card||box==split))
            image.Save(Path.Combine(Program.Proof,box==card?"Frame-Card.png":"Frame-Document.png"),ImageFormat.Png);
        }
      }
      if(box==split)cfg.panelMode=(cfg.panelMode+1)%3;
    }
    Require(await core.ExecuteScriptAsync("document.querySelector('main').style.clipPath==='none'&&document.getElementById('reading-frame').hidden")=="true",
            "reading frame removed after close");
 }
 async Task TestCardLatency(Preferences cfg,Rectangle scene,Rectangle actor){
    // Keep one host HWND and vary only the reported card height. Include
    // the real WinForms timer, asynchronous read and a WebView frame.
    var host=target;
    var guard=new Guard();
    int height=489;
    var top=new Point(scene.Left+2171,scene.Top+107);
    var sample=new Clearance{owner=host,window=scene,panel=new Rectangle(top,new Size(377,height))};
    sample.cardReader=()=>new Rectangle(top,new Size(377,Volatile.Read(ref height)));
    guard.Snapshot(host,scene,true);guard.Accept(sample);
    cfg.geometry=PlaceScene(scene,actor,sample,1.25,false);
    ApplyFrame(cfg,scene,actor,true);await Task.Delay(90);
    var times=new List<int>();
    Task<bool> poll=null;
    using(var timer=new System.Windows.Forms.Timer{Interval=cardTick.Interval}){
      timer.Tick+=async delegate{
        if(poll!=null&&!poll.IsCompleted)return;
        poll=guard.PollCard(host);
        if(await poll){
           cfg.geometry=PlaceScene(scene,actor,guard.Snapshot(host,scene,true),1.25,false);
           ApplyFrame(cfg,scene,actor,true);
        }
      };
      timer.Start();
      try{
        for(int i=0;i<10;i++){
          int want=i%2==0?803:489;
          await Task.Delay(7+i*3);
          await core.ExecuteScriptAsync(@"window.cardSeen=false; requestAnimationFrame(function check(){
            const el=document.getElementById('reading-frame');
            if(!el.hidden&&el.getBoundingClientRect().height==="+want+@"&&
               document.querySelector('main').style.clipPath.replace(/\s/g,'').includes('V"+(107+want-20)+@"A'))window.cardSeen=true;
            else requestAnimationFrame(check);
          });");
          var watch=Stopwatch.StartNew();
          Volatile.Write(ref height,want);
          while(await core.ExecuteScriptAsync("window.cardSeen")!="true"){
            if(watch.ElapsedMilliseconds>1200)throw new Exception("card update timeout");
            await Task.Delay(5);
          }
          times.Add((int)watch.ElapsedMilliseconds);
        }
      }finally{timer.Stop();guard.Pause();}
    }
    if(poll!=null)await poll;
    Program.Log("same-window card resize to WebView frame (ms) "+Program.Json.Serialize(times));
    Require(times.Count==10&&target==host&&plane.Visible,"same host short/long card switches");
    // An old card read must not resurrect a frame after another window took over.
    guard.Snapshot(host,scene,true);guard.Accept(sample);
    var pending=guard.PollCard(host);
    guard.Snapshot(IntPtr.Zero,scene,true);
    Require(!await pending&&!guard.WatchingCard,"late card read ignored");
 }
 async Task TestSplitLatency(Preferences cfg,Rectangle scene,Rectangle actor){
    // Same top-level window. The old element is detached and the new
    // layout can have a different element, position, shape and size.
    var host=target;
    var guard=new Guard();
    var wide=new Rectangle(scene.Left+1275,102,1285,1278);
    var small=new Rectangle(scene.Left+2171,107,377,489);
    int layout=1;
    Func<IntPtr,Clearance> locate=h=>{
      int type=Volatile.Read(ref layout);
      if(type<0)return null;
      Rectangle area=type==1?wide:small;
      return new Clearance{owner=h,window=scene,panel=area,document=type==1,
        cardReader=()=>Volatile.Read(ref layout)==type?area:Rectangle.Empty};
    };
    var doc=locate(host);
    guard.Snapshot(host,scene,true);guard.Accept(doc);
    Require(guard.WatchingCard&&guard.PendingCard()==null,"live split watched without caching a large hole");
    cfg.geometry=PlaceScene(scene,actor,doc,1.25,false);
    ApplyFrame(cfg,scene,actor,true);await Task.Delay(95);
    var shrink=new List<int>();var expand=new List<int>();
    Task<bool> poll=null;
    using(var timer=new System.Windows.Forms.Timer{Interval=guard.PanelInterval}){
      timer.Tick+=async delegate{
        if(poll!=null&&!poll.IsCompleted)return;
        poll=guard.PollCard(host,locate);
        if(await poll){
          timer.Interval=guard.PanelInterval;
          cfg.geometry=PlaceScene(scene,actor,guard.Snapshot(host,scene,true),1.25,false);
          ApplyFrame(cfg,scene,actor,true);
        }
      };
      timer.Start();
      try{
        for(int i=0;i<12;i++){
          int want=i%2;
          var box=want==0?small:wide;
          await Task.Delay(5+2*i);
          await core.ExecuteScriptAsync(@"(([x,y,w,h,round])=>{
            window.splitSeen=false;
            requestAnimationFrame(function check(){
              const el=document.getElementById('reading-frame'), b=el.getBoundingClientRect();
              const path=document.querySelector('main').style.clipPath.replace(/\s/g,'');
              if(!el.hidden&&b.left===x&&b.top===y&&b.width===w&&b.height===h&&
                 parseInt(el.style.borderRadius)===round&&path.includes('M'+(x+round)+y+'H'))
                window.splitSeen=true;
              else requestAnimationFrame(check);
            });
          })("+Program.Json.Serialize(new[]{box.Left-scene.Left,box.Top,box.Width,box.Height,want==0?20:0})+")");
          var watch=Stopwatch.StartNew();
          Volatile.Write(ref layout,want);
          while(await core.ExecuteScriptAsync("window.splitSeen")!="true"){
            if(watch.ElapsedMilliseconds>1200)throw new Exception("split transition timeout");
            await Task.Delay(5);
          }
          (want==0?shrink:expand).Add((int)watch.ElapsedMilliseconds);
          if(i==0)using(var ms=new MemoryStream()){
            await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,ms);
            ms.Position=0;
            using(var image=new Bitmap(ms))
              Require(image.GetPixel(1800,800).A>0&&image.GetPixel(2280,200).A==0&&
                Mint(image.GetPixel(2171,300))&&!Mint(image.GetPixel(1275,300)),
                "old split removed, compact frame and cutout aligned");
          }
        }
      }finally{timer.Stop();}
      // Stopping the timer doesn't finish an asynchronous property read.
      // Let it return before the explicit detach probe takes the same slot.
      if(poll!=null)await poll;
    }
    Program.Log("split to card WebView frame (ms) "+Program.Json.Serialize(shrink));
    Program.Log("card to split WebView frame (ms) "+Program.Json.Serialize(expand));
    Volatile.Write(ref layout,-1);
    Require(await guard.PollCard(host,locate)&&guard.Snapshot(host,scene,true)==null&&
            guard.PendingCard()==null,"detached split without replacement clears immediately");
    guard.Pause();
 }
 async Task TestSwitch(Form sample,int size){
    var scene=new Rectangle(-15000,0,2560,1380);
    var test=new Preferences{size=size,depth=size==150?50:88,theme="dark"};
    bool focus;
    var actor=Native.Fit(scene,1.25,0,test,out focus);
    var expected=size==150?new Rectangle(scene.Left+1617,434,936,899):new Rectangle(scene.Left+1757,568,796,765);
    Require(!focus&&actor==expected,size+"% fixed canvas on 125% desktop");
    test.geometry=PlaceScene(scene,actor,null,1.25,false);
    ApplyFrame(test,scene,actor,true);await Task.Delay(450);
    int hides=0;
    EventHandler watch=delegate{if(!plane.Visible)hides++;};
    plane.VisibleChanged+=watch;
    await core.ExecuteScriptAsync(@"(([x,y,width,height])=>{
      const actor=document.getElementById('actor'), sky=document.getElementById('sky-layer');
      const initial=sky.style.maskImage, state=window.stability={frames:0,errors:0};
      function check(){
        const box=actor.getBoundingClientRect();
        if(box.width!==width||box.height!==height||box.left!==x||box.top!==y||
           actor.width!==width||actor.height!==height||sky.hidden||!initial||
           sky.style.maskImage!==initial||document.hidden||!presentation.stats().active||
           getComputedStyle(actor).visibility!=='visible')state.errors++;
        state.frames++;if(!state.done)requestAnimationFrame(check);
      }check();
    })("+Program.Json.Serialize(test.geometry.actor)+")");
    using(var second=new DummyWindow()){
      second.StartPosition=FormStartPosition.Manual;second.Bounds=sample.Bounds;second.Show();
      var guard=new Guard();
      var ticked=await Timing();
      for(int i=0;i<20;i++){
        var old=target;
        target=i%2==0?second.Handle:sample.Handle;
        var editor=i%2==0?new Rectangle(scene.Left+1090,662,800,56):new Rectangle(scene.Left+1045,1255,890,50);
        if(guard.Snapshot(target,scene,true)!=null)throw new Exception("reused another window's measurement");
        guard.Accept(new Clearance{owner=old,window=scene,editor=editor,guard=editor.Right});
        if(guard.Snapshot(target,scene,true)!=null)throw new Exception("accepted stale measurement");
        // Actually display the intermediate frame before UIA has replied.
        test.geometry=PlaceScene(scene,actor,null,1.25,false);
        ApplyFrame(test,scene,actor,true);
        await Task.Delay(55);
        var current=new Clearance{owner=target,window=scene,editor=editor,composer=editor,guard=editor.Right+29};
        if(i%3!=0)current.panel=new Rectangle(scene.Left+2197,417,325,i%3==1?136:893);
        if(i%5==0){current.blocked=true;current.popup=new Rectangle(scene.Left+920,420,1200,500);}
        guard.Accept(current);
        if(guard.Snapshot(target,scene,true)!=current)throw new Exception("fresh window not accepted");
        test.geometry=PlaceScene(scene,actor,current,1.25,false);
        ApplyFrame(test,scene,actor,true);
        await Task.Delay(80);
        if(!plane.Visible||!plane.link.View.IsVisible||Native.GetWindow(target,3)!=plane.Handle||
           Native.GetForegroundWindow()==plane.Handle||DirectPane.Pinned(plane.Handle))
          throw new Exception("switch "+i);
      }
      plane.VisibleChanged-=watch;
      Require(target==sample.Handle&&hides==0&&await Timing()!=ticked,"20 switches with pending UIA and no native hides");
      var counts=await core.ExecuteScriptAsync("stability.done=true; [stability.frames,stability.errors]");
      Program.Log("sampled frames / unstable frames "+counts);
      var frames=Program.Json.Deserialize<int[]>(counts);
      Require(frames[0]>10&&frames[1]==0,"stable actor, background and WebView on every sampled frame");
      await TestCardLatency(test,scene,actor);
      await TestSplitLatency(test,scene,actor);
      await TestReadingMask(test,scene,actor);
      await CheckCanvas("Windows-Switch-"+size);
      Park();await Task.Delay(300);
      var still=await Timing();await Task.Delay(300);
      Require(!plane.Visible&&!Native.IsWindowVisible(plane.Handle)&&!plane.link.View.IsVisible&&
              !plane.Bounds.IntersectsWith(scene)&&still==await Timing(),"desktop hides pane and WebView2 without rendering");
      ApplyFrame(test,scene,actor,true);await Task.Delay(350);
      Require(plane.Visible&&plane.link.View.IsVisible&&plane.Bounds==scene&&still!=await Timing(),"standby resumes with live canvas");
      plane.link.View.IsVisible=false;ApplyFrame(test,scene,actor,true);
      Require(plane.link.View.IsVisible,"WebView visibility recovery");
      second.Hide();target=second.Handle;
      ApplyFrame(test,scene,actor,true);ApplyFrame(test,scene,actor,true);
      Require(!active&&!plane.Visible&&!plane.link.View.IsVisible,"repeated placement failure stays parked");
      target=sample.Handle;ApplyFrame(test,scene,actor,true);
      Require(active&&plane.Visible&&plane.link.View.IsVisible,"placement recovery");
    }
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
    Require(guard.Snapshot(sample.Handle,scene,true)==dialog,"confirmed dialog replaces mask");
    guard.Accept(good);
    Require(guard.Snapshot(sample.Handle,actor,false)==null,"resized inactive client invalidates geometry");
 }
 static bool Above(IntPtr high,IntPtr low){
    for(int i=0;i<512&&low!=IntPtr.Zero;i++){low=Native.GetWindow(low,3);if(low==high)return true;}
    return false;
 }
 async Task TestOverlay(){
    TestComposer();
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
      Require(plane.Visible&&plane.Bounds==scene,"window bounds");
      await TestStack(sample,scene,actor,editor,test);
      // A rejected preload should fall back to the actual CSS mask.
      await core.ExecuteScriptAsync(@"(()=>{
        const decode=Image.prototype.decode;
        try{
          Image.prototype.decode=()=>Promise.reject(new Error('test'));
          document.getElementById('scene').style.maskImage='none';
          const cfg="+Program.Json.Serialize(test)+@";
          cfg.geometry.popup=[1170,540,1450,725];
          AstralAmbient.draw(cfg.geometry,cfg,true);
        }finally{Image.prototype.decode=decode}
      })()");
      Require(await core.ExecuteScriptAsync("document.getElementById('scene').style.maskImage.startsWith('url(')")=="true","mask preload fallback");
      await TestSwitch(sample,100);
      await TestSwitch(sample,150);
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
