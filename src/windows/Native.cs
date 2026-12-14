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

namespace Astral {
internal static class Native {
 // Only this adapter matches the tested Windows desktop host.
 internal const string ClientProcess="ChatGPT";
 [StructLayout(LayoutKind.Sequential)]
 internal struct Rect { public int Left,Top,Right,Bottom; public Rectangle Area{get{return Rectangle.FromLTRB(Left,Top,Right,Bottom);}} }
 [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
 [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder result,int length);
 internal static bool DesktopActive(IntPtr front){
    if(front==IntPtr.Zero)return false;
    if(front==GetShellWindow()||front==GetDesktopWindow())return true;
    var name=new System.Text.StringBuilder(64);
    if(GetClassName(front,name,name.Capacity)==0)return false;
    return name.ToString()=="Progman"||name.ToString()=="WorkerW";
 }
 internal delegate void WinEvent(IntPtr hook,uint id,IntPtr hwnd,int obj,int child,uint thread,uint time);
 [DllImport("user32.dll")] internal static extern IntPtr SetWinEventHook(uint first,uint last,
    IntPtr module,WinEvent callback,uint process,uint thread,uint flags);
 [DllImport("user32.dll")] internal static extern bool UnhookWinEvent(IntPtr hook);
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
 internal static IntPtr SingleClient(){
    IntPtr found=IntPtr.Zero;
    int count=0;
    foreach(var p in Process.GetProcessesByName(ClientProcess))using(p){
       try{
         var h=p.MainWindowHandle;
         if(Chat(h)&&ClientSizeOk(h)){count++;found=h;}
       }catch(InvalidOperationException){}catch(Win32Exception){}
    }
    return count==1?found:IntPtr.Zero;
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
          Process proc=null;
          try{
             proc=Process.GetProcessById(pid);
             if(proc.ProcessName.Equals(ClientProcess,StringComparison.OrdinalIgnoreCase)&&!proc.HasExited){
                if(client!=null)client.Dispose();
                client=proc;proc=null;return true;
             }
          }finally{if(proc!=null)proc.Dispose();}
       }catch(InvalidOperationException){}catch(Win32Exception){}catch(ArgumentException){}
       other=pid;ignoredAt=Environment.TickCount;return false;
    }
 }
 internal static bool Chat(IntPtr h) {
    if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h)||GetWindow(h,4)!=IntPtr.Zero)return false;
    int pid,cloaked;
    GetWindowThreadProcessId(h,out pid);
    if(DwmGetWindowAttribute(h,14,out cloaked,4)==0 && cloaked!=0)return false;
    return Matches(pid);
 }
 // Only the host bounds, display scale and explicit settings determine the
 // canvas. The accessibility tree can change on every page or keystroke.
 internal static Rectangle Fit(Rectangle visible,double scale,int spaceRight,Preferences config,out bool focus) {
    focus=config.mode=="focus";
    int min=(int)(95*scale),atRight=spaceRight-(int)(18*scale)-config.offset;
    if(visible.Height<340*scale||visible.Width<450*scale)return Rectangle.Empty;
    bool external=atRight>=min && config.outside;
    int right=visible.Right-(int)Math.Ceiling(5*scale);
    if(external&&atRight<148*scale)focus=true;
    bool tall=!focus;
    double ratio=tall?(1650.0/1584):1.0;
    double maxWidth=external?atRight:Math.Min(visible.Width*.42,right-visible.Left-config.offset);
    int reserve=(int)Math.Ceiling(37*scale);
    int top=visible.Top+(int)Math.Max(82*scale,visible.Height*.315);
    int bottom=visible.Bottom-reserve;
    if(bottom-top<82*scale)return Rectangle.Empty;
    double intended=tall?visible.Height*.555:109*scale;
    int height=(int)Math.Floor(Math.Min(Math.Min(1620,Math.Min(intended*config.size/100.0,maxWidth/ratio)),bottom-top));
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
