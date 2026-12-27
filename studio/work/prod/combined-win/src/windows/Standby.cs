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
#if SESSION_TEST
        const uint activation=Program.TestEvent;
#else
        // EVENT_SYSTEM_FOREGROUND, OUTOFCONTEXT | SKIPOWNPROCESS.
        const uint activation=3;
#endif
        return SetWinEventHook(activation,activation,IntPtr.Zero,listener,0,0,2);
    }
    readonly Callback callback;
    readonly Control dispatch=new Control();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly NotifyIcon tray;
    readonly IntPtr hook;
    bool launch,queued,ended,released;
    Standby(){
        dispatch.CreateControl();
        menu.Items.Add("退出陪伴",null,delegate{Finish(false);});
#if !SESSION_TEST
        menu.Items.Insert(0,new ToolStripMenuItem("打开独立欣赏窗",null,delegate{Program.Studio();}));
#endif
        tray=new NotifyIcon{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application,
            Text="星轨伴行 · 等待打开 Codex",ContextMenuStrip=menu,Visible=!Program.Test};
        callback=Activated;
        hook=Watch(callback);
    }
    void Activated(IntPtr handle,uint evt,IntPtr hwnd,int obj,int child,uint thread,uint timestamp){
        if(ended||released||queued||hwnd==IntPtr.Zero||!Native.Chat(hwnd))return;
        // WinEvent callbacks can run inside GetMessage. Calling ExitThread
        // there leaves WM_QUIT queued for the next Application.Run on this
        // thread. Finish from a normal dispatched message, once per wake.
        queued=true;
        dispatch.BeginInvoke(new Action(delegate{Finish(true);}));
    }
    void Finish(bool start){
        if(ended||released)return;
        ended=true;launch=start;
        ExitThread();
    }
    protected override void Dispose(bool disposing){
        if(disposing&&!released){
            released=true;
            if(hook!=IntPtr.Zero)UnhookWinEvent(hook);
            tray.Visible=false;tray.Dispose();menu.Dispose();dispatch.Dispose();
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
            Program.TestWake(idle.dispatch,()=>idle.menu.Items[0].PerformClick());
#endif
            Application.Run(idle);
            Recovery.Note(idle.launch?"client activated":idle.ended?"standby tray quit":"standby loop interrupted");
#if SESSION_TEST
            Program.CheckQueue();
#endif
            return idle.launch;
        }
    }
}
}
