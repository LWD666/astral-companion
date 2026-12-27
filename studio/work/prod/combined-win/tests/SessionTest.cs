using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
namespace Astral {
    internal static class Native {
        // Test only. No actual Codex or other desktop windows are touched.
        internal static IntPtr SingleClient(){return IntPtr.Zero;}
        [DllImport("user32.dll")] internal static extern IntPtr GetDesktopWindow();
        internal static bool Chat(IntPtr hwnd){return hwnd==GetDesktopWindow();}
    }
    internal static class Program {
        internal static readonly string Base=AppDomain.CurrentDomain.BaseDirectory;
        internal static readonly string Data=Path.Combine(Base,"isolated");
        internal static readonly bool Test=true;
        internal const uint TestEvent=0xA173;
        const int HostCloses=10;
        static int wakes,cleanQueues;
        [DllImport("user32.dll")] static extern void NotifyWinEvent(uint evt,IntPtr hwnd,int obj,int child);
        [DllImport("user32.dll",EntryPoint="PeekMessageW")]
        static extern bool PeekMessage([Out] byte[] msg,IntPtr hwnd,uint lo,uint hi,uint remove);
        internal static void CheckQueue(){
            // WM_QUIT, PM_NOREMOVE. This assertion must never drain the queue.
            if(PeekMessage(new byte[64],IntPtr.Zero,18,18,0)){
                Recovery.Note("FAIL leftover WM_QUIT");
                Console.WriteLine(File.ReadAllText(Path.Combine(Data,"recovery.log")));
                Environment.Exit(5);
            }
            ++cleanQueues;
        }
        static void TestDelayedExit(){
            using(var done=new ManualResetEvent(false))
            using(var exited=new ManualResetEvent(false)){
                string path=Path.Combine(Data,"recovery.log");
                // Let the supervisor actually enter its delayed branch before
                // signalling. A busy machine can delay JIT longer than a sleep.
                var end=new Thread(delegate(){
                    var elapsed=Stopwatch.StartNew();
                    while(!File.Exists(path)&&elapsed.ElapsedMilliseconds<15000)Thread.Sleep(50);
                    exited.Set();
                });
                end.Start();
                bool retry=Recovery.AwaitExit(done,exited,0);
                end.Join();
                if(!retry||!exited.WaitOne(0))throw new Exception("slow teardown");
                done.Set();
                if(Recovery.AwaitExit(done,exited,1))throw new Exception("quit lost");
                var log=File.ReadAllText(path);
                if(!log.Contains("delayed renderer exit confirmed"))throw new Exception("did not exercise delayed exit");
                Console.WriteLine("PASS delayed exit, no early relaunch, stop overrides retry");
            }
        }
        internal static void TestWake(Control dispatch,Action quit){
            if(++wakes==HostCloses+3){
                dispatch.BeginInvoke(quit);
                return;
            }
            if(wakes>HostCloses+3)Environment.Exit(6);
            // A Timer.Tick callback alone never reproduced the bug. Send a
            // private WinEvent from a different process, using the desktop
            // handle as a stable mock ID. No actual foreground change.
            var args="--event "+(wakes==1?2200:120);
            Process.Start(new ProcessStartInfo(Application.ExecutablePath,args){
                UseShellExecute=false,CreateNoWindow=true
            }).Dispose();
        }
        [STAThread] static int Main(string[] args){
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Directory.CreateDirectory(Data);
            if(args.Length==2&&args[0]=="--event"){
                Thread.Sleep(int.Parse(args[1]));
                IntPtr mock=Native.GetDesktopWindow();
                for(int i=0;i<3;i++)NotifyWinEvent(TestEvent,mock,-4,0);
                Thread.Sleep(100);
                return 0;
            }
            if(args.Length==2&&args[0]=="--follow"){
                Recovery.Attach(args[1]);
                string marker=Path.Combine(Data,"runs.txt");
                File.AppendAllText(marker,"x");
                int n=File.ReadAllText(marker).Length;
                Thread.Sleep(300);
                if(n<=HostCloses){Recovery.Note("QA host closed "+n);return Recovery.IdleExit;}
                if(n==HostCloses+1){Recovery.Note("QA renderer failed");return 1;}
                if(n==HostCloses+2){Recovery.Note("QA tray quit");Recovery.Quit();return 0;}
                return 3;
            }
            TestDelayedExit();
            var rc=Recovery.Run(true);
            if(rc!=0||wakes!=HostCloses+2||Standby.AwaitClient())return 7;
            var log=File.ReadAllText(Path.Combine(Data,"recovery.log"));
            Console.WriteLine(log);
            if(wakes!=HostCloses+3||cleanQueues!=wakes||
               File.ReadAllText(Path.Combine(Data,"runs.txt"))!=new string('x',HostCloses+2)||
               !log.Contains("standby tray quit")||!log.Contains("retry 1 ")||
               !log.Contains("requested stop")||log.Contains("standby loop interrupted"))return 8;
            Console.WriteLine("PASS "+HostCloses+" host closes, "+cleanQueues+" clean queues, retry and both quits");
            Console.WriteLine("PASS session");
            return 0;
        }
    }
}
