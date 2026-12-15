using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace Astral {
// Dormant state of the same launcher. No WebView, timers, process scans,
// keyboard/mouse hooks or injected code. Listen only for a foreground change.
internal sealed class Standby:ApplicationContext {
    internal delegate void Callback(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint thread,uint timestamp);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint lo,uint hi,IntPtr module,
        Callback callback,uint pid,uint tid,uint flags);
    [DllImport("user32.dll")] internal static extern bool UnhookWinEvent(IntPtr handle);
    internal static IntPtr Watch(Callback listener){
        // EVENT_SYSTEM_FOREGROUND, OUTOFCONTEXT | SKIPOWNPROCESS.
        return SetWinEventHook(3,3,IntPtr.Zero,listener,0,0,2);
    }
    readonly Callback callback;
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly NotifyIcon tray;
    readonly IntPtr hook;
    bool launch,ended,released;
    Standby(){
        menu.Items.Add("退出陪伴",null,delegate{Finish(false);});
        tray=new NotifyIcon{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application,
            Text="星轨伴行 · 等待打开 Codex",ContextMenuStrip=menu,Visible=!Program.Test};
        callback=Activated;
        hook=Watch(callback);
    }
    void Activated(IntPtr handle,uint evt,IntPtr hwnd,int obj,int child,uint thread,uint timestamp){
        if(ended||hwnd==IntPtr.Zero)return;
        if(Native.Chat(hwnd))Finish(true);
    }
    void Finish(bool start){
        if(ended)return;
        ended=true;launch=start;
        ExitThread();
    }
    protected override void Dispose(bool disposing){
        if(disposing&&!released){
            released=true;
            if(hook!=IntPtr.Zero)UnhookWinEvent(hook);
            tray.Visible=false;tray.Dispose();menu.Dispose();
            GC.KeepAlive(callback);
        }
        base.Dispose(disposing);
    }
    internal static bool AwaitClient(){
        if(Native.SingleClient()!=IntPtr.Zero)return true;
        using(var idle=new Standby()){
            // Subscribe before re-checking, so a fast relaunch is never lost.
            if(Native.SingleClient()!=IntPtr.Zero)return true;
            if(idle.hook==IntPtr.Zero){
                Recovery.Note("foreground event unavailable, leaving standby");
                return false;
            }
            Recovery.Note("standby");
#if SESSION_TEST
            Program.TestWake(h=>idle.Activated(IntPtr.Zero,3,h,0,0,0,0));
#endif
            Application.Run(idle);
            Recovery.Note(idle.launch?"client activated":"standby exit");
            return idle.launch;
        }
    }
}
}
