// Star Rail Companion - one-shot local offline compositor (60 Hz, original 30 Hz timecodes).
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
internal sealed class Take:IDisposable{
  static bool hd;
  static readonly string enhanced=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sharp");
  static readonly string raw=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"raw");
  static float Clamp(float x){return Math.Min(1f,Math.Max(0f,x));}
  static float S(float a,float b,float x){float t=Clamp((x-a)/(b-a));return t*t*(3-2*t);}
  static float Q(float a,float b,float x){float t=Clamp((x-a)/(b-a));return t*t*t*(t*(t*6-15)+10);}
  static float L(float a,float b,float t){return a+(b-a)*t;}
  static float Sin(double a){return (float)Math.Sin(a);}
  static float Cos(double a){return (float)Math.Cos(a);}
  static float Sq(float a){return a*a;}
  static float Bell(float x,float a,float b){return (float)Math.Exp(-Sq((x-a)/b));}
  static Color Tint(int rgb,float opacity){return Color.FromArgb((int)(Clamp(opacity)*255+.5f),(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
  static SolidBrush Brush(int hex,float a){return new SolidBrush(Tint(hex,a));}
  readonly Dictionary<string,FileStream> files=new Dictionary<string,FileStream>();
  readonly Dictionary<string,Bitmap> shots=new Dictionary<string,Bitmap>();
  readonly Dictionary<string,int> seen=new Dictionary<string,int>();
  readonly byte[] buf=new byte[Math.Max(2160*1216,W*H)*4];
  readonly ImageAttributes edge=new ImageAttributes();
  readonly Font display=new Font("Segoe UI",30,FontStyle.Bold|FontStyle.Italic,GraphicsUnit.Pixel);
  readonly Font cap=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel);
  readonly Font digits=new Font("Consolas",21,FontStyle.Bold,GraphicsUnit.Pixel);
  readonly Font af=new Font("Consolas",24,FontStyle.Bold,GraphicsUnit.Pixel);
  static int W=1920,H=1080;
  static float scale=1;
  Take(){edge.SetWrapMode(WrapMode.TileFlipXY);}
  Bitmap Get(string id,int n=0){
    bool useHD=hd&&id!="beach";
    int w=id=="beach"?2160:useHD?2560:1280,h=id=="beach"?1216:useHD?1440:720;
    if(!files.ContainsKey(id)){
       files[id]=new FileStream(Path.Combine(useHD?enhanced:raw,id+".bgra"),FileMode.Open,FileAccess.Read,FileShare.Read);
       shots[id]=new Bitmap(w,h,PixelFormat.Format32bppPArgb);seen[id]=-1;
    }
    Bitmap bmp=shots[id];
    if(seen[id]!=n){
       var f=files[id];int len=w*h*4;
       if(n<0||((long)n+1)*len>f.Length)throw new Exception("source bounds "+id+" #"+n);
       if(f.Position!=n*(long)len)f.Position=n*(long)len;
       int count=0;while(count<len){var r=f.Read(buf,count,len-count);if(r==0)throw new EndOfStreamException(id);count+=r;}
       var data=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
       Marshal.Copy(buf,0,data.Scan0,len);bmp.UnlockBits(data);seen[id]=n;
    }
    return bmp;
  }
  public void Dispose(){
     foreach(var f in files.Values)f.Dispose();
     foreach(var b in shots.Values)b.Dispose();edge.Dispose();display.Dispose();cap.Dispose();digits.Dispose();af.Dispose();
  }
  static void Rect(Graphics g,int c,float o,float x=0,float y=0,float w=1920,float h=1080){
     if(o<=.002)return;using(var b=Brush(c,o))g.FillRectangle(b,x,y,w,h);
  }
  static void Glow(Graphics g,float x,float y,float w,float h,int c,float alpha){
     if(alpha<.002)return;
     using(var path=new GraphicsPath()){
        path.AddEllipse(x-w,y-h,w*2,h*2);
        using(var b=new PathGradientBrush(path)){
           b.CenterColor=Tint(c,alpha);
           b.SurroundColors=new[]{Tint(c,0)};
           b.CenterPoint=new PointF(x,y);
           b.Blend=new Blend(){Positions=new[]{0f,.24f,.5f,.76f,1f},Factors=new[]{0f,.06f,.25f,.71f,1f}};
           g.FillEllipse(b,x-w,y-h,w*2,h*2);
        }
     }
  }
  static void Star(Graphics g,float x,float y,float size,int color,float a,float spin=0){
    var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(spin);
    using(var p=new GraphicsPath()){
       float k=size*.13f;
       p.AddBezier(0,-size,k,-k,k,-k,size*.72f,0);
       p.AddBezier(size*.72f,0,k,k,k,k,0,size);
       p.AddBezier(0,size,-k,k,-k,k,-size*.72f,0);
       p.AddBezier(-size*.72f,0,-k,-k,-k,-k,0,-size);
       p.CloseFigure();using(var b=Brush(color,a))g.FillPath(b,p);
    }
    g.Restore(s);
  }
  static void Flare(Graphics g,float x,float y,float k,float alpha,int tint=0xffedcb){
    if(alpha<=.001)return;
    Glow(g,x,y,490*k,360*k,tint,alpha*.65f);
    Glow(g,x,y,880*k,42*k,0xfffaec,alpha*.62f);
    Glow(g,x,y,205*k,200*k,0xffffff,alpha);
    Star(g,x,y,115*k,0xffffff,alpha,14);
  }
  void Picture(Graphics g,Bitmap src,RectangleF to,float cx,float cy,float sw,float sh,float opacity){
    if(opacity<.001)return;
    if(hd&&src.Width==2560&&src.Height==1440){cx*=2;cy*=2;sw*=2;sh*=2;}
    cx=Math.Min(src.Width-sw*.5f,Math.Max(sw*.5f,cx));cy=Math.Min(src.Height-sh*.5f,Math.Max(sh*.5f,cy));
    var from=new RectangleF(cx-sw/2,cy-sh/2,sw,sh);
    var points=new[]{new PointF(to.Left,to.Top),new PointF(to.Right,to.Top),new PointF(to.Left,to.Bottom)};
    if(opacity<.999){
      var m=new ColorMatrix(){Matrix33=Clamp(opacity)};
      edge.SetColorMatrix(m);
    }
    g.DrawImage(src,points,from,GraphicsUnit.Pixel,edge);
    if(opacity<.999)edge.ClearColorMatrix();
  }
  void Stage(Graphics g,string id,int ix,float zoom,float px,float py,float opacity=1){
    var a=Get(id,ix);
    float w=1280/zoom;
    if(id=="mark"){
       var mat=new ColorMatrix(){Matrix00=.975f,Matrix11=.962f,Matrix22=.95f,Matrix40=.014f,Matrix41=.048f,Matrix42=.108f};
       edge.SetColorMatrix(mat);
    }
    Picture(g,a,new RectangleF(0,0,1920,1080),px,py,w,w*9/16f,opacity);
    if(id=="mark")edge.ClearColorMatrix();
  }
  static void Bracket(Graphics g,Pen p,float x,float y,float u,float v){
    g.DrawLines(p,new[]{new PointF(x+u,y),new PointF(x,y),new PointF(x,y+v)});
  }
  void Finder(Graphics g,float n){
     float alpha=(1-S(22,31,n))*.88f;
     if(alpha<.002)return;
     float k=L(58,82,S(0,28,n));
     using(var line=new Pen(Tint(0x346992,alpha*.58f),2)){
       for(int side=-1;side<=1;side+=2)for(int row=-1;row<=1;row+=2)Bracket(g,line,960+side*(960-k),540+row*(540-k),-56*side,-56*row);
       float rw=L(415,296,S(0,19,n)),rh=rw*.77f;
       line.Color=Tint(0x496996,alpha*.39f);
       for(int side=-1;side<=1;side+=2)for(int row=-1;row<=1;row+=2)Bracket(g,line,960+side*rw,530+row*rh,-23*side,-23*row);
     }
     using(var b=Brush(0x284774,alpha*.93f))g.DrawString("01 / 03",af,b,105,90);
     Star(g,222,104,11,0xf695ad,alpha,-5);
  }
  void Identity(Graphics g,float x,float y,float w,int idx){
    var s=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(w/544f,w/544f);
    Star(g,16,0,21,0x5874db,1,9);Star(g,30,-10,8,0xf4a330,1);
    using(var ink=Brush(0x274d92,1f))g.DrawString("ROBIN",display,ink,40,-22);
    using(var b=Brush(0x519dbd,.94f)){
       var t="SUMMER LIVE";for(int j=0;j<t.Length;j++)g.DrawString(t[j].ToString(),cap,b,174+13*j,-10);
    }
    for(int i=0;i<25;i++){
       float h=5+17*Sq(Sin((i+idx)*.48));
       Rect(g,i%4==0?0xf898b4:0x8ecbe5,.85f,367+i*3.7f,-h/2,2,h);
    }
    using(var ink=Brush(0x375387,.96f))g.DrawString("0"+(idx+1),digits,ink,507,-13);
    g.Restore(s);
  }
  void Back(Graphics g,float n){
     float t=S(20,125,n);float w=2050-100*t;
     Picture(g,Get("beach"),new RectangleF(0,0,1920,1080),1050+45*t,603,w,w*9/16,1);
     Rect(g,0xb7eeff,.22f);
     Glow(g,1260,420,1460,1025,0xfffbed,.8f);
     for(int i=0;i<48;i++){
        float x=((179*i+37)%2070)-78+48*Sin(n*.018+i),y=((367*i+81)%1330)-80-n*(.34f+.54f*(i%3));
        float r=4+(i*33%18);
        if(i%4==0)Star(g,x,y,1.5f*r,0xffffff,.65f,16*Sin(n*.03+i));
        else if(i%3==0){using(var pen=new Pen(Tint(0xffffff,.6f),3))g.DrawEllipse(pen,x-r,y-r,r*2,r*2);}
        else{var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(13*i+n*.83f);Rect(g,new[]{0xf999be,0xffe376,0xffffff,0x66ffea}[i%4],.86f,-r*.3f,-r*.75f,.51f*r,1.31f*r);g.Restore(s);}
     }
  }
  void Print(Graphics g,int i,float n){
    float snap=new float[]{27,59,90}[i];
    float show=i==0?1:S(snap-28,snap-14,n);
    if(show<.001)return;
    float focus=S(24,68,n);
    float land=S(snap-28,snap+15,n);
    float floatIn=S(snap-24,snap+2,n);
    float tilt=i==0?L(0,-7.2f,focus)+.9f*Sin(n*.032)*focus:
               i==1?L(12,1.65f,land)-1.1f*Sin(n*.034):
                    L(17,6.5f,land)+.82f*Sin(n*.04+1);
    float card=i==0?focus:1;
    float w=i==0?L(1960,568,focus):L(765,574,land);
    float h=i==0?L(1102.5f,718,focus):L(910,718,land);
    float x=i==0?L(960,376,focus):i==1?L(1830,961,land):L(2180,1542,land);
    float y=i==0?L(540,528,focus):i==1?L(658,474,land):L(743,540,land);
    x+=card*9*Sin(n*.021+i*2.5);y+=card*9*Cos(n*.038+i*1.8);
    float hit=Bell(n,snap+1,3.4f);
    float pull=1+card*(.021f*hit-.018f*S(91,126,n));
    float w0=w/2,h0=h/2,frame=16*card,foot=69*card;
    var sv=g.Save();g.TranslateTransform(x,y);g.RotateTransform(tilt);g.ScaleTransform(pull,pull);
    if(i>0&&show<1){
      // The print physically enters the frame. Its back is revealed by the previous print.
      if(i==1)g.TranslateTransform(440*(1-show),490*(1-show));else g.TranslateTransform(350*(1-show),260*(1-show));
    }
    if(card>.01f){
       for(int k=0;k<10;k++){
          float e=3+2*k;
          Rect(g,0x042561,card*(.016f+.015f*(1-k*.1f)),-w0-frame-e+9,-h0-frame-e+16,w+frame*2+2*e,h+frame+foot+e*2);
       }
       Rect(g,0xfffefb,1,-w0-frame,-h0-frame,w+2*frame,h+foot+frame);
       if(card>.78){Identity(g,-w0+8,h0+foot/2-1,w-16,i);Rect(g,0xfffefb,1-S(.78f,.98f,card),-w0-1,h0,w+2,foot);}
    }
    n=(float)Math.Round(n);
    var src=i==0?Get("water",Math.Min(44,12+(int)(1.15f*n))):
         i==1?Get("sun",Math.Max(0,Math.Min(32,(int)((n-30)*1.07f)))):
              Get("glasses",Math.Max(0,Math.Min(32,(int)((n-62)*1.10f))));
    float sourceH=i==0?L(644+18*S(0,23,n),676,focus):
        i==1?L(576,638,land):L(481,625,land);
    float cx=i==0?640:i==1?L(665,525,floatIn):L(657,644,floatIn);
    float cy=i==0?363:i==1?sourceH/2+70:358;
    Picture(g,src,new RectangleF(-w0,-h0,w,h),cx,cy,sourceH*w/h,sourceH,1);
    if(card>.1){
       using(var pen=new Pen(Tint(0x6194be,.2f*card),1.6f))g.DrawRectangle(pen,-w0,-h0,w,h);
       float sweep=S(snap-5,snap+30,n);
       if(sweep>0&&sweep<1){
         var glass=g.Save();g.SetClip(new RectangleF(-w0-frame,-h0-frame,w+frame*2,h+frame+foot));
         g.TranslateTransform(L(-w,w,sweep),0);g.RotateTransform(21);
         using(var b=new LinearGradientBrush(new RectangleF(-170,-1260,340,2520),Tint(0xf1ffff,0),Tint(0xffffff,.225f*card),0f)){
           b.SetBlendTriangularShape(.55f,1);g.FillRectangle(b,-170,-1250,340,2500);
         }g.Restore(glass);
       }
    }
    if(i!=0&&hit>.001f)Rect(g,0xfffcf6,.33f*hit,-w0,-h0,w,h);
    g.Restore(sv);
  }
  void Photo(Graphics g,float n){
    if(n>24)Back(g,n);
    Print(g,1,n);Print(g,0,n);
    Print(g,2,n);
    Finder(g,n);
    float f=Bell(n,27,3.1f);Rect(g,0xfffbf1,.38f*f);
    Flare(g,1248,329,1.04f,f);
    Flare(g,880,218,.93f,Bell(n,59,3.7f));
    Flare(g,1646,448,.9f,Bell(n,90,4.1f),0xffdbe8);
    if(n>62){
      Star(g,695-20*Sin(n*.035),235,19+26*Sq(Sin(n*.053)),0xffffff,S(63,74,n),n*.66f);
      Star(g,654,282,16,0xffe378,S(66,74,n),14);
      Star(g,1247,827,45,0xfffdfa,S(88,99,n),-7);
      Star(g,1271,773,17,0xffcf79,S(89,103,n),-7);
    }
  }
  void Show(Graphics g,int n){
    if(n<=137)Photo(g,n);
    if(n>=123&&n<=152){
       float u=S(123,138,n);
       Stage(g,"wide",n-102,L(1.145f,1.285f,S(123,154,n)),640,389,u);
       float f=Bell(n,131,5.6f);
       Rect(g,0xe1fbff,.24f*f);Flare(g,L(1650,850,S(122,135,n)),L(448,540,u),2.7f,f,0xdbfffc);
    }
    // The original frames are used directly for the fast lift, star and palm.
    // Compressed ramps avoid introducing synthetic faces through large movements.
    if(n>=153&&n<=211){
       int j=n<=205?n-153:52+(n-205)*2;
       Stage(g,"mic",j,L(1.16f,1.129f,S(153,212,n)),640,391,1);
    }
    if(n>=212&&n<=255){
       int j=n<=250?n-212:38+(n-250)*2;
       Stage(g,"pop",j,L(1.135f,1.23f,S(212,256,n)),640,395);
    }
    if(n>=256&&n<296){
       int j=n<=282?n-256:26+(n-282)*2;
       Stage(g,"reach",j,L(1.161f,1.135f,S(256,295,n)),626,391);
    }
    if(n>=142&&n<=162){float a=Bell(n,152.6f,3.35f);Glow(g,960,526,1230,900,0xb4f3ff,.47f*a);}
    if(n>=246&&n<=268){
        float u=S(247,267,n),f=Bell(n,255.4f,3.3f);
        Flare(g,L(1880,-110,u),L(755,230,u),2.1f,f,0xffec87);
        Rect(g,0xffeca9,.37f*f);
    }
    if(n>=286&&n<296){
       float u=S(290,296,n);
       Flare(g,L(602,940,u),525,2,u,0xeaf9ff);Rect(g,0xe6efff,.73f*u);
    }
    if(n>=296){
       float elapsed=(n-296)/124f;
       Stage(g,"mark",n-296,1.234f+.077f*Sin(Math.PI*elapsed*.77),640,360);
       // Preserve the PV's animated marks. Let the sea-blue stage light remain
       // behind them so the handoff does not run through a black frame.
       var canvas=g.Save();
       using(var b=new LinearGradientBrush(new RectangleF(-3,-3,1926,1086),Tint(0x071c49,.021f),Tint(0x266e94,.046f),57f)){
          g.FillRectangle(b,0,0,1920,1080);
       }
       float k=S(296,320,n);
       Glow(g,935+172*Sin(5*elapsed),550,1120,868,0x1b4580,.044f*k);
       Glow(g,130+elapsed*160,1040,1098,429,0x4e66b9,.16f*k);
       Glow(g,1900-elapsed*78,-121,970,658,0x35bdea,.17f*k);
       for(int i=0;i<57;i++){
          float px=(i*347+82)%2080-25-(n-296)*(.035f+.067f*(i%5)),py=(i*187+7)%1200-(n-296)*(.16f+.18f*(i%4));
          if(px>550&&px<1360&&py>240&&py<790)continue;
          float o=(.18f+.67f*Sq(Cos(.039*n+i)))*k;
          if(i%8==0)Star(g,px,py,5+i%9,i%3==0?0xffdfbd:0xc0faff,o,-9);
          else{float r=1+i%3;using(var b=Brush(0xb1e8ff,o*.66f))g.FillEllipse(b,px,py,r,r);}
       }
       g.Restore(canvas);
       if(n<310){
          float u=1-S(296,308,n);
          Rect(g,0xeffdff,.70f*u);
          Flare(g,960,540,1.3f,u);
       }
    }
  }
  void Exposure(Graphics dst,int n){
    if(scale<.95f||n<30||n>100){Show(dst,n);return;}
    // Three sub-exposures ~1/140 s across paper movement. All use the same
    // source tick, so no ghost image is introduced in the captured face.
    Photo(dst,n);
    using(var extra=new Bitmap(W,H,PixelFormat.Format32bppPArgb)){
      for(int i=0;i<2;i++){
        using(var brush=Graphics.FromImage(extra)){
          brush.Clear(Color.FromArgb(234,247,252));
          brush.InterpolationMode=InterpolationMode.HighQualityBicubic;
          brush.PixelOffsetMode=PixelOffsetMode.Half;
          brush.SmoothingMode=SmoothingMode.AntiAlias;
          brush.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
          brush.ScaleTransform(scale,scale);
          Photo(brush,n+(i==0?-.215f:.215f));
        }
        Picture(dst,extra,new RectangleF(0,0,1920,1080),W*.5f,H*.5f,W,H,i==0?.3333f:.25f);
      }
    }
  }
  void Render(int n,string directory){
    using(var canvas=new Bitmap(W,H,PixelFormat.Format32bppPArgb)){
       using(var g=Graphics.FromImage(canvas)){
           g.Clear(Color.FromArgb(234,247,252));
           g.CompositingQuality=CompositingQuality.HighSpeed;
           g.PixelOffsetMode=PixelOffsetMode.Half;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
           g.SmoothingMode=SmoothingMode.AntiAlias;
           g.InterpolationMode=scale<.95?InterpolationMode.HighQualityBilinear:InterpolationMode.HighQualityBicubic;
           g.ScaleTransform(scale,scale);
           Exposure(g,n);
       }
       if(scale<.95)canvas.Save(Path.Combine(directory,n.ToString("0000")+".jpg"),ImageFormat.Jpeg);
       else{
         var bits=canvas.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
         int length=W*H*4;Marshal.Copy(bits.Scan0,buf,0,length);canvas.UnlockBits(bits);
         using(var f=new FileStream(Path.Combine(directory,n.ToString("0000")+".bgra"),FileMode.Create,FileAccess.Write,FileShare.None,131072))f.Write(buf,0,length);
       }
    }
  }
  public static void Main(string[] args){
     var folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,args[0]);Directory.CreateDirectory(folder);
     if(args[0]=="master3k"){hd=true;W=3072;H=1728;scale=1.60f;}
     if(args[0]=="review"){W=960;H=540;scale=.5f;}
     var range=new List<int>();
     if(args.Length>1)for(int i=1;i<args.Length;i++)range.Add(int.Parse(args[i]));
     else for(int n=0;n<420;n++)range.Add(n);
     int done=0;var watch=System.Diagnostics.Stopwatch.StartNew();
     Parallel.ForEach<int,Take>(range,new ParallelOptions{MaxDegreeOfParallelism=hd?3:5},()=>new Take(),
       (n,loop,reader)=>{reader.Render(n,folder);int count=Interlocked.Increment(ref done);
          if(count%60==0||count==range.Count)Console.WriteLine(count+" frames "+watch.Elapsed.TotalSeconds.ToString("F1")+"s");return reader;},reader=>reader.Dispose());
  }
}
