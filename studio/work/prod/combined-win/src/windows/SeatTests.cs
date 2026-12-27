using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
namespace Astral {
internal sealed partial class Surface {
 // Render only the companion's WebView over a synthetic client. All sizes in
 // this fixture are physical pixels and never include the taskbar.
 static Clearance SeatLayout(Rectangle frame,bool open){
    int x=open?1090:800;
    // Recreate the taller message example. The editor bounds refer to the
    // inner text control, not the outside edge of the rounded input card.
    var measure=new Clearance{window=frame,editor=new Rectangle(frame.Left+x+25,frame.Top+1624,1422,73),guard=frame.Left+x+1493};
    int[,] boxes={{0,346,1473,410},{0,831,1270,29},{0,915,350,30},{0,1000,487,30},
       {0,1082,1444,32},{0,1136,1253,30},{0,1216,792,34},{0,1310,470,86},
       {1160,1336,69,44},{1296,1328,154,64},{0,1461,261,35}};
    for(int i=0;i<boxes.GetLength(0);i++){
       var b=new Rectangle(frame.Left+x+boxes[i,0],frame.Top+boxes[i,1],boxes[i,2],boxes[i,3]);
       if(b.Bottom>=frame.Top+frame.Height*.43&&b.Right>frame.Left+frame.Width*.52&&b.Left<frame.Right-24)
           measure.Block(b);
    }
    return measure;
 }
 async Task<Bitmap> LayerStill(){
    await Task.Delay(180);
    Require(await core.ExecuteScriptAsync("(()=>{Robin.configure({active:true,manual:true});return !document.getElementById('anchor').hidden&&Robin.seek(0,-1)})()")=="true","fixed visible idle frame");
    await Task.Delay(180);
    using(var ms=new MemoryStream()){
       await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,ms);ms.Position=0;
       using(var img=new Bitmap(ms)){
          Require(img.Width==3072&&img.Height==1824&&img.GetPixel(2750,1300).A+img.GetPixel(2810,1230).A+img.GetPixel(2700,1260).A+img.GetPixel(2760,1250).A>0,"non-empty right stage");
          return (Bitmap)img.Clone();
       }
    }
 }
 static double Coverage(Bitmap clipped,Bitmap raw,Rectangle r){
    r.Intersect(new Rectangle(0,0,raw.Width,raw.Height));
    long a=0,b=0;
    for(int y=r.Top;y<r.Bottom;y+=2)for(int x=r.Left;x<r.Right;x+=2){
       a+=clipped.GetPixel(x,y).A;b+=raw.GetPixel(x,y).A;
    }
    if(b<5120)throw new InvalidDataException("missing reference art "+r);
    return (double)a/b;
 }
 static Rectangle DetailAt(Rectangle plate,int l,int t,int r,int b){
    return Rectangle.FromLTRB(plate.Left+plate.Width*l/100,plate.Top+plate.Height*t/100,
         plate.Left+plate.Width*r/100,plate.Top+plate.Height*b/100);
 }
 static int ActorLeaks(Bitmap img,int[] f){
    int bad=0;
    for(int y=f[1]+4;y<f[3]-4;y++)for(int x=f[0]+4;x<f[2]-4;x++){
        if((y<f[1]+38||y>f[3]-38)&&(x<f[0]+38||x>f[2]-38))continue;
        if(img.GetPixel(x,y).A!=0)bad++;
    }
    return bad;
 }
 async Task SeatExamples(Rectangle frame){
   if(!Program.Test||!follow)throw new InvalidOperationException("isolated tests only");
   foreach(bool open in new[]{true,false}){
     var m=SeatLayout(frame,open);
     var cfg=new Preferences{foreground=true,fps=30,amount=0,pose="signing",daylight=true};
     string name=open?"Open":"Closed";
     bool compact;
     var fit=Native.FitRect(frame,frame,2,cfg,out compact,m);
     var actor=Native.Artwork(frame,fit,cfg,2,compact,m);
     var local=actor;local.Offset(-frame.X,-frame.Y);
     cfg.layout=MapStage(frame,actor,m.editor,m.guard,2,false,Rectangle.Empty);
     m.Project(cfg.layout,frame,actor,2);
     ApplyFrame(cfg,frame,actor,true);
     using(var img=await LayerStill()){
         DayCanvas(img,open,false,"Seat");
         img.Save(Path.Combine(Program.Proof,"SeatLayer"+name+".png"),ImageFormat.Png);
         var palette=new[]{"#181e41","#43536b","#075688"};
         int x=open?1090:800;
         Contrast(img,new Rectangle(x,1082,1444,32),"long text "+name,palette,"#f0faff");
         Contrast(img,new Rectangle(x+1160,1336,69,44),"undo "+name,palette,"#ffffff");
         Contrast(img,new Rectangle(x+1296,1328,154,64),"button "+name,palette,"#ffffff");
         Contrast(img,new Rectangle(x,1610,1425,170),"entry "+name,palette,"#ffffff");
     }
     cfg.scene=false;
     ApplyFrame(cfg,frame,actor,true);
     using(var masked=await LayerStill()){
        int leaks=ActorLeaks(masked,cfg.layout.front);
        Require(leaks==0,"zero actor pixels in composer "+name+" leaks="+leaks);
        cfg.layout.reading=new int[0];
        ApplyFrame(cfg,frame,actor,true);
        using(var cardOnly=await LayerStill()){
           double outside=Coverage(masked,cardOnly,local);
           Program.Log(String.Format(System.Globalization.CultureInfo.InvariantCulture,"OUTSIDE {0} visible={1:F5}",name,outside));
           Require(outside>.92,"only local text and button avoidance "+name);
           cardOnly.Save(Path.Combine(Program.Proof,"SeatCard"+name+".png"),ImageFormat.Png);
        }
        cfg.layout.front=null;
        ApplyFrame(cfg,frame,actor,true);
        using(var full=await LayerStill()){
           var whole=Coverage(masked,full,local);
           var lockRatio=Coverage(masked,full,DetailAt(local,15,7,54,34));
           var legs=Coverage(masked,full,DetailAt(local,20,38,49,84));
           var shoes=Coverage(masked,full,DetailAt(local,4,85,23,99));
           var skirt=Coverage(masked,full,DetailAt(local,35,65,76,96));
           Program.Log(String.Format(System.Globalization.CultureInfo.InvariantCulture,
              "SEAT {0} rect={1},{2},{3},{4} whole={5:F5} hair={6:F5} legs={7:F5} shoes={8:F5} skirt={9:F5}",
              name,local.X,local.Y,local.Width,local.Height,whole,lockRatio,legs,shoes,skirt));
           masked.Save(Path.Combine(Program.Proof,"SeatActor"+name+".png"),ImageFormat.Png);
           full.Save(Path.Combine(Program.Proof,"SeatFull"+name+".png"),ImageFormat.Png);
           double head=Coverage(masked,full,DetailAt(local,56,2,88,39));
           double ink=Coverage(masked,full,DetailAt(local,61,39,94,70));
           Require(head>.99&&ink>.99&&lockRatio>.85&&whole>.72&&skirt>.69&&legs>.55&&shoes<.35,
              "intact hair, face and autograph with shins behind native input "+name);
        }
     }
     using(var spotTest=new HeadSpot(delegate{})){
        spotTest.Align(plane,"signing",actor);
        Require(spotTest.Visible&&spotTest.Bounds==HeadSpot.Mask(actor,"signing")&&spotTest.Left>=m.guard&&
            !spotTest.Bounds.IntersectsWith(m.editor),"native head follows fitted pose "+name);
        spotTest.Hide();
     }
     await core.ExecuteScriptAsync("Robin.configure({active:true,manual:false})");
   }
   await SeatMotion(frame);
 }
 async Task SeatMotion(Rectangle frame){
   var m=SeatLayout(frame,true);bool compact;
   var cfg=new Preferences{foreground=true,pose="signing",daylight=true,scene=true};
   var fit=Native.FitRect(frame,frame,2,cfg,out compact,m);
   var small=Native.Artwork(frame,fit,cfg,2,compact,m,true);
   var seat=Native.Artwork(frame,fit,cfg,2,compact,m);
   var full=new Clearance{window=frame,editor=m.editor,guard=m.guard};
   var free=Native.Artwork(frame,fit,cfg,2,compact,full);
   Require(small==seat&&seat==free&&free.Width>=900&&HeadSpot.Mask(seat,"signing").Left>=m.guard,
      "no zoom between scrolling, empty and populated frames");
   foreach(var action in new[]{"scroll","rest","empty","closed","rest"}){
      var layout=action=="closed"?SeatLayout(frame,false):action=="empty"?full:m;
      var a=Native.Artwork(frame,Native.FitRect(frame,frame,2,cfg,out compact,layout),cfg,2,compact,layout,action=="scroll");
      cfg.layout=MapStage(frame,a,layout.editor,layout.guard,2,false,Rectangle.Empty);
      layout.Project(cfg.layout,frame,a,2,action=="scroll");
      ApplyFrame(cfg,frame,a,true);
      await Task.Delay(435);
      Require(await core.ExecuteScriptAsync("(()=>{const el=document.getElementById('anchor');return el.getAnimations().length===0&&el.offsetWidth==="+a.Width+"&&Math.abs(el.getBoundingClientRect().left-"+(a.X-frame.X)+")<1})()")=="true","reframed actor stable "+a.Width);
   }
   var count=await ReadMetric("signatures");
   using(var h=new HeadSpot(PressSign)){
      h.Align(plane,"signing",seat);
      Require(h.Visible&&h.Bounds==HeadSpot.Mask(seat,"signing")&&h.Bounds.Left>=m.guard,"fitted head target is outside reading area");
      // Exercise only this isolated, offscreen WinForms control. No desktop input.
      var handler=typeof(System.Windows.Forms.Control).GetMethod("OnMouseClick",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
      handler.Invoke(h,new object[]{new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left,1,h.Width/2,h.Height/2,0)});
      h.Hide();
   }
   await Task.Delay(950);
   Require(await ReadMetric("signatures")==count+1,"isolated head click triggers one autograph");
   await CheckCanvas("SideSignature",true);
   Require(seat.Top+seat.Height*.68<=m.Card(frame,2).Top&&!HeadSpot.Mask(seat,"signing").IntersectsWith(m.editor),
      "signature stays clear of input");
 }
}
}
