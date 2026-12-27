using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
namespace Astral {
internal sealed partial class Surface {
 internal static void Require(bool ok,string label){
   Program.Log(label+": "+(ok?"OK":"FAIL"));if(!ok)throw new Exception(label);
 }
 async Task<int> ReadMetric(string key){
    string value=await core.ExecuteScriptAsync("Number(window.Robin."+key+"||0)");
    int n;return Int32.TryParse(value,out n)?n:-1;
 }
 async Task CheckCanvas(string name,bool transparent){
    using(var ms=new MemoryStream()){
       await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,ms);
       ms.Position=0;
       using(var img=new Bitmap(ms)){
          int samples;int colors=PixelTest.Count(img,out samples);
          Program.Log(name+" canvas "+img.Size+" colors "+colors+" opaque samples "+samples);
          img.Save(Path.Combine(Program.Proof,name+".png"),ImageFormat.Png);
          Require(colors>180&&samples>180,"WebView2 image diversity");
          if(transparent){
             int clear=0;
             for(int y=0;y<img.Height;y+=12)for(int x=0;x<img.Width;x+=12)if(img.GetPixel(x,y).A<136)clear++;
             Require(clear>40,"non-opaque area outside character");
          }
       }
    }
 }
 async Task TestPreview(){
    Program.Log("viewer "+ClientSize);
    if(!IsFirefly){
       await Task.Delay(1050);
       Require(await core.ExecuteScriptAsync("(()=>{const v=document.querySelector('[data-astral-premiere] video');return !!(v&&!v.paused&&v.duration===7&&v.currentTime>0&&v.muted)})()")=="true","studio video is playing");
    }
    await Task.Delay(IsFirefly?8900:6700);
    Require(await core.ExecuteScriptAsync("!document.querySelector('[data-astral-premiere]')")=="true","studio returned to interactive skin");
    Require(await core.ExecuteScriptAsync("!!((window.Astral&&Astral.ready)||(window.Robin&&Robin.ready))")=="true","studio API");
    await CheckCanvas("Studio",false);
    using(var native=new Bitmap(Width,Height)){
      bool captured;
      using(var g=Graphics.FromImage(native)){var dc=g.GetHdc();captured=Native.PrintWindow(Handle,dc,2);g.ReleaseHdc(dc);}
      int n;int colors=PixelTest.Count(native,out n);Program.Log("PrintWindow distinct "+colors);
      if(captured&&colors>300)native.Save(Path.Combine(Program.Proof,"WinForms.png"),ImageFormat.Png);
      Require(captured&&colors>300,"native WinForms pixels");
    }
    await core.ExecuteScriptAsync("window.chrome.webview.postMessage('skin:"+(IsFirefly?"robin":"firefly")+"')");
    await Task.Delay(700);
    Require(IsFirefly!=Program.StartFirefly,"studio to native preference");
    Hide();Require(!Visible,"Hide");Show();Require(Visible,"Show");
    await Task.Delay(240);Program.Log("PASS studio");Close();
 }
 async Task WaitForSkin(string key){
    var age=System.Diagnostics.Stopwatch.StartNew();
    while((!ready||switching||profiles.skin!=key)&&age.ElapsedMilliseconds<17500)await Task.Delay(70);
    Require(ready&&!switching&&profiles.skin==key,"hot switch "+key);
 }
 async Task TestLibrary(Form anchor,Rectangle scene,Rectangle actor,Rectangle editor){
    bool fault=false;
    panel=new GlassPanel(delegate(string m){HandleCommand(m,false);},delegate{fault=true;});
    await panel.Reveal(environment,Point.Empty,Detail());
    for(int i=0;i<180&&!fault&&!panel.Visible;i++)await Task.Delay(60);
    Require(!fault&&panel.Ready&&panel.Visible,"glass quick control");
    await Task.Delay(480);
    using(var ms=new MemoryStream()){
      await panel.Core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,ms);
      ms.Position=0;
      using(var img=new Bitmap(ms)){
         int samples;int n=PixelTest.Count(img,out samples);
         Program.Log("panel canvas "+img.Size+" colors "+n);
         img.Save(Path.Combine(Program.Proof,"QuickPanel.png"),ImageFormat.Png);
         Require(n>70,"panel pixels");
      }
    }
    await panel.Core.ExecuteScriptAsync("window.chrome.webview.postMessage('size:111')");
    await Task.Delay(200);
    Require(prefs.size==111,"panel to host");
    await panel.Core.ExecuteScriptAsync("window.chrome.webview.postMessage('skin:firefly')");
    await WaitForSkin("firefly");
    Require(await core.ExecuteScriptAsync("!!(window.presentation&&window.AstralRig&&window.AstralGlass)")=="true","original Firefly runtime");
    var body=new Rectangle(scene.Right-466,scene.Bottom-493,462,444);
    var ff=prefs.Copy();ff.foreground=true;ff.layout=MapStage(scene,body,editor,scene.Left+1090,1,false,Rectangle.Empty);
    ApplyFrame(ff,scene,body,true);await Task.Delay(1150);
    Require(plane.Bounds==scene&&Native.GetWindow(anchor.Handle,3)==plane.Handle,"Firefly entire surface");
    await CheckCanvas("Firefly-Night",false);
    Require(await core.ExecuteScriptAsync("presentation.stats().frames>0&&presentation.stats().gl===0")=="true","native Firefly WebGL");
    HandleCommand("theme:light",false);
    ff.theme="light";ApplyFrame(ff,scene,body,true);await Task.Delay(780);
    Require(await core.ExecuteScriptAsync("document.body.classList.contains('light')")=="true","Firefly dawn");
    await CheckCanvas("Firefly-Dawn",false);
    ff.visible=false;ApplyFrame(ff,Rectangle.Empty,Rectangle.Empty,false);
    if(CanLaunch){
       bool ended=false;
       var w=System.Diagnostics.Stopwatch.StartNew();
       using(var launch=new LaunchFilm(environment,target,LaunchFilm.BoundsFor(scene,true),delegate{ended=true;},true)){
           launch.Start();
           while(!ended&&w.ElapsedMilliseconds<20000)await Task.Delay(100);
           Program.Log("Firefly splash elapsed ms "+w.ElapsedMilliseconds);
           Require(ended&&launch.Completed,"Firefly splash completed");
       }
    }
    HandleCommand("skin:robin",false);await WaitForSkin("robin");
    Require(prefs.size==111&&profiles.firefly.theme=="light"&&prefs.theme=="dark","settings isolated");
    var robin=prefs.Copy();robin.foreground=true;
    robin.layout=MapStage(scene,actor,editor,scene.Left+1030,1,false,Rectangle.Empty);ApplyFrame(robin,scene,actor,true);
    await Task.Delay(540);
    Require(await core.ExecuteScriptAsync("!!window.Robin&&Robin.ready")=="true","Robin restored");
    var count=await ReadMetric("signatures");PressSign();await Task.Delay(440);
    Require((await ReadMetric("signatures"))>count,"restored sign");
    panel.Dismiss();Require(!panel.Visible,"panel dismiss");
 }
 static double Channel(double x){
   x/=255.0;return x<=.04045?x/12.92:Math.Pow((x+.055)/1.055,2.4);
 }
 static double Mixed(Color c,int grey){
   double a=c.A/255.0,d=(1-a)*grey;
   return .2126*Channel(d+a*c.R)+.7152*Channel(d+a*c.G)+.0722*Channel(d+a*c.B);
 }
 static double Ratio(Bitmap b,Rectangle r,int ink,int surface,string label){
   double lowest=21;
   int count=0;
   for(int y=r.Top;y<r.Bottom;y+=11)for(int x=r.Left;x<r.Right;x+=11){
     var c=b.GetPixel(x,y);
     lowest=Math.Min(lowest,(Mixed(c,ink)+.05)/(Mixed(c,surface)+.05));count++;
   }
   Program.Log("synthetic "+label+" samples="+count+" minimum="+lowest.ToString("F2"));
   return lowest;
 }
 static void Example(Bitmap img,string file){
   using(var bg=new Bitmap(1536,912))
   using(var g=Graphics.FromImage(bg))
   using(var title=new Font("Microsoft YaHei UI",18,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var body=new Font("Microsoft YaHei UI",16,FontStyle.Regular,GraphicsUnit.Pixel))
   using(var small=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel))
   using(var ink=new SolidBrush(Color.FromArgb(235,235,235)))
   using(var nav=new SolidBrush(Color.FromArgb(209,209,209)))
   using(var grey=new SolidBrush(Color.FromArgb(153,153,153)))
   using(var fill=new SolidBrush(Color.FromArgb(38,38,38)))
   using(var line=new Pen(Color.FromArgb(60,60,60)))
   using(var editor=new System.Drawing.Drawing2D.GraphicsPath()){
     g.Clear(Color.FromArgb(23,23,23));
     g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
     g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
     g.DrawString("文件    编辑    视图    帮助",small,grey,20,12);
     g.DrawLine(line,290,36,1536,36);g.DrawLine(line,290,36,290,912);
     g.DrawString("星轨伴行",title,ink,19,51);
     g.DrawString("示例对话    /    夏日音乐会",body,ink,319,51);
     g.DrawString("晴歌    ·    阅读测试    3.1.3",small,grey,1296,53);
     g.DrawString("＋  新对话",body,nav,17,104);
     g.DrawString("最近",small,grey,20,167);
     string[] items={"夏日音乐会  ·  演出安排","海岸舞台的第一束光","核对场地和交通","票面与入场须知","风里的彩带","演出当天的时间表","灯光和音响调试","开场前的准备","海边的旅行清单","在镜头前签名","纪念门票的配色","返程路线","海报的设计草稿","音乐节志愿者","拍照点位的选择"};
     for(int i=0;i<items.Length;i++){
        if(i==0)g.FillRectangle(fill,9,197,268,34);
        g.DrawString(items[i],body,i==0?ink:nav,21,203+i*40);
     }
     g.DrawString("本地示例   ·   未读取会话内容",small,grey,19,880);
     g.DrawString("海边舞台的夏日演出",title,ink,543,120);
     g.DrawString("下午的海风从舞台右侧吹来，远处的帆船慢慢靠近岸边。",body,ink,543,166);
     g.DrawString("试音结束后，观众会从棕榈树旁的入口依次入场。",body,ink,543,195);
     g.DrawString("已核对 3 项安排",small,grey,543,243);
     g.DrawString("入场与看台",title,ink,543,304);
     g.DrawString("请保留好纸质门票，沿着沙滩上的蓝色旗帜前往看台。",body,ink,543,348);
     g.DrawString("左手边的白色帐篷提供饮用水，也可以在那里领取当天的节目单。",body,ink,543,377);
     g.DrawString("海边日照时间长，尽量带上遮阳帽和一件轻薄的外套。",body,ink,543,406);
     g.DrawString("已更新 2 项安排",small,grey,543,454);
     g.DrawString("演出开始前",title,ink,543,514);
     g.DrawString("最后一轮灯光调试结束，舞台边的气球和彩带也已经就位。",body,ink,543,560);
     g.DrawString("请从右侧通道进入看台，尽量保持走道畅通，给后面的观众留出足够的空间。",body,ink,543,589);
     g.DrawString("等海浪声慢慢退去，晴歌会转过身来，在镜头前为大家画下一颗爱心，再签上名字。",body,ink,543,618);
     g.DrawString("如果要拍照，可以在散场后沿着海岸慢慢走回入口。",body,ink,543,647);
     g.DrawString("已完成    ·    仅供排版预览",small,grey,543,703);
     editor.AddArc(545,798,34,34,180,90);editor.AddArc(1247,798,34,34,270,90);
     editor.AddArc(1247,862,34,34,0,90);editor.AddArc(545,862,34,34,90,90);editor.CloseFigure();
     g.FillPath(fill,editor);g.DrawPath(line,editor);
     g.DrawString("和 Codex 一起工作",body,grey,562,814);
     g.DrawString("＋    添加内容",small,nav,562,862);
     g.DrawString("默认模式       ↑",small,nav,1150,862);
     g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
     g.DrawImage(img,0,0,1536,912);
     bg.Save(Path.Combine(Program.Proof,file),ImageFormat.Png);
   }
 }
 static double Lit(Color c,Color ground){
    double a=c.A/255.0;
    return .2126*Channel((1-a)*ground.R+a*c.R)+.7152*Channel((1-a)*ground.G+a*c.G)+.0722*Channel((1-a)*ground.B+a*c.B);
 }
 static void Contrast(Bitmap b,Rectangle r,string label,string[] inks,string paper){
    var bg=ColorTranslator.FromHtml(paper);
    foreach(string hex in inks){
       var ink=ColorTranslator.FromHtml(hex);
       double low=21;int n=0;Point pt=Point.Empty;
       for(int y=r.Top;y<r.Bottom;y+=11)for(int x=r.Left;x<r.Right;x+=11){
           var s=b.GetPixel(x,y);
           double ratio=(Lit(s,bg)+.05)/(Lit(s,ink)+.05);
           if(ratio<low){low=ratio;pt=new Point(x,y);}n++;
       }
       Program.Log("light synthetic "+label+" "+hex+" n="+n+" low="+low.ToString("F2")+" @"+pt.X+","+pt.Y);
       Require(low>=4.5,"readable "+label+" "+hex);
    }
 }
 static void DayCanvas(Bitmap img,bool open,bool dark=false,string report=null){
    using(var bg=new Bitmap(1536,912))
    using(var g=Graphics.FromImage(bg))
    using(var title=new Font("HarmonyOS Sans SC",19,FontStyle.Bold,GraphicsUnit.Pixel))
    using(var body=new Font("HarmonyOS Sans SC",16,FontStyle.Regular,GraphicsUnit.Pixel))
    using(var small=new Font("HarmonyOS Sans SC",14,FontStyle.Regular,GraphicsUnit.Pixel))
    using(var code=new Font("Consolas",15,FontStyle.Regular,GraphicsUnit.Pixel))
    using(var ink=new SolidBrush(ColorTranslator.FromHtml(dark?"#ebebeb":"#181e41")))
    using(var accent=new SolidBrush(ColorTranslator.FromHtml(dark?"#f5cfb0":"#075688")))
    using(var add=new SolidBrush(ColorTranslator.FromHtml(dark?"#40cc89":"#005c45")))
    using(var del=new SolidBrush(ColorTranslator.FromHtml(dark?"#ff7084":"#a01e48")))
    using(var other=new SolidBrush(ColorTranslator.FromHtml(dark?"#ccb5fc":"#51339b")))
    using(var grey=new SolidBrush(ColorTranslator.FromHtml(dark?"#999999":"#43536b")))
    using(var fill=new SolidBrush(ColorTranslator.FromHtml(dark?"#2c2c2c":"#dbedfa")))
    using(var line=new Pen(ColorTranslator.FromHtml(dark?"#424242":"#bfd7e7"))){
        g.Clear(ColorTranslator.FromHtml(dark?"#171717":"#f0faff"));
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.DrawString("文件     编辑     视图     帮助",small,grey,30,9);
        g.DrawLine(line,0,36,1536,36);
        g.DrawString("星轨伴行    /    夏日音乐会",body,ink,open?319:32,50);
        g.DrawString(dark?"示例排版     ·     深色宿主":"示例排版     ·     晴歌浅色",small,grey,1325,52);
        if(open){
           g.DrawLine(line,290,36,290,912);
           g.DrawString("Codex",title,ink,17,50);
           g.DrawString("＋  新对话",body,ink,17,103);
           g.DrawString("最近",small,grey,20,167);
           string[] items={"夏日音乐会  ·  演出安排","海岸舞台的第一束光","核对场地和交通","票面与入场须知","风里的彩带","演出当天的时间表","灯光和音响调试","开场前的准备","海边的旅行清单","在镜头前签名","纪念门票的配色","返程路线","海报的设计草稿","音乐节志愿者","拍照点位的选择"};
           Card(g,fill,null,9,197,268,34,10);
           for(int i=0;i<items.Length;i++)g.DrawString(items[i],body,i==0?accent:ink,21,203+i*40);
           g.DrawString("本地示例    ·    模拟会话",small,grey,19,878);
        }
        int x=open?545:400;
        Card(g,fill,null,x+280,118,456,54,18);
        g.DrawString("把开场时间改到傍晚，再核对一下更新后的节目单。",body,ink,x+302,134);
        g.DrawString("已读取演出安排和场地说明",small,grey,x,220);
        g.DrawString("夏日音乐会的开场时间改到了 18:30",title,ink,x,264);
        g.DrawString("节目单和入场须知已同步。观众可以在 17:45 开始检票，沿蓝色旗帜走到海边看台。",body,ink,x,310);
        g.DrawString("看台西侧留出了无障碍通道，入口处的服务台提供纸质节目单。",body,ink,x,340);
        g.DrawString("查看演出安排   ↗",body,accent,x,384);
        if(report!=null){
           g.DrawString("海风吹起蓝色的缎带，舞台边的气球也跟着轻轻摇晃。",body,ink,x,412);
           g.DrawString("查看演出现场   ↗",body,accent,x,456);
           g.DrawString("舞台灯光和入场说明   ↗",body,accent,x,497);
           g.DrawString("夏日演唱会在海滩举行，晴歌在镜头前写下签名。请沿蓝色旗帜前往舞台，留意沿途工作人员的指引。",body,ink,x,538);
           g.DrawString("开场前请核对入场时间和座位号，保管好手里的纪念门票，演出结束后有合影。",body,ink,x,565);
           g.DrawString("已同步演出安排和入场说明。",body,ink,x,607);
           Card(g,dark?(Brush)fill:Brushes.White,line,x,641,736,73,13);
           g.DrawString("已编辑  schedule.json",body,ink,x+32,665);
           g.DrawString("撤销",small,grey,x+582,668);
           Card(g,dark?(Brush)fill:Brushes.White,line,x+649,664,75,32,7);
           g.DrawString("查看变更",small,ink,x+655,670);
           g.DrawString("已完成    ·    示例文字",small,grey,x,729);
        }else{
        Card(g,dark?(Brush)fill:Brushes.White,line,x,439,736,124,15);
        g.DrawString("已编辑  schedule.json",body,ink,x+20,456);
        g.DrawString("查看更改",small,accent,x+647,458);
        g.DrawLine(line,x+20,487,x+714,487);
        g.DrawString("-  \"curtain\": \"17:30\"",code,del,x+20,499);
        g.DrawString("+  \"curtain\": \"18:30\"",code,add,x+20,527);
        g.DrawString("已运行 3 项检查",small,other,x,605);
        g.DrawString("在接下来的彩排中，工作人员会依次检查人声、返听和看台音响。演出开始前，",body,ink,x,650);
        g.DrawString("请在舞台右侧的蓝色帐篷旁集合。",body,ink,x,679);
        g.DrawString("已完成    ·    仅供排版预览",small,grey,x,729);
        }
        Card(g,dark?(Brush)fill:Brushes.White,line,x,798,736,98,19);
        g.DrawString("和 Codex 一起工作",body,grey,x+17,813);
        g.DrawString("＋    添加内容",small,ink,x+17,861);
        g.DrawString("默认模式       ↑",small,ink,x+608,861);
        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(img,0,0,1536,912);
        bg.Save(Path.Combine(Program.Proof,(report??(dark?"HostDark":"Day"))+(open?"Open.png":"Closed.png")),ImageFormat.Png);
    }
 }
 static void Card(Graphics g,Brush brush,Pen pen,int x,int y,int w,int h,int r){
    using(var path=new System.Drawing.Drawing2D.GraphicsPath()){
       path.AddArc(x,y,2*r,2*r,180,90);path.AddArc(x+w-2*r,y,2*r,2*r,270,90);
       path.AddArc(x+w-2*r,y+h-2*r,2*r,2*r,0,90);path.AddArc(x,y+h-2*r,2*r,2*r,90,90);
       path.CloseFigure();g.FillPath(brush,path);if(pen!=null)g.DrawPath(pen,path);
    }
 }
 async Task DayExamples(Rectangle frame,Preferences original){
    foreach(bool open in new[]{true,false}){
       string name=open?"sidebar":"wide";int x=open?1090:800;
       var cfg=original.Copy();cfg.daylight=true;
       var ed=new Rectangle(frame.Left+x+28,frame.Top+1616,1410,72);
       var measure=new Clearance{window=frame,editor=ed,guard=frame.Left+x+1486};
       measure.Block(new Rectangle(frame.Left+x,frame.Top+430,1430,360));
       measure.Block(new Rectangle(frame.Left+x,frame.Top+870,1470,256));
       measure.Block(new Rectangle(frame.Left+x,frame.Top+1180,1400,250));
       measure.Block(new Rectangle(frame.Left+x,frame.Top+1430,510,80));
       bool compact;
       var fit=Native.FitRect(frame,frame,2,cfg,out compact,measure);
       var actor=Native.Artwork(frame,fit,cfg,2,compact,measure);
       cfg.layout=MapStage(frame,actor,ed,measure.guard,2,false,Rectangle.Empty);
       measure.Project(cfg.layout,frame,actor,2);
       ApplyFrame(cfg,frame,actor,true);await Task.Delay(770);
       Require(!actor.IsEmpty&&HeadSpot.Mask(actor,"signing").Left>measure.guard&&cfg.layout.front!=null&&
          !HeadSpot.Mask(actor,"signing").IntersectsWith(ed),"day clear head "+name);
       using(var m=new MemoryStream()){
          await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,m);m.Position=0;
          using(var img=new Bitmap(m)){
             DayCanvas(img,open);DayCanvas(img,open,true);
             int middle=img.GetPixel(1592,667).A,input=img.GetPixel(1650,1699).A;
             int concert=img.GetPixel(open?812:375,1040).A,sea=img.GetPixel(2980,1620).A;
             int sky=img.GetPixel(2980,719).A;
             Program.Log("day "+name+" actor="+(actor.Left-frame.Left)+","+actor.Width+" alpha="+middle+" / "+input+" stage="+concert+" sea="+sea+" sky="+sky);
             var bgAlpha=new[]{middle,img.GetPixel(1600,54).A,img.GetPixel(1320,1520).A,img.GetPixel(x+16,870).A,img.GetPixel(2080,727).A};
             foreach(int a in bgAlpha)Require(a>=34&&a<=48&&Math.Abs(middle-a)<=1,"uniform reader "+name+" alpha="+a);
             Require(input>0&&input<=17,"native entry field retained "+name+" alpha="+input);
             if(open){
               Require(Math.Abs(img.GetPixel(351,780).A-middle)<=1,"no sidebar bloom");
               Require(img.GetPixel(812,575).A<=49&&img.GetPixel(812,1610).A<=49,"no vertical stripe in the sidebar gap");
             }
             Require(actor.Width>=(open?900:1050)&&actor.Top+.68*actor.Height<=measure.Card(frame,2).Top,
               "large pose keeps torso above input "+name);
             Require(concert>=142&&sea>=158&&sky>=135,"sunlight reaches stage, ocean and sky "+name);
             Require(await core.ExecuteScriptAsync("(()=>{const s=getComputedStyle(document.querySelector('#shore')),u=getComputedStyle(document.querySelector('#sunlit'));return s.maskImage==='none'&&s.filter==='none'&&s.boxShadow==='none'&&!s.backgroundImage.includes('gradient')&&s.backgroundBlendMode==='screen'&&s.backgroundImage===u.backgroundImage&&u.backgroundSize===s.backgroundSize&&u.backgroundPosition===s.backgroundPosition&&u.filter==='none'&&u.boxShadow==='none'&&u.maskImage.startsWith('url')})()")=="true","one aligned beach, screen blend, no shadow or gradient under text");
             Require(Ratio(img,new Rectangle(x,442,1430,337),235,23,name+" dark top")>=6,"dark top contrast");
             Require(Ratio(img,new Rectangle(x,886,1465,232),235,23,name+" dark edits")>=6,"dark edits contrast");
             Require(Ratio(img,new Rectangle(x,1180,1400,245),235,23,name+" dark body")>=6,"dark body contrast");
             Require(Ratio(img,new Rectangle(x,1180,1400,245),153,23,name+" dark status")>=4.5,"dark status contrast");
             Require(Ratio(img,new Rectangle(x+20,1610,1425,170),153,38,name+" dark input")>=4.5,"dark input contrast");
             if(open)Require(Ratio(img,new Rectangle(36,220,485,1500),209,23,name+" dark sidebar")>=6,"dark sidebar contrast");
             var colors=new[]{"#181e41","#43536b","#075688","#005c45","#a01e48","#51339b"};
             Contrast(img,new Rectangle(x,440,1430,339),name+" top",colors,"#f0faff");
             Contrast(img,new Rectangle(x,886,1465,232),name+" edits",colors,"#ffffff");
             Contrast(img,new Rectangle(x,1180,1400,245),name+" bottom",colors,"#f0faff");
             Contrast(img,new Rectangle(x+20,1610,1425,170),name+" composer",new[]{"#43536b"},"#ffffff");
             if(open)Contrast(img,new Rectangle(36,220,485,1500),name+" threads",new[]{"#43536b","#181e41"},"#f0faff");
          }
       }
       cfg.depth=100;ApplyFrame(cfg,frame,actor,true);await Task.Delay(340);
       using(var full=new MemoryStream()){
          await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,full);full.Position=0;
          using(var img=new Bitmap(full)){
             Require(img.GetPixel(2980,1620).A>=188&&img.GetPixel(1592,667).A<=41,"maximum contrast protection "+name);
             Require(Ratio(img,new Rectangle(x,1180,1400,245),153,23,name+" peak status")>=4.5,"max depth status");
             Require(Ratio(img,new Rectangle(x+20,1610,1425,170),153,38,name+" peak input")>=4.5,"max depth input");
             Contrast(img,new Rectangle(x,1180,1400,245),name+" peak",new[]{"#43536b","#181e41","#075688"},"#f0faff");
          }
       }
       cfg.depth=88;
       if(!open){
          measure=new Clearance{window=frame,editor=ed,guard=frame.Left+x+1486};
          actor=Native.Artwork(frame,fit,cfg,2,compact,measure);
          cfg.layout=MapStage(frame,actor,ed,measure.guard,2,false,Rectangle.Empty);
          measure.Project(cfg.layout,frame,actor,2);
          ApplyFrame(cfg,frame,actor,true);await Task.Delay(420);
          Require(cfg.layout.reading.Length==0&&cfg.layout.front!=null&&await core.ExecuteScriptAsync("getComputedStyle(document.querySelector('#anchor')).maskImage.startsWith('url')")=="true","only input in front when no other obstruction");
          using(var raw=new MemoryStream()){
             await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,raw);raw.Position=0;
             using(var clear=new Bitmap(raw)){
               int visibleLegs=0;
               for(int iy=1470;iy<1570;iy+=4)for(int ix=2100;ix<2340;ix+=4)if(clear.GetPixel(ix,iy).A>190)visibleLegs++;
               Require(visibleLegs>120,"legs visible above input "+visibleLegs);
               clear.Save(Path.Combine(Program.Proof,"SunnyClear.png"),ImageFormat.Png);
             }
          }
          cfg.mode="focus";ApplyFrame(cfg,frame,actor,true);await Task.Delay(250);
          Require(await core.ExecuteScriptAsync("document.getElementById('sunlit').hidden&&document.getElementById('festival').hidden")=="true","focus hides highlights");
       }
    }
 }
 async Task TestSummerScreen(Form sample,Rectangle old,Rectangle oldActor,Preferences normal){
   var frame=new Rectangle(-17800,32,3072,1824);
   var ed=new Rectangle(frame.Left+1118,frame.Top+1616,1410,72);
   var measured=new Clearance{window=frame,editor=ed,guard=frame.Left+2576};
   bool compact;
   var cfg=normal.Copy();cfg.daylight=false;
   var before=Native.FitRect(frame,frame,2,cfg,out compact,measured);
   var a=Native.Artwork(frame,before,cfg,2,compact,measured);
   Program.Log("signing x="+(before.X-frame.X)+" -> "+(a.X-frame.X)+" width="+a.Width+" height="+a.Height);
   Require(a.Left-before.Left==31&&a.Size==before.Size,"signing plate moves 31 px right");
   Require(!a.IsEmpty&&a.Left<measured.guard&&a.Width>=960&&HeadSpot.Mask(a,"signing").Left>=measured.guard&&!a.IntersectsWith(ed),"3072x1920 200 percent host");
   cfg.layout=MapStage(frame,a,ed,measured.guard,2,false,Rectangle.Empty);
   cfg.layout.reading=new[]{2560,234,1444};
   ApplyFrame(cfg,frame,a,true);await Task.Delay(680);
   Require(plane.Bounds==frame&&Native.GetWindow(sample.Handle,3)==plane.Handle,"full size native companion");
   using(var m=new MemoryStream()){
     await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,m);m.Position=0;
     using(var img=new Bitmap(m)){
       Require(img.Width==frame.Width&&img.Height==frame.Height,"physical pixels");
       var center=img.GetPixel(1550,570).A;var margin=img.GetPixel(835,960).A;var shore=img.GetPixel(2140,558).A;
       var input=img.GetPixel(1750,1660).A;var nav=img.GetPixel(250,805).A;var bar=img.GetPixel(1800,32).A;
       Program.Log("alpha read="+center+" stage="+margin+" sea="+shore+" input="+input+" side="+nav+" header="+bar);
       img.Save(Path.Combine(Program.Proof,"Festival.png"),ImageFormat.Png);
       Example(img,"DarkCanvas.png");
       Require(center>=18&&center<=25&&Math.Abs(margin-center)<2&&Math.Abs(shore-center)<2,"even middle without shade");
       Require(Math.Abs(center-nav)<2&&Math.Abs(center-bar)<2&&Math.Abs(center-input)<2,"uniform chrome, sidebar and input");
       Require(Ratio(img,new Rectangle(1090,234,1470,1210),235,23,"body")>=5.5,"body contrast");
       Require(Ratio(img,new Rectangle(1090,234,1470,1210),153,23,"status")>=3,"status contrast");
       Require(Ratio(img,new Rectangle(36,220,485,1500),209,23,"sidebar")>=7,"sidebar contrast");
       Require(Ratio(img,new Rectangle(1110,1615,1420,155),153,38,"input")>=4.5,"input contrast");
       int cropped=0;
       for(int y=a.Top-frame.Top;y<a.Bottom-frame.Top;y+=2)if(img.GetPixel(frame.Width-1,y).A>100)cropped++;
       Require(cropped==0,"clear outer edge of signing plate");
     }
   }
   await DayExamples(frame,cfg);
   await SeatExamples(frame);
   var head=HeadSpot.Mask(a,"signing");
   Require(head.Left>measured.guard&&!head.IntersectsWith(ed)&&a.Contains(head),"head follows translated actor");
   cfg.layout.reading=new[]{1800,515,901,2340,1020,1170,2110,1290,1400};
   ApplyFrame(cfg,frame,a,true);await Task.Delay(280);
   Require(await core.ExecuteScriptAsync("getComputedStyle(document.querySelector('#anchor')).maskImage.startsWith('url')&&getComputedStyle(document.querySelector('#coast')).maskImage==='none'")=="true","content mask confined to actor");
   var popup=new Rectangle(frame.Right-399,frame.Top+286,355,610);
   cfg.layout=MapStage(frame,a,ed,measured.guard,2,false,popup);
   ApplyFrame(cfg,frame,a,true);await Task.Delay(200);
   Require(await core.ExecuteScriptAsync("document.getElementById('festival').hidden")=="true","flyouts disable moving decorations");
   cfg.scene=false;ApplyFrame(cfg,frame,a,true);await Task.Delay(200);
   Require(await core.ExecuteScriptAsync("document.getElementById('coast').hidden&&!document.getElementById('anchor').hidden")=="true","actor only option");
   ApplyFrame(normal,old,oldActor,true);await Task.Delay(300);
 }
 static void CheckMovieGeometry(){
    int n=0;
    foreach(var monitor in new[]{new Rectangle(0,0,3072,1824),new Rectangle(-1920,-900,1920,1040),new Rectangle(720,80,3440,1440)}){
       foreach(int dx in new[]{-12,0,55})foreach(int dy in new[]{-12,0,67})
       foreach(int w in new[]{841,1253,1920,2560,3072,4200})foreach(int h in new[]{650,1080,1440,1920,2160}){
          var host=new Rectangle(monitor.Left+dx,monitor.Top+dy,w,h);
          var inside=Rectangle.Intersect(monitor,host);
          var frame=LaunchFilm.BoundsFor(inside);
          var surface=VisualLink.MovieSize(frame.Size);var z=VisualLink.MovieScale(frame.Size,surface);
          if(frame!=inside||!monitor.Contains(frame)||surface.Width>1920||surface.Height>1080||
             surface.Width*z<frame.Width-.002||surface.Height*z<frame.Height-.002||
             surface.Width*z-frame.Width>3||surface.Height*z-frame.Height>3)throw new Exception("video geometry "+frame);
          n++;
       }
    }
    Require(n==810,"work-area clipping and uniform fill across "+n+" window layouts");
    var exact=new Rectangle(0,0,3072,1824);
    Require(LaunchFilm.BoundsFor(exact)==exact&&VisualLink.MovieSize(exact.Size)==new Size(1819,1080),"3072x1824 host including both former 48px gaps");
    Require(LaunchFilm.BoundsFor(exact,true)==new Rectangle(0,48,3072,1728),"original Firefly framing unchanged");
 }
 async Task CheckFilmEdges(LaunchFilm clip,Rectangle client){
    Require(clip.Frame==client&&clip.PaneBounds==client&&clip.AboveHost,"native pane reaches all four client edges");
    var size=clip.VideoSurface;
    string test=@"(()=>{const v=Robin.video,b=v.getBoundingClientRect(),s=getComputedStyle(v);
      return v.videoWidth===1920&&v.videoHeight===1080&&s.objectFit==='cover'&&s.objectPosition==='50% 50%'&&
      b.x===0&&b.y===0&&b.right===innerWidth&&b.bottom===innerHeight&&
      innerWidth==="+size.Width+"&&innerHeight==="+size.Height+"})()";
    Require(await clip.Page.ExecuteScriptAsync(test)=="true","1080p source, centered cover and full viewport");
 }
 async Task CaptureMovieEdges(LaunchFilm clip,Rectangle client){
    await CheckFilmEdges(clip,client);
    using(var ms=new MemoryStream()){
       await clip.Page.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,ms);ms.Position=0;
       using(var img=new Bitmap(ms)){
          int samples;int colors=PixelTest.Count(img,out samples);
          Require(img.Size==clip.VideoSurface&&colors>80&&samples>180,"rendered video in proof frame");
          int min=255;
          for(int x=0;x<img.Width;x++)min=Math.Min(min,Math.Min(img.GetPixel(x,0).A,img.GetPixel(x,img.Height-1).A));
          for(int y=0;y<img.Height;y++)min=Math.Min(min,Math.Min(img.GetPixel(0,y).A,img.GetPixel(img.Width-1,y).A));
          Program.Log("film perimeter min alpha="+min+" colors="+colors+" surface="+img.Size+" client="+client.Size);
          img.Save(Path.Combine(Program.Proof,"FullBleed.png"),ImageFormat.Png);
          Require(min==255,"entire video perimeter opaque before dissolve");
       }
    }
 }
 async Task TestOverlay(){
    CheckMovieGeometry();
    if(IsFirefly){
       Switch("robin");await WaitForSkin("robin");
    }
    Require(Guard.DelayRegression(new IntPtr(17),new Rectangle(0,0,1600,900)),"stale UIA bounds rejected");
    Require(Recovery.Pressure(false,94,1900)&&Recovery.Pressure(true,87,3900)&&
            !Recovery.Pressure(true,80,5200),"memory rules");
    Require(!ReleaseRenderer(true,20000)&&!ReleaseRenderer(false,9999)&&ReleaseRenderer(false,10000),"relaunch grace");
    Require(await core.ExecuteScriptAsync("!!(Robin.ready&&Robin.sign&&Robin.configure)")=="true","overlay API");
    Program.Log("WebGL2 "+await core.ExecuteScriptAsync("!!Robin.gpu"));
    using(var sample=new DummyWindow()){
       sample.Text="Robin synthetic";sample.StartPosition=FormStartPosition.Manual;
       sample.Bounds=new Rectangle(-15000,50,1600,928);sample.Show();
       simulated=target=sample.Handle;
       var scene=new Rectangle(-14800,40,1524,826);
       var actor=new Rectangle(scene.Right-480,scene.Bottom-360,474,316);
       var editor=new Rectangle(scene.Left+404,scene.Bottom-145,607,86);
       var config=new Preferences{foreground=true,fps=30};
       config.layout=MapStage(scene,actor,editor,scene.Left+1030,1,false,Rectangle.Empty);
       Require(!actor.IntersectsWith(editor),"protected input");
       ApplyFrame(config,scene,actor,true);await Task.Delay(1150);
       Require(plane.Visible&&plane.Bounds==scene&&plane.link.View.IsVisible,"show and bounds");
       Require(!DirectPane.Pinned(plane.Handle)&&Native.GetWindow(sample.Handle,3)==plane.Handle,"directly above synthetic host");
       Require(Native.GetForegroundWindow()!=plane.Handle,"no activation");
       Require(Native.WindowFromPoint(new Point(plane.Left+100,plane.Top+60))!=plane.Handle,"pass through");
       await CheckCanvas("Overlay",true);
       Require(await core.ExecuteScriptAsync("!document.getElementById('coast').hidden&&getComputedStyle(document.getElementById('coast')).maskImage==='none'&&document.getElementById('anchor').offsetWidth===474")=="true","festival and absolute actor placement");
       await TestSummerScreen(sample,scene,actor,config);
       var n=await ReadMetric("frames");
       await Task.Delay(640);Require(await ReadMetric("frames")>n,"live frame progression");
       int before=await ReadMetric("signatures");PressSign();await Task.Delay(780);
       Require(before>=0&&(await ReadMetric("signatures"))>before,"native signature command");
       await CheckCanvas("Signing",true);
       using(var head=new HeadSpot(delegate{})){
          head.Align(plane,"signing",actor);
          Require(head.Visible&&actor.Contains(head.Bounds)&&!head.Bounds.IntersectsWith(editor)&&!DirectPane.Pinned(head.Handle),"head hit only in safe area");
          head.Hide();Require(!head.Visible,"click-through opt out");
       }
       var shifted=new Rectangle(actor.X+72,actor.Y+24,390,260);
       config.pose="idle";config.layout=MapStage(shifted,shifted,editor,scene.Left+1030,1,true,Rectangle.Empty);ApplyFrame(config,shifted,shifted,true);await Task.Delay(350);
       Require(plane.Bounds==shifted&&plane.link.View.Bounds.Size==shifted.Size,"resize");
       config.rest=true;ApplyFrame(config,shifted,shifted,true);await Task.Delay(370);
       n=await ReadMetric("frames");await Task.Delay(460);
       Require(n==await ReadMetric("frames"),"covered pauses frames");
       config.visible=false;ApplyFrame(config,Rectangle.Empty,Rectangle.Empty,false);
       Require(!plane.Visible&&!plane.link.View.IsVisible,"Hide");
       config.visible=true;config.rest=false;config.layout=MapStage(scene,actor,editor,scene.Left+1030,1,false,Rectangle.Empty);ApplyFrame(config,scene,actor,true);await Task.Delay(620);
       Require(plane.Visible&&(await ReadMetric("frames"))>n,"Show and recovered frames");
       config.visible=false;ApplyFrame(config,Rectangle.Empty,Rectangle.Empty,false);
       foreach(var pid in new[]{310,311,312,313}){
          var launchClient=pid%2==0?scene:new Rectangle(-17800,32,3072,1824);
          var launchEd=pid%2==0?editor:new Rectangle(launchClient.Left+828,launchClient.Top+1616,1410,72);
          int guard=pid%2==0?scene.Left+1030:launchClient.Left+2286;
          var launchActor=actor;
          if(pid%2==1){
             var latest=new Clearance{window=launchClient,editor=launchEd,guard=guard};bool compact;
             var launchFit=Native.FitRect(launchClient,launchClient,2,config,out compact,latest);
             launchActor=Native.Artwork(launchClient,launchFit,config,2,compact,latest);
          }
          Program.Log("auto client "+launchClient.Size);
          
          Require(!TryOpening(target,pid,launchClient,false,0),"no foreground, no launch");
          Require(!TryOpening(target,pid,launchClient,true,130),"wait for host bounds");
          Require(TryOpening(target,pid,launchClient,true,404),"automatic intro without layout for process "+pid);
          var launch=film;
          var watch=System.Diagnostics.Stopwatch.StartNew();
          bool warmed=false,advancing=false;
          var under=-1;
          while(film!=null&&watch.ElapsedMilliseconds<13500){
             if(launch.Warm&&!warmed){
                var live=config.Copy();live.visible=true;live.rest=false;live.foreground=true;live.pose="signing";
                live.layout=MapStage(launchClient,launchActor,launchEd,guard,pid%2==0?1:2,false,Rectangle.Empty);
                ApplyFrame(live,launchClient,launchActor,true);
                Require(live.fps==30&&state.Contains("\"fps\":15"),"temporary 15 fps, saved preferences unchanged");
                Require(launch.Check(target,launch.Frame)&&launch.AboveHost&&plane.Visible&&Native.GetWindow(target,3)==plane.Handle,"video above prewarmed live skin above host");
                under=await ReadMetric("frames");warmed=true;
             }
             if(warmed&&!advancing&&launch.Fading){
                advancing=true;
                Require(!launch.Completed&&launch.AboveHost&&active&&plane.Visible&&await ReadMetric("frames")>under,"actor moving at start of logo dissolve");
                await CheckFilmEdges(launch,launchClient);
             }
             await Task.Delay(35);
          }
          Require(advancing&&warmed&&under>=0&&await ReadMetric("frames")>under&&active&&plane.Visible,"skin progressed before last frame");
          Require(launch.Stats!=null&&launch.Stats[0]>=390&&launch.Stats[6]>6700&&launch.Stats[6]<9300&&launch.Stats[7]==1&&launch.Stats[8]==1,"video delivery and transparent exit");
          Require(film==null&&launch.Completed&&launch.Shown,"native automatic opening completed");
          var restored=config.Copy();restored.visible=true;restored.foreground=true;restored.pose="signing";
          restored.layout=MapStage(launchClient,launchActor,launchEd,guard,pid%2==0?1:2,false,Rectangle.Empty);
          ApplyFrame(restored,launchClient,launchActor,true);
          Require(state.Contains("\"fps\":30"),"restore requested frame rate after opening");
          Require(!TryOpening(target,pid,launchClient,true,15000)&&!TryOpening(target,pid,launchClient,true,19000),"no duplicate intro");
          Program.Log("splash elapsed ms "+watch.ElapsedMilliseconds);
          Require(watch.ElapsedMilliseconds>6800&&watch.ElapsedMilliseconds<11500,"short splash timing");
       }
       if(CanLaunch){
          var wide=new Rectangle(-17800,32,3072,1824);
          StartFilm(target,wide);
          var early=film;var stop=System.Diagnostics.Stopwatch.StartNew();
          while(!early.Shown&&film!=null&&stop.ElapsedMilliseconds<4500)await Task.Delay(40);
          Require(early.Shown,"early dismissal first paint");
          await Task.Delay(430);
          var held=await ReadMetric("frames");await Task.Delay(430);
          Require(state=="film"&&held==await ReadMetric("frames"),"pause character while fully covered");
          while(film!=null&&!early.Warm&&stop.ElapsedMilliseconds<8500)await Task.Delay(32);
          Require(film==early&&early.Warm&&!early.Fading,"logo proof before transparent transition");
          await Task.Delay(605);await CaptureMovieEdges(early,wide);
          early.Skip();early.Skip();
          while(film!=null&&stop.ElapsedMilliseconds<11000)await Task.Delay(25);
          Require(early.Skipped&&!early.Completed&&film==null&&plane.Visible,"skip releases native video and preserves interaction");
          var resume=liveFrame.Copy();var resumeBounds=plane.Bounds;var resumeBox=destination;
          ApplyFrame(resume,resumeBounds,resumeBox,true);await Task.Delay(600);
          Require(state!="film"&&await ReadMetric("frames")>held,"skip resumes previous character");
       }
       await TestLibrary(sample,scene,actor,editor);
       sample.Close();simulated=IntPtr.Zero;Track();Require(!plane.Visible,"closed target");
    }
    Program.Log("PASS overlay");Close();
 }
}
}
