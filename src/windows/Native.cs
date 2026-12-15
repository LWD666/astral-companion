using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Windows.Forms;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Text;

namespace Astral {
internal static class Native {
 // Only this adapter matches the tested Windows desktop host.
 [StructLayout(LayoutKind.Sequential)]
 internal struct Rect { public int Left,Top,Right,Bottom; public Rectangle Area{get{return Rectangle.FromLTRB(Left,Top,Right,Bottom);}} }
 [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32.dll")] internal static extern uint GetDpiForSystem();
 [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr h);
 [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h, out Rect r);
 [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr h,uint cmd);
 [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(Point p);
 [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr h,int cmd);
 [DllImport("user32.dll")] internal static extern bool PrintWindow(IntPtr wnd, IntPtr dest,uint flags);
 [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int size);
 [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
 internal static bool Covered(IntPtr front,Rectangle area){
    Rect r;
    return front!=IntPtr.Zero&&IsZoomed(front)&&!IsIconic(front)&&GetWindowRect(front,out r)&&r.Area.Contains(area);
 }
 internal static bool ClientSizeOk(IntPtr h){
    Rect r;
    double scale=Math.Max(1,GetDpiForWindow(h)/96.0);
    return GetWindowRect(h,out r)&&r.Area.Width>=450*scale&&r.Area.Height>=340*scale;
 }
 delegate bool WindowVisitor(IntPtr window,IntPtr unused);
 [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visitor,IntPtr unused);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool QueryFullProcessImageName(IntPtr process,int flags,StringBuilder path,ref int count);
 [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access,bool inherit,int id);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
 // Called at startup and upon an actual window loss, never on a polling schedule.
 internal static IntPtr SingleClient(){
    var front=GetForegroundWindow();
    if(Chat(front)&&ClientSizeOk(front))return front;
    IntPtr found=IntPtr.Zero;
    int count=0;
    EnumWindows(delegate(IntPtr h,IntPtr unused){
       if(IsWindowVisible(h)&&ClientSizeOk(h)&&Chat(h)){count++;found=h;}
       return count<2;
    },IntPtr.Zero);
    return count==1?found:IntPtr.Zero;
 }
 internal static bool CodexImage(string path){
    return path.EndsWith(@"\app\ChatGPT.exe",StringComparison.OrdinalIgnoreCase)
        && path.IndexOf(@"\WindowsApps\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase)>=0;
 }
 static bool CodexProcess(int pid){
    var handle=OpenProcess(0x1000,false,pid); // QUERY_LIMITED_INFORMATION
    if(handle==IntPtr.Zero)return false;
    try{
       int len=1024;
       var name=new StringBuilder(len);
       return QueryFullProcessImageName(handle,0,name,ref len)&&CodexImage(name.ToString());
    }finally{CloseHandle(handle);}
 }
 // ProcessName on Framework 4.8 can enumerate every process on every call.
 // Cache only the validated client's process handle, checking its lifetime
 // and HWND PID on each use. Throttle one unrelated PID without storing a name.
 static readonly object matchLock=new object();
 static Process client;
 static int other,ignoredAt;
 static bool Matches(int pid){
    if(pid<=0)return false;
    lock(matchLock){
       try{
          if(client!=null){
             if(client.HasExited){client.Dispose();client=null;}
             else if(client.Id==pid)return true;
          }
          if(other==pid&&unchecked((uint)(Environment.TickCount-ignoredAt))<2500u)return false;
          if(CodexProcess(pid)){
             Process proc=Process.GetProcessById(pid);
             try{
                if(!proc.HasExited){
                   if(client!=null)client.Dispose();
                   client=proc;proc=null;return true;
                }
             }finally{if(proc!=null)proc.Dispose();}
          }
       }catch(InvalidOperationException){}catch(Win32Exception){}catch(ArgumentException){}
       other=pid;ignoredAt=Environment.TickCount;return false;
    }
 }
 internal static bool OwnedByClient(IntPtr h){
    int pid;return h!=IntPtr.Zero&&GetWindowThreadProcessId(h,out pid)!=0&&Matches(pid);
 }
 internal static bool Chat(IntPtr h) {
    if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h)||GetWindow(h,4)!=IntPtr.Zero)return false;
    int pid,cloaked;
    GetWindowThreadProcessId(h,out pid);
    if(DwmGetWindowAttribute(h,14,out cloaked,4)==0 && cloaked!=0)return false;
    return Matches(pid);
 }
 internal static void AvoidEdge(Rectangle dock,double scale,ref int top,ref int bottom){
    if(dock.IsEmpty)return;
    int gap=(int)Math.Ceiling(10*scale);
    if(dock.Bottom+gap<=top||dock.Top-gap>=bottom)return;
    if(bottom-(dock.Bottom+gap)>=dock.Top-gap-top)top=dock.Bottom+gap;
    else bottom=dock.Top-gap;
 }
 // Sizes are in physical pixels. Only the isolated self-test uses mock geometry.
 internal static Rectangle Fit(IntPtr h,Preferences config,out bool focus,Clearance measured=null,bool simulate=false) {
    focus=config.mode=="focus";
    Rect r;
    if(!IsWindow(h)||!IsWindowVisible(h)||IsIconic(h)||!GetWindowRect(h,out r))return Rectangle.Empty;
    var area=Screen.FromHandle(h).WorkingArea;
    var visible=Rectangle.Intersect(area,r.Area);
    double scale=Math.Max(1,GetDpiForWindow(h)/96.0);
    int min=(int)(95*scale),atRight=area.Right-visible.Right-(int)(18*scale);
    if(visible.Height<340*scale||visible.Width<450*scale)return Rectangle.Empty;
    bool external=atRight>=min && config.outside;
    if(!external&&!simulate&&(measured==null||!measured.Ok||measured.owner!=h||measured.window!=r.Area))return Rectangle.Empty;
    int right=visible.Right-(int)Math.Ceiling(5*scale);
    int room=external?atRight:simulate?visible.Width/4:right-measured.guard;
    room-=config.offset;
    if(room<min)return Rectangle.Empty;
    if(room<148*scale)focus=true;
    // Reserve only the opaque core at the right. Wing tips extend into the
    // masked underlay in the same proportions as the full reference plate.
    bool tall=!focus;
    double ratio=tall?(1650.0/1584):1.0;
    double protectedRatio=tall&&!external?(790.0/1584):ratio;
    int reserve=(int)Math.Ceiling(37*scale);
    int top=visible.Top+(int)Math.Max(82*scale,visible.Height*.315);
    int bottom=visible.Bottom-reserve;
    if(!external&&measured!=null)AvoidEdge(measured.dock,scale,ref top,ref bottom);
    if(bottom-top<82*scale)return Rectangle.Empty;
    double intended=tall?visible.Height*.555:(focus?109:365)*scale;
    int height=(int)Math.Floor(Math.Min(Math.Min(1620,Math.Min(intended*config.size/100.0,room/protectedRatio)),bottom-top));
    int side=(int)Math.Floor(height*ratio);
    if(side<64||(!external&&side>visible.Width-config.offset-(int)(6*scale)))return Rectangle.Empty;
    int x=external?visible.Right+(int)(8*scale)+config.offset:right-side-config.offset;
    int y=focus||config.anchor=="bottom"?bottom-height:
        config.anchor=="top"?top:top+(bottom-top-height)/2;
    return new Rectangle(x,y,side,height);
 }
}
internal static class PixelTest {
 internal static int Count(Bitmap b,out int opaque){
    int n=0;var colors=new HashSet<int>();
    for(int y=0;y<b.Height;y+=4)for(int x=0;x<b.Width;x+=4){var c=b.GetPixel(x,y);if(c.A>80){n++;colors.Add(c.ToArgb());}}
    opaque=n;return colors.Count;
 }
}
}
