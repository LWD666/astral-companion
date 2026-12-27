using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Drawing;
using System.Drawing.Imaging;
using Microsoft.Web.WebView2.Core;
namespace Astral {
internal sealed partial class Surface {
    // QA opt-in. Only capture our own local WebViews, never screen pixels or
    // another application's window. No access to the host's document.
    bool savedScene, savingScene;
    static bool ProofOn(bool movie=false){
       if(Program.Test)return false;
       try{
           var f=new FileInfo(Path.Combine(Program.Data,"check-315.once"));
           if(!f.Exists||f.Length>12)return false;
           var age=(DateTime.UtcNow-f.LastWriteTimeUtc).TotalMinutes;
           var key=File.ReadAllText(f.FullName).Trim();
           return age>=0&&age<20&&(key=="3.1.5"||(!movie&&key=="stage-3.1.5"));
       }catch{return false;}
    }
    async Task<bool> ProofImage(CoreWebView2 v,string name,Func<bool> valid){
       if(!ProofOn()||!valid())return false;
       try{
          using(var s=new MemoryStream()){
            await v.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,s);
            if(!valid()||closing)return false;
            s.Position=0;
            using(var b=new Bitmap(s)){
               int n;
               var colors=PixelTest.Count(b,out n);
               if(colors<250||n<260)return false;
               var where=Directory.CreateDirectory(Path.Combine(Program.Data,"checks-315"));
               File.WriteAllBytes(Path.Combine(where.FullName,name+".png"),s.ToArray());
               Recovery.Note("own layer "+name+" "+b.Width+"x"+b.Height+" palette "+colors);
               return true;
            }
          }
       }catch(Exception ex){Recovery.Note("proof skipped "+ex.GetType().Name);return false;}
    }
    async void FilmObserved(LaunchFilm f,CoreWebView2 v){
       Recovery.Note("splash visible "+profiles.skin+" aboveHost="+f.AboveHost+" elapsed="+startup.ElapsedMilliseconds);
       if(!ProofOn(true))return;
       try{
          await Task.Delay(920);
          if(film!=f||closing||!f.AboveHost)return;
          await ProofImage(v,"opening-"+profiles.skin,()=>!closing&&film==f&&f.AboveHost);
          if(!IsFirefly){
            await Task.Delay(1130);
            await ProofImage(v,"mark-robin",()=>!closing&&film==f&&f.AboveHost);
          }
       }catch(Exception){/* optional local observation only */}
    }
    async void ObserveStage(){
       if(savingScene||savedScene||IsFirefly||Program.Test||!active||closing||!prefs.scene||!ProofOn())return;
       savingScene=true;
       try{
          for(int retry=0;retry<18&&film!=null&&!closing;retry++)await Task.Delay(250);
          await Task.Delay(960);
          for(int retry=0;retry<12&&!closing&&active&&(seatQuiet.IsRunning&&seatQuiet.ElapsedMilliseconds<2200||seatGrowing.IsRunning&&seatGrowing.ElapsedMilliseconds<340);retry++)await Task.Delay(225);
          if(closing||IsFirefly||!active||film!=null||!ready)return;
          string flags=await core.ExecuteScriptAsync("JSON.stringify([!document.getElementById('coast').hidden,Robin.gpu,Robin.frames>1,!document.getElementById('festival').hidden,!document.getElementById('sunlit').hidden])");
          if(closing||!active||IsFirefly||!ready)return;
          bool stacked=Native.GetWindow(target,3)==plane.Handle;
          Recovery.Note("stage visible,gpu,moving,decor,sun="+flags+" aboveHost="+stacked+" hotSpot="+(spot!=null&&spot.Visible));
          if(!stacked||!flags.Contains("[true,true,true"))return;
          // Log only our own plate geometry for the short, opt-in local check.
          var frame=liveFrame==null?null:liveFrame.layout;
          if(frame!=null&&frame.actor!=null&&frame.composer!=null){
             int inset=frame.composer[0]+frame.composer[2]-frame.client[0];
             Recovery.Note("own actor "+String.Join(",",frame.actor)+" sidebarEstimate="+(inset>55*frame.scale?"open":inset< -55*frame.scale?"offset":"closed")+" faceAligned="+(spot!=null&&spot.Visible&&spot.Bounds==HeadSpot.Mask(destination,"signing")));
          }
          savedScene=await ProofImage(core,"stage-robin",()=>!closing&&!IsFirefly&&ready&&active&&film==null&&Native.GetWindow(target,3)==plane.Handle);
       }catch(Exception){/* optional local observation only */}
       finally{savingScene=false;}
    }
}
}
