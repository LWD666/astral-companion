using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
namespace Astral {
    internal static class Native {
        // Test only. No actual Codex or other desktop windows are touched.
        internal static IntPtr SingleClient(){return IntPtr.Zero;}
        internal static bool Chat(IntPtr hwnd){return hwnd.ToInt64()==7234;}
    }
    internal static class Program {
        internal static readonly string Base=AppDomain.CurrentDomain.BaseDirectory;
        internal static readonly string Data=Path.Combine(Base,"isolated");
        internal const bool Test=true;
        static int wakes;
        internal static void TestWake(Action<IntPtr> deliver){
            if(++wakes>3)throw new Exception("extra wake");
            var sw=Stopwatch.StartNew();
            var cpu=Process.GetCurrentProcess().TotalProcessorTime;
            var t=new System.Windows.Forms.Timer{Interval=2200};
            t.Tick+=delegate{
                t.Stop(); t.Dispose();
                var use=Process.GetCurrentProcess().TotalProcessorTime-cpu;
                Recovery.Note("QA dormant wall="+sw.ElapsedMilliseconds+"ms CPU="+use.TotalMilliseconds+"ms");
                deliver((IntPtr)578);
                deliver((IntPtr)7234);
            };
            t.Start();
        }
        [STAThread] static int Main(string[] args){
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Directory.CreateDirectory(Data);
            if(args.Length==2&&args[0]=="--follow"){
                Recovery.Attach(args[1]);
                string marker=Path.Combine(Data,"runs.txt");
                File.AppendAllText(marker,"x");
                int n=File.ReadAllText(marker).Length;
                Thread.Sleep(300);
                if(n==1){Recovery.Note("QA host closed");return Recovery.IdleExit;}
                if(n==2){Recovery.Note("QA renderer failed");return 1;}
                if(n==3){Recovery.Note("QA tray quit");Recovery.Quit();return 0;}
                return 3;
            }
            var rc=Recovery.Run(true);
            if(rc!=0||wakes!=3||File.ReadAllText(Path.Combine(Data,"runs.txt"))!="xxx")throw new Exception("flow");
            Console.WriteLine(File.ReadAllText(Path.Combine(Data,"recovery.log")));
            Console.WriteLine("PASS session");
            return 0;
        }
    }
}
