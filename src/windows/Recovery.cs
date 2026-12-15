using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.IO;
using Microsoft.Win32.SafeHandles;
namespace Astral {
internal static class Recovery {
  static EventWaitHandle pulse,stop;
  internal static bool Managed{get;private set;}
  internal const int IdleExit=23;
  static readonly Stopwatch beat=Stopwatch.StartNew();
  sealed class ChildExit : WaitHandle {
    internal ChildExit(Process child){SafeWaitHandle=new SafeWaitHandle(child.Handle,false);}
  }
  internal static void Note(string status){
    try{
      var path=Path.Combine(Program.Data,"recovery.log");
      if(File.Exists(path)&&new FileInfo(path).Length>131072)File.Copy(path,path+".old",true);
      var line=DateTime.Now.ToString("s")+" "+status+Environment.NewLine;
      if(File.Exists(path)&&new FileInfo(path).Length>131072)File.WriteAllText(path,line);
      else File.AppendAllText(path,line);
    }catch(IOException){}catch(UnauthorizedAccessException){}
  }
  internal static void Attach(string key){
    Managed=key.StartsWith(@"Local\Astral-session-",StringComparison.Ordinal);
    pulse=EventWaitHandle.OpenExisting(key);
    stop=EventWaitHandle.OpenExisting(key+"-stop");
  }
  // Only the active renderer signals UI progress. There is no polling loop
  // in the launcher, and no heartbeat at all while waiting for Codex.
  internal static void Beat(){
    if(pulse!=null&&beat.ElapsedMilliseconds>=8000){pulse.Set();beat.Restart();}
  }
  internal static void Quit(){if(stop!=null)stop.Set();}
  internal static bool Retry(ref int failures,TimeSpan age){
    if(age.TotalMinutes>=5)failures=0;
    return ++failures<=3;
  }
  internal static int Run(bool login){
    bool first;
    string name=Program.Test?@"Local\AstralCompanion-recovery-test":@"Local\AstralCompanion-recovery";
    using(var singleton=new Mutex(true,name,out first)){
      if(!first)return 0;
      Note((login?"session entry ":"manual entry ")+Application.ProductVersion+" pid "+Process.GetCurrentProcess().Id);
      string key=(login?@"Local\Astral-session-":@"Local\Astral-")+Guid.NewGuid().ToString("N");
      using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,key))
      using(var done=new EventWaitHandle(false,EventResetMode.ManualReset,key+"-stop")){
        int failures=0;
        bool wait=login;
        for(;;){
          if(wait&&!Standby.AwaitClient())return 0;
          wait=false;
          signal.Reset();
          var age=Stopwatch.StartNew();
          try{
          using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--follow "+key){
              UseShellExecute=false,WorkingDirectory=Program.Base}))
          using(var exited=new ChildExit(child)){
            Note("started "+child.Id);
            var events=new WaitHandle[]{done,exited,signal};
            for(;;){
              int result=WaitHandle.WaitAny(events,65000);
              if(result==0){Note("requested stop");return 0;}
              if(result==1)break;
              if(result==2||signal.WaitOne(0))continue;
              if(done.WaitOne(0))return 0;
              Note("UI timeout "+child.Id);
              try{child.Kill();}catch(InvalidOperationException){}
              if(!child.WaitForExit(8000)){Note("timeout stopping renderer");return 2;}
              break;
            }
            if(done.WaitOne(0)){Note("stopped");return 0;}
            if(child.ExitCode==IdleExit){Note("released renderer");wait=true;continue;}
            if(child.ExitCode==0){Note("clean exit");return 0;}
            Note("unexpected exit "+child.ExitCode);
          }
          }catch(System.ComponentModel.Win32Exception e){Note("process error "+e.NativeErrorCode);}
          if(!Retry(ref failures,age.Elapsed)){Note("retry limit");return 1;}
          if(done.WaitOne(2000*failures))return 0;
          wait=true;
        }
      }
    }
  }
}
}
