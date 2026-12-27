using System;
using System.IO;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace Astral {
internal sealed partial class Surface {
 Library profiles;
 Surface controller,studio;
 GlassPanel panel;
 EventWaitHandle studioFlag;
 RegisteredWaitHandle openStudio;
 string page;
 int transitions;
 bool switching,panelBusy;
 bool IsFirefly {get{return profiles.skin=="firefly";}}
 string SkinCaption {get{return IsFirefly?"流萤 · 末光":"知更鸟 · 晴歌";}}
 string OverlayPage {get{return IsFirefly?"firefly/preview.html?overlay":"overlay.html";}}
 bool CanLaunch {get{return !IsFirefly||File.Exists(Path.Combine(Program.Art,"firefly-splash.html"));}}
 string Detail(){
   var p=profiles.Current;
   return Program.Json.Serialize(new{skin=profiles.skin,active=active,visible=p.visible,mode=p.mode,
      fps=p.fps,pose=p.pose,theme=p.theme,reduced=p.reduced,launch=p.launch,allowClick=p.allowClick,
      size=p.size,opacity=p.opacity,amount=p.amount,anchor=p.anchor,offset=p.offset,outside=p.outside,
      scene=p.scene,depth=p.depth,hourglass=p.hourglass,particles=p.particles,lights=p.lights,
      switching=switching,canReplay=CanLaunch,splash=film!=null,systemReduced=Native.ReducedMotion()});
 }
 void Sync(){
    if(closing)return;
    string status=Detail();
    if(panel!=null&&!panel.IsDisposed)panel.UpdateJson(status);
    if(studio!=null&&!studio.IsDisposed&&studio.ready&&studio.core!=null)studio.core.PostWebMessageAsJson(status);
    if(!follow&&ready&&core!=null)core.PostWebMessageAsJson(status);
 }
 void EnableStudioSignal(){
   if(Program.Test||!follow)return;
   studioFlag=new EventWaitHandle(false,EventResetMode.AutoReset,Program.StudioEvent);
   openStudio=ThreadPool.RegisterWaitForSingleObject(studioFlag,delegate(object ignored,bool timed){
      if(closing||IsDisposed)return;
      try{BeginInvoke(new Action(ShowStudio));}catch(InvalidOperationException){}
   },null,Timeout.Infinite,false);
 }
 void ShowStudio(){
    if(closing||Program.Test)return;
    if(!follow){Activate();return;}
    if(panel!=null)panel.Dismiss();
    if(studio!=null&&!studio.IsDisposed){
       if(studio.WindowState==FormWindowState.Minimized)studio.WindowState=FormWindowState.Normal;
       studio.Activate();Sync();return;
    }
    studio=new Surface(false,this);
    studio.FormClosed+=delegate{studio=null;};
    studio.Show();
 }
 void ReleaseUi(){
    if(openStudio!=null)openStudio.Unregister(null);
    if(studioFlag!=null)studioFlag.Dispose();
    if(panel!=null){panel.Dispose();panel=null;}
    if(studio!=null&&!studio.IsDisposed)studio.Close();
 }
 async Task TogglePanel(){
    if(closing||!follow||panelBusy||Program.Test)return;
    if(panel!=null&&panel.Wanted){panel.Dismiss();return;}
    if(!ready||environment==null){ShowSettings();return;}
    panelBusy=true;
    try{
       if(panel==null||panel.IsDisposed)panel=new GlassPanel(delegate(string msg){HandleCommand(msg,false);},PanelFault);
       await panel.Reveal(environment,Cursor.Position,Detail());
    }finally{panelBusy=false;}
 }
 void PanelFault(){
   if(closing)return;
   BeginInvoke(new Action(delegate{
      if(panel!=null){panel.Dispose();panel=null;}
      if(!closing&&!Program.Test)ShowSettings();
   }));
 }
 void ShowSettings(){
    if(panel!=null)panel.Dismiss();
    if(tray!=null&&!Program.Test)tray.ContextMenuStrip.Show(Cursor.Position);
 }
 void Replay(){
    if(prefs.reduced||Native.ReducedMotion()||!CanLaunch){
       tray.ShowBalloonTip(2300,"星轨伴行 · 开屏",!CanLaunch?"未安装当前角色的开屏片段。":"已减少动态效果，请检查托盘和系统动画设置。",ToolTipIcon.Info);return;
    }
    requestedLaunch=true;prefs.visible=true;Changed();
    tray.ShowBalloonTip(2500,"星轨伴行 · 开屏","回到 Codex 后播放，点击画面可跳过。",ToolTipIcon.Info);
 }
 // Only a small allow-list crosses the local page boundary. A studio page
 // cannot shut down the native companion, change login tasks, or open URLs.
 void HandleCommand(string command,bool fromStudio){
    if(closing||String.IsNullOrEmpty(command)||command.Length>96)return;
    if(controller!=null){controller.HandleCommand(command,true);return;}
    var bits=command.Split(':');
    if(bits.Length==2){
       if(bits[0]=="skin"){Switch(bits[1]);return;}
       if(!Library.Set(prefs,bits[0],bits[1]))return;
       if(!prefs.launch)opening.Pending=false;
       if(bits[0]=="depth"&&bits[1]=="0")prefs.scene=false;
       Changed();return;
    }
    if(fromStudio||!follow)return;
    if(command=="reset"){ResetCurrent();return;}
    if(panel!=null)panel.Dismiss();
    if(command=="close")return;
    if(command=="sign"&&!IsFirefly){PressSign();return;}
    if(command=="studio"){ShowStudio();return;}
    if(command=="replay"){Replay();return;}
    if(command=="settings"){ShowSettings();return;}
    if(command=="quit"&&!Program.Test){Recovery.Quit();Close();}
 }
 void ResetCurrent(){
    profiles.Reset();prefs=profiles.Current;Changed();
 }
 void SaveProfile(){
    prefs.Clamp();if(Program.Test||Program.LegacyDetected)return;
    try{profiles.Store();}
    catch(Exception ex){
       Recovery.Note("preferences not persisted "+ex.GetType().Name);
       if(tray!=null)tray.ShowBalloonTip(2600,"星轨伴行","本次更改仅在当前运行期间生效，旧设置仍保留。",ToolTipIcon.Warning);
    }
 }
 void Switch(string key){
    if((key!="robin"&&key!="firefly")||key==profiles.skin||switching||closing){Sync();return;}
    if(follow&&(!ready||core==null))return;
    if(!follow){
       profiles.skin=key;prefs=profiles.Current;SaveProfile();Sync();return;
    }
    switching=true;CloseFilm();savedScene=false;if(spot!=null)spot.Hide();
    var hide=prefs.Copy();hide.visible=false;ApplyFrame(hide,Rectangle.Empty,Rectangle.Empty,false);
    ready=false;geometry.Pause();
    profiles.skin=key;prefs=profiles.Current;page=OverlayPage;
    opening.Pending=requestedLaunch=false;
    signTime.Reset();
    tray.Text="星轨伴行 · 正在切换";
    Program.Log("switch to "+key);
    Sync();core.Navigate(LocalPages.Prefix+page);
    MonitorTransition(++transitions);
 }
 async void MonitorTransition(int version){
    await Task.Delay(26000);
    if(!closing&&switching&&!ready&&version==transitions)Fail(new TimeoutException("Skin load timeout"));
 }
 void FinishSwitch(){
    switching=false;ready=true;SaveProfile();state="";
    Program.Log("switch ready "+profiles.skin);
    if(!Program.Test){Track();BeginInvoke(new Action(RebuildMenu));}
    Sync();
 }
 internal sealed class Placement {
   public int[] client,actor,composer,popup,reading,starts,front;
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
}
}
