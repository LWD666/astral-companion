using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;

namespace Astral {
internal class Library {
 public int version=1;
 public string skin="robin";
 public Preferences robin=new Preferences();
 public Preferences firefly=new Preferences{isFirefly=true,fps=60};
 internal Preferences Current{get{return skin=="firefly"?firefly:robin;}}
 internal void Validate(){
    if(skin!="firefly")skin="robin";
    if(robin==null)robin=new Preferences();
    if(firefly==null)firefly=new Preferences{fps=60};
    robin.isFirefly=false;firefly.isFirefly=true;
    robin.Clamp();firefly.Clamp();
 }
 internal static Library Load(){
   var book=new Library();
   if(Program.Test)return book;
   if(File.Exists(Program.Config)){
     try{
       var data=Program.Json.Deserialize<Library>(File.ReadAllText(Program.Config));
       if(data!=null&&data.version==1){data.Validate();return data;}
     }catch(Exception){Recovery.Note("Could not read current profiles");}
     // Retain evidence of a broken prior profile. The following save is atomic.
     try{File.Copy(Program.Config,Program.Config+"."+DateTime.UtcNow.Ticks+".bak");}catch(IOException){}
   }
   string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AstralCompanion");
   foreach(var name in new[]{"Firefly","Robin-Summer"}){
      try{
         var file=Path.Combine(root,name,"preferences.json");
         if(!File.Exists(file)||new FileInfo(file).Length>65536)continue;
         var imported=Program.Json.Deserialize<Preferences>(File.ReadAllText(file));
         if(imported==null)continue;
         if(name=="Firefly")book.firefly=imported;else book.robin=imported;
      }catch(Exception){Recovery.Note("Could not import "+name);}
   }
   book.Validate();return book;
 }
 internal void Store(){
   if(Program.Test)return;
   Validate();
   var tmp=Program.Config+"."+Guid.NewGuid().ToString("N")+".tmp";
   File.WriteAllText(tmp,Program.Json.Serialize(this));
   for(int i=0;i<5;i++){
     try{if(File.Exists(Program.Config))File.Replace(tmp,Program.Config,null);else File.Move(tmp,Program.Config);return;}
     catch(IOException){Thread.Sleep(45*(i+1));}
   }
   throw new IOException("未能保存本机设置，原设置仍保留。");
 }
 internal void Reset(){
    if(skin=="firefly")firefly=new Preferences{isFirefly=true,fps=60};
    else robin=new Preferences();
    Validate();
 }
 internal static bool Set(Preferences p,string key,string value){
   bool b=value=="1"||value=="true";
   bool boolean=b||value=="0"||value=="false";
   int n;bool number=Int32.TryParse(value,out n);
   switch(key){
     case "visible":if(!boolean)return false;p.visible=b;break;
     case "mode":if(value!="focus"&&value!="companion")return false;p.mode=value;break;
     case "fps":if(n!=30&&n!=60)return false;p.fps=n;break;
     case "pose":if(!new[]{"signing","idle","listen","song2"}.Contains(value))return false;p.pose=value;break;
     case "theme":if(!new[]{"dark","light","auto"}.Contains(value))return false;p.theme=value;break;
     case "anchor":if(!new[]{"top","bottom","center"}.Contains(value))return false;p.anchor=value;break;
     case "size":if(!number)return false;p.size=n;break;
     case "depth":if(!number)return false;p.depth=n;break;
     case "offset":if(!number)return false;p.offset=n;break;
     case "amount":if(!number)return false;p.amount=n;break;
     case "opacity":if(!number)return false;p.opacity=n;break;
     case "scene":if(!boolean)return false;p.scene=b;break;
     case "launch":if(!boolean)return false;p.launch=b;break;
     case "allowClick":if(!boolean)return false;p.allowClick=b;break;
     case "hourglass":if(!boolean)return false;p.hourglass=b;break;
     case "reduced":if(!boolean)return false;p.reduced=b;break;
     case "lights":if(!boolean)return false;p.lights=b;break;
     case "particles":if(!boolean)return false;p.particles=b;break;
     case "outside":if(!boolean)return false;p.outside=b;break;
     default:return false;
   }
   p.Clamp();return true;
 }
}
}
