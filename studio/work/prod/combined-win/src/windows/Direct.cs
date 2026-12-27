using System;
using System.Drawing;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace Astral {
// The target is always this process's transparent window. The ChatGPT HWND
// never enters any DirectComposition API.
[ComImport,Guid("C37EA93A-E7AA-450D-B16F-9746CB0407F3"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IDevice {
 void Commit();
 void WaitForCommitCompletion();
 void GetFrameStatistics(IntPtr timing);
 void CreateTargetForHwnd(IntPtr window,[MarshalAs(UnmanagedType.Bool)] bool topmost,out ITarget target);
 void CreateVisual([MarshalAs(UnmanagedType.IUnknown)] out object visual);
}
[ComImport,Guid("EACDD04C-117E-4E17-88F4-D1B12B0E3D89"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ITarget {
 void SetRoot([MarshalAs(UnmanagedType.IUnknown)]object visual);
}
[StructLayout(LayoutKind.Sequential)]
internal struct SceneScale {
 internal float xx,xy,yx,yy,offsetX,offsetY;
}
// IDCompositionVisual, in ABI order including both overloads for each property.
// This matrix is applied to our video visual, never to a host window.
[ComImport,Guid("4D93059D-097B-4651-9A60-F0F25116E2F3"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IVisualScale {
 void SetOffsetXAnimation(IntPtr animation);
 void SetOffsetX(float value);
 void SetOffsetYAnimation(IntPtr animation);
 void SetOffsetY(float value);
 void SetTransformObject(IntPtr transform);
 void SetTransformMatrix([In] ref SceneScale transform);
}
internal sealed class VisualLink:IDisposable {
 [DllImport("dcomp.dll",PreserveSig=false)]static extern void DCompositionCreateDevice2(IntPtr renderingDevice,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IDevice device);
 IDevice device;
 ITarget target;
 object visual;
 internal CoreWebView2CompositionController View;
 internal async Task Attach(CoreWebView2Environment env,IntPtr hwnd,Size size){
    var type=typeof(IDevice).GUID;
    DCompositionCreateDevice2(IntPtr.Zero,ref type,out device);
    device.CreateTargetForHwnd(hwnd,true,out target);
    device.CreateVisual(out visual);
    target.SetRoot(visual);
    device.Commit();
    View=await env.CreateCoreWebView2CompositionControllerAsync(hwnd);
    View.DefaultBackgroundColor=Color.Transparent;
    View.ShouldDetectMonitorScaleChanges=false;
    View.RasterizationScale=1;
    View.AllowExternalDrop=false;
    View.Bounds=new Rectangle(Point.Empty,size);
    View.RootVisualTarget=visual;
    View.IsVisible=true;device.Commit();
 }
 internal Size VideoSurface;
 internal static Size MovieSize(Size frame){
    double down=Math.Max(1,Math.Max(frame.Width/1920.0,frame.Height/1080.0));
    return new Size(Math.Max(1,(int)Math.Round(frame.Width/down)),Math.Max(1,(int)Math.Round(frame.Height/down)));
 }
 internal static float MovieScale(Size frame,Size surface){
    return Math.Max(frame.Width/(float)surface.Width,frame.Height/(float)surface.Height);
 }
 internal void PrepareVideo(Size frame){
    var size=MovieSize(frame);
    // Preserve the pane's aspect in the WebView. CSS crops the video there.
    // Fit the rounded surface to the window with one uniform compositor scale.
    if(size!=frame){
       float scale=MovieScale(frame,size);
       var transform=new SceneScale{xx=scale,yy=scale};
       try {((IVisualScale)visual).SetTransformMatrix(ref transform);}
       catch(InvalidCastException){size=frame;}
       catch(COMException){size=frame;}
    }
    VideoSurface=size;
    View.Bounds=new Rectangle(Point.Empty,size);
    Commit();
    Program.Log("movie surface "+size+" to "+frame);
 }
 internal void Commit(){if(device!=null)device.Commit();}
 public void Dispose(){
    if(View!=null){try{View.RootVisualTarget=null;View.Close();}catch{}View=null;}
    if(target!=null){try{target.SetRoot(null);device.Commit();}catch{}Marshal.ReleaseComObject(target);target=null;}
    if(visual!=null){Marshal.ReleaseComObject(visual);visual=null;}
    if(device!=null){Marshal.ReleaseComObject(device);device=null;}
 }
}
internal sealed class DirectPane:Form {
 [DllImport("user32.dll")]static extern bool SetLayeredWindowAttributes(IntPtr h,uint key,byte alpha,uint flags);
 internal readonly VisualLink link=new VisualLink();
 readonly bool splash;
 internal event Action ClickToDismiss;
 internal void Alpha(int percent){
   if(!SetLayeredWindowAttributes(Handle,0,(byte)Math.Round(Math.Max(10,Math.Min(100,percent))*2.55),2))
      throw new Exception("透明度设置失败。");
 }
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{
   get{var c=base.CreateParams;
     // No activation, no taskbar, no redirected bitmap. The layered + transparent
     // pair applies to our window only and lets the system route all pointer input.
     c.ExStyle|=0x8000000|0x80|(splash?0:0x20)|0x80000|0x200000;
     return c;
   }
 }
 protected override void WndProc(ref Message m){
    if(splash&&((m.Msg==0x202)||(m.Msg==0x100&&m.WParam.ToInt32()==27))){
       var f=ClickToDismiss;if(f!=null)f();return;
    }
    if(!splash&&m.Msg==0x84){m.Result=new IntPtr(-1);return;}
    if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
    base.WndProc(ref m);
 }
 public DirectPane(bool movie=false){
    splash=movie;
    FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
    ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;TopMost=false;
    Text="星轨伴行 · 陪伴层";Bounds=new Rectangle(-25000,-25000,600,514);
 }
 internal async Task Open(CoreWebView2Environment env){
   Alpha(100);
   await link.Attach(env,Handle,ClientSize);
 }
 [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]static extern IntPtr GetStyle(IntPtr h,int which);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
 internal static bool Pinned(IntPtr h){return (GetStyle(h,-20).ToInt64()&8)!=0;}
 // Only move our own HWND. Keep it immediately above the chosen client, BELOW
 // menus, switchers and any windows in front of the client. Never pin it.
 internal bool Stack(IntPtr anchor){
    if(anchor==IntPtr.Zero)return Program.Test;
    if(!Native.IsWindowVisible(anchor)||Native.IsIconic(anchor)||Pinned(anchor))return false;
    const uint flags=0x0001|0x0002|0x0010|0x0200; // NOSIZE, NOMOVE, NOACTIVATE, NOOWNERZORDER
    for(int i=0;i<2;i++){
       IntPtr before=Native.GetWindow(anchor,3); // GW_HWNDPREV
       if(before==Handle&&!Pinned(Handle))return true;
       if(Pinned(Handle)){
          if(!SetWindowPos(Handle,new IntPtr(-2),0,0,0,0,flags))return false;
          continue;
       }
       // HWND_TOP is the head of the *normal* band. Inserting directly after
       // a TOPMOST window could otherwise promote the companion.
       if(before!=IntPtr.Zero&&Pinned(before))before=IntPtr.Zero;
       if(!SetWindowPos(Handle,before,0,0,0,0,flags))continue;
       if(Native.GetWindow(anchor,3)==Handle&&!Pinned(Handle))return true;
    }
    if(Pinned(Handle))SetWindowPos(Handle,new IntPtr(-2),0,0,0,0,flags);
    return false;
 }
 internal bool Position(Rectangle bounds,IntPtr anchor){
   if(Bounds!=bounds)Bounds=bounds;
   var size=new Rectangle(Point.Empty,splash&&!link.VideoSurface.IsEmpty?link.VideoSurface:bounds.Size);
   if(link.View.Bounds!=size)link.View.Bounds=size;
   if(!link.View.IsVisible)link.View.IsVisible=true;
   if(!Visible){
     // Show via WinForms while still offscreen. Avoid flashing above the
     // foreground application when the anchor is inactive.
     Location=new Point(-25000,-25000);Show();
   }
   if(!Stack(anchor))return false;
   if(Bounds!=bounds)Bounds=bounds;
   link.Commit();
   return Stack(anchor);
 }
 internal void Suspend(){
   if(Visible)Hide();
   if(link.View!=null&&link.View.IsVisible)link.View.IsVisible=false;
 }
 protected override void Dispose(bool disposing){if(disposing)link.Dispose();base.Dispose(disposing);}
}
}
