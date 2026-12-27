using System;
using System.Drawing;
namespace Astral {
internal static class GeometryTest {
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);}
 public static void Main(){
   int count=0,visible=0;
   Program.Test=true;
   Console.WriteLine("Host animation preference: reduced="+Native.ReducedMotion());
   Rectangle f=new Rectangle(0,0,3072,1824);
   var gate=new OpeningCycle();
   Check(gate.Observe(101,true)&&!gate.Due(0,f,false,false),"background start is quiet");
   Check(!gate.Due(31,f,true,false)&&gate.Due(300,f,true,false),"first frame without UIA");
   gate.Retry(330,true);
   Check(!gate.Due(610,f,true,false)&&gate.Due(900,f,true,false),"pre-presentation focus loss");
   gate.Presented();
   Check(!gate.Observe(101,true)&&!gate.Due(9900,f,true,false),"no repeated play on same process");
   Check(gate.Observe(102,true),"fast relaunch while renderer running");
   Check(!gate.Due(10000,f,true,false)&&!gate.Due(10260,new Rectangle(0,0,3072,1800),true,false)&&
         !gate.Due(10400,f,true,false)&&gate.Due(10700,f,true,false),"host stabilisation");
   gate.Presented();
   Check(!gate.Due(11000,f,true,true)&&gate.Due(11300,f,true,true),"manual repeat");
   gate.Presented();
   Check(gate.Observe(103,false)&&!gate.Due(15000,f,true,false),"explicit opt out");
   gate.Observe(104,true);
   for(int i=0;i<3;i++)gate.Retry(20000+i*2000,false);
   Check(!gate.Pending,"no runaway retry");
   Console.WriteLine("PASS launch gate: background, missing editor, late focus, one shot, rapid restart, resize, replay, opt out, bounded retry.");
   foreach(var dpi in new[]{1.0,1.25,1.5,2.0}){
    foreach(int left in new[]{-2880,0,1920}){
     foreach(var width in new[]{480,920,1280,1600,1920}){
      var client=new Rectangle(left,0,(int)(width*dpi),(int)(850*dpi));
      foreach(double frac in new[]{.61,.77,.87,.95}){
       int edge=(int)(width*dpi*frac)+left;
       var m=new Clearance{window=client,editor=Rectangle.FromLTRB(client.Left+50,client.Bottom-183,edge,client.Bottom-45),guard=edge+(int)(23*dpi)};
       bool small;
       Check(Native.FitRect(client,client,dpi,new Preferences(),out small,null).IsEmpty,"missing measurements");
       foreach(var mode in new[]{"focus","companion"})foreach(int size in new[]{45,100,150})foreach(int off in new[]{0,12,60}){
          var p=new Preferences{size=size,mode=mode,offset=off};
          m.dock=new Rectangle(client.Right-(int)(90*dpi),client.Bottom-(int)(225*dpi),(int)(90*dpi),(int)(100*dpi));
          m.popup=new Rectangle(client.Right-(int)(95*dpi),client.Bottom-(int)(90*dpi),(int)(95*dpi),(int)(70*dpi));
          count++;
          var box=Native.FitRect(client,client,dpi,p,out small,m);
          if(box.IsEmpty)continue;
          visible++;
          Check(client.Contains(box)&&!box.IntersectsWith(m.editor)&&!box.IntersectsWith(m.popup)&&!box.IntersectsWith(m.dock)&&HeadSpot.Mask(box,p.pose).Left>=m.guard,"protected input, popup, dock and face");
          var painted=Native.Artwork(client,box,p,dpi,small,m);
          Check(painted.Size==box.Size&&painted.Left>=box.Left&&painted.Right-client.Right<=painted.Width*.016&&
             client.Contains(HeadSpot.Mask(painted,p.pose))&&!painted.IntersectsWith(m.dock)&&!painted.IntersectsWith(m.popup)&&
             !painted.IntersectsWith(m.editor)&&(off==0&&!small||painted==box),"translated ink and head alignment");
          Check(Math.Abs(box.Width-1.5*box.Height)<=1,"ratio");
          foreach(var pose in new[]{"signing","idle","listen","song2"})Check(box.Contains(HeadSpot.Mask(box,pose)),"head bounds");
       }
       m.blocked=true;
       Check(Native.FitRect(client,client,dpi,new Preferences(),out small,m).IsEmpty,"blocked dialog");
       Check(client.Contains(LaunchFilm.BoundsFor(client)),"film bounds");
      }
     }
    }
   }
   var book=new Library();book.Validate();
   Check(book.Current==book.robin&&book.firefly.isFirefly,"role defaults");
   Library.Set(book.Current,"size","130");book.skin="firefly";
   Library.Set(book.Current,"theme","light");
   Check(book.robin.size==130&&book.firefly.size==100&&book.firefly.theme=="light","profile independence");
   var loaded=Program.Json.Deserialize<Library>(Program.Json.Serialize(book));loaded.Validate();
   Check(loaded.skin=="firefly"&&loaded.robin.size==130&&loaded.Current.theme=="light","profile roundtrip");
   Check(!Library.Set(loaded.Current,"script","anything")&&!Library.Set(loaded.Current,"theme","other"),"command restrictions");
   int panels=0;
   foreach(double scale in new[]{1.0,1.25,1.5,2.0})foreach(int origin in new[]{-2560,0,1920}){
      var area=new Rectangle(origin,0,2560,1440);
      foreach(int xx in new[]{0,1280,2559})foreach(int yy in new[]{0,720,1439}){
         var box=GlassPanel.BoundsAt(new Point(origin+xx,yy),area,scale);
         Check(area.Contains(box)&&Math.Abs(box.Width-366*scale)<=1&&Math.Abs(box.Height-552*scale)<=1,"panel dpi");
         ++panels;
      }
   }
   Console.WriteLine("PASS "+panels+" panel placements and profile roundtrip.");
   var wide=new Clearance{window=f,guard=2576,editor=new Rectangle(1118,1616,1410,72)};
   bool little;
   var r=Native.FitRect(f,f,2,new Preferences(),out little,wide);
   Check(r.Width>=960&&r.Left<wide.guard&&HeadSpot.Mask(r,"signing").Left>=wide.guard&&!r.IntersectsWith(wide.editor),"overscan into free space, protected text");
   var art=Native.Artwork(f,r,new Preferences{daylight=false},2,little,wide);
   Check(art.X-r.X==31&&art.Size==r.Size&&HeadSpot.Mask(art,"signing").X-HeadSpot.Mask(r,"signing").X==31,"200 percent precise shift");
   foreach(var other in new[]{new Preferences{offset=12},new Preferences{pose="idle"},new Preferences{isFirefly=true}})
      Check(Native.Artwork(f,r,other,2,false,wide)==r,"explicit offset and alternate skins unchanged");
   Console.WriteLine("Signing shift "+(art.X-r.X)+" physical px. Adjusted face starts at "+HeadSpot.Mask(art,"signing").Left);
   Console.WriteLine("Expanded signing pose "+r.Width+" x "+r.Height+" physical pixels. Face starts at "+HeadSpot.Mask(r,"signing").Left);
   var partial=new Clearance{window=f,guard=2576,editor=wide.editor};
   partial.Block(new Rectangle(1090,1082,1444,32));
   partial.Block(new Rectangle(1090,1136,1253,30));
   partial.Block(new Rectangle(1090,1216,792,34));
   partial.Block(new Rectangle(2310,1328,230,64));
   var seat=Native.Artwork(f,r,new Preferences(),2,little,partial);
   var regions=new Surface.Placement();partial.Project(regions,f,seat,2);
   Console.WriteLine("Open sidebar + action at 200 percent: "+seat+" regions="+regions.starts.Length);
   Check(seat.Width>=900&&seat.Bottom>art.Bottom+145&&seat.Right<=f.Right+seat.Width*.016&&
      HeadSpot.Mask(seat,"signing").Left>=partial.guard&&regions.front!=null&&seat.IntersectsWith(wide.editor)&&
      seat.Top+.68*seat.Height<=regions.front[1]&&seat.Bottom<=regions.front[3],"large seated pose behind the input");
   Check(regions.starts.Length>0&&regions.reading.Length==3*regions.starts.Length&&
      regions.reading[regions.reading.Length-1]<=1392,"one action never masks the feet below it");
   var dense=new Clearance{window=f,guard=2576,editor=wide.editor};
   dense.Block(new Rectangle(1090,510,1472,1070));
   var protectedSeat=Native.Artwork(f,r,new Preferences(),2,little,dense);
   Console.WriteLine("Full height code pane: "+protectedSeat);
   Check(protectedSeat==seat&&HeadSpot.Mask(protectedSeat,"signing").Left>=dense.guard,
      "dense column keeps camera size and clear face");
   partial.moved=true;
   var moving=Native.Artwork(f,r,new Preferences(),2,little,partial);
   partial.moved=false;
   Check(moving==seat&&moving==Native.Artwork(f,r,new Preferences(),2,little,partial,true)
     &&Native.Artwork(f,r,new Preferences(),2,little,partial)==seat,"scroll, quiet period and recovery");
   Console.WriteLine("PASS moving content keeps the same size and anchor.");
   int sweeps=0;
   foreach(double dpi in new[]{1.0,1.25,1.5,1.75,2.0,2.5})foreach(int origin in new[]{-3950,0,2560})
   foreach(int nav in new[]{0,240,290,338})foreach(int y in new[]{390,478,520,581,636,697,737,785})
   foreach(string anchor in new[]{"bottom","center","top"})foreach(int offset in new[]{0,15}){
      var client=new Rectangle(origin,73,(int)(1536*dpi),(int)(912*dpi));
      int side=origin+(int)((400+nav*.5)*dpi);
      var c=new Clearance{window=client,editor=new Rectangle(side+(int)(14*dpi),73+(int)(808*dpi),(int)(705*dpi),(int)(36*dpi)),
         guard=side+(int)(743*dpi)};
      var p=new Preferences{anchor=anchor,offset=offset};
      var action=new Rectangle(side+(int)(605*dpi),73+(int)(y*dpi),(int)(120*dpi),(int)(33*dpi));
      c.Block(action);
      var raw=Native.FitRect(client,client,dpi,p,out little,c);
      var fitted=Native.Artwork(client,raw,p,dpi,little,c);
      var face=HeadSpot.Mask(fitted,p.pose);
      var l=new Surface.Placement();c.Project(l,client,fitted,dpi);
      bool below=anchor=="bottom"&&offset==0;
      if(below)Check(l.front!=null&&fitted.Width>=dpi*365&&fitted.Bottom>raw.Bottom&&
          fitted.Bottom<=client.Top+l.front[3]&&fitted.Top+.68*fitted.Height<=client.Top+l.front[1]&&
          !c.Card(client,dpi).IntersectsWith(face)&&fitted.IntersectsWith(c.editor),"input occludes only lower pose "+fitted);
      else Check(c.FitsSeat(fitted,dpi)&&!fitted.IntersectsWith(c.editor)&&fitted.Bottom<=raw.Bottom,
          "explicit anchors and offsets still avoid the input");
      Check(!raw.IsEmpty&&fitted.Width>=dpi*185&&
          client.Contains(face)&&face.Left>=c.guard&&Math.Abs(fitted.Width-fitted.Height*1.5)<1&&
          fitted.Bottom<=client.Bottom&&fitted.Top>=raw.Top&&fitted.Right<=client.Right+fitted.Width*.016&&
          (offset==0||fitted.Right==raw.Right),"sidebar movement, offset and click zone "+fitted);
      sweeps++;
   }
   Console.WriteLine("PASS "+sweeps+" seated layouts, 6 DPI values, 3 monitor origins, 4 sidebar widths, 8 action positions.");
   Check(count>4000&&visible>1200,"coverage");
   Check(LocalPages.Allowed(LocalPages.Prefix+"common.js")&&LocalPages.Allowed("data:image/png;base64,i")&&
     LocalPages.Allowed("blob:"+LocalPages.Prefix+"abc")&& !LocalPages.Allowed("https://external.example/")&&
     !LocalPages.Allowed("file:///blocked/")&& !LocalPages.Allowed("data:text/html,test"),"offline resources");
   Check(Native.CodexImage(@"\WindowsApps\OpenAI.Codex_26.1212_x64__test\app\ChatGPT.exe")&&
      !Native.CodexImage(@"\WindowsApps\OpenAI.ChatGPT_26.1212_x64__test\app\ChatGPT.exe"),"host allowlist");
   Check(Guard.DelayRegression(new IntPtr(18),new Rectangle(0,0,1600,960)),"delayed measurement");
   Console.WriteLine("PASS geometry: "+count+" layouts; "+visible+" visible; "+(count-visible)+" safely hidden. Local resource policy and stale bounds passed.");
 }
}
}
