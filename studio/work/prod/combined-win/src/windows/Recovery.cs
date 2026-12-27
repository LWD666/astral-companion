using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.IO;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
namespace Astral {
internal static class Recovery {
  static EventWaitHandle pulse,stop;
  internal static bool Managed{get;private set;}
  internal const int IdleExit=23;
  static readonly Stopwatch beat=Stopwatch.StartNew();
  [StructLayout(LayoutKind.Sequential)]
  struct MemoryStatus {
    public uint length,load;
    public ulong total,available,totalPage,freePage,totalVirtual,freeVirtual,extended;
  }
  [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
  internal static bool Pressure(bool low,uint load,ulong freeMiB){
    return low ? load>=85||freeMiB<3072 : load>=90||freeMiB<2048;
  }
  internal static bool MemoryLow(bool previous){
    var m=new MemoryStatus{length=(uint)Marshal.SizeOf(typeof(MemoryStatus))};
    return GlobalMemoryStatusEx(ref m)?Pressure(previous,m.load,m.available>>20):previous;
  }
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
    Managed=key.StartsWith(@"Local\AstralDeck-session-",StringComparison.Ordinal);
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
  // Never replace a renderer while the previous process still owns the
  // window, mutex or WebView profile. A slow teardown is not a user quit.
  internal static bool AwaitExit(WaitHandle done,WaitHandle exited,int grace){
    var ends=new[]{done,exited};
    int answer=WaitHandle.WaitAny(ends,grace);
    if(answer==WaitHandle.WaitTimeout){
      Note("renderer stop delayed; waiting for exit event");
      answer=WaitHandle.WaitAny(ends);
      if(answer==1)Note("delayed renderer exit confirmed");
    }
    return answer==1;
  }
  internal static int Delay(int failures,bool lowMemory){
    return (lowMemory?15000:2000)*failures;
  }
  internal static int Run(bool login){
    bool first;
    string name=Program.Test?@"Local\AstralDeck-recovery-test":@"Local\AstralDeck-recovery";
    using(var singleton=new Mutex(true,name,out first)){
      if(!first)return 0;
      Note((login?"session entry ":"manual entry ")+Application.ProductVersion+" pid "+Process.GetCurrentProcess().Id);
      string key=(login?@"Local\AstralDeck-session-":@"Local\AstralDeck-")+Guid.NewGuid().ToString("N");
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
            bool heard=false,timedOut=false;
            for(;;){
              int result=WaitHandle.WaitAny(events,heard?65000:120000);
              if(result==0){Note("requested stop");return 0;}
              if(result==1)break;
              if(result==2||signal.WaitOne(0)){heard=true;continue;}
              if(done.WaitOne(0))return 0;
              timedOut=true;
              Note((heard?"UI timeout ":"startup timeout ")+child.Id);
              try{child.Kill();}catch(InvalidOperationException){}
              catch(System.ComponentModel.Win32Exception ex){
                Note("stop pending "+ex.NativeErrorCode);
                int resumed=WaitHandle.WaitAny(events);
                if(resumed==0)return 0;
                if(resumed==2){heard=true;timedOut=false;continue;}
              }
              if(!AwaitExit(done,exited,8000))return 0;
              break;
            }
            if(done.WaitOne(0)){Note("stopped");return 0;}
            if(!timedOut&&child.ExitCode==IdleExit){Note("released renderer");wait=true;continue;}
            if(!timedOut&&child.ExitCode==0){Note("clean exit");return 0;}
            Note("unexpected exit "+child.ExitCode);
          }
          }catch(System.ComponentModel.Win32Exception e){Note("process error "+e.NativeErrorCode);}
          if(!Retry(ref failures,age.Elapsed)){Note("retry limit");return 1;}
          int delay=Delay(failures,!Program.Test&&MemoryLow(false));
          Note("retry "+failures+" in "+delay/1000+"s");
          if(done.WaitOne(delay))return 0;
          wait=true;
        }
      }
    }
  }
}
}
