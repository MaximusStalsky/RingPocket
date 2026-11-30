using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
internal static class Symbols {
 internal static readonly string[] Keys={"folder","folder-preset","groups","docs","ai","games","software","utilities","vpn"};
 internal static string Label(string key) {
  switch(key) {
   case "folder": return "RingPocket";
   case "groups": return UiText.Get("Groups");
   case "docs": return UiText.Get("Documents");
   case "ai": return UiText.Get("AI");
   case "games": return UiText.Get("Games");
   case "software": return UiText.Get("Software");
   case "utilities": return UiText.Get("Utilities");
   case "vpn": return "VPN";
   default: return UiText.Get("Folder");
  }
 }
 internal static string Import(string path) {
  if(String.IsNullOrEmpty(path) || (!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".ico",StringComparison.OrdinalIgnoreCase))) throw new ArgumentException(UiText.Get("BadIconFormat"));
  FileInfo file=new FileInfo(path); if(!file.Exists || file.Length>8*1024*1024)throw new ArgumentException(UiText.Get("MissingOrLargeImage"));
  using(Image image=Image.FromFile(path)) { if(image.Width<1 || image.Height<1 || image.Width>4096 || image.Height>4096)throw new ArgumentException(UiText.Get("ImageDimensions")); using(Bitmap b=new Bitmap(256,256,PixelFormat.Format32bppArgb)) using(Graphics g=Graphics.FromImage(b)) using(MemoryStream ms=new MemoryStream()) { g.InterpolationMode=InterpolationMode.HighQualityBicubic; float scale=Math.Min(240f/image.Width,240f/image.Height); float w=image.Width*scale,h=image.Height*scale; g.DrawImage(image,(256-w)/2,(256-h)/2,w,h); b.Save(ms,ImageFormat.Png); return Convert.ToBase64String(ms.ToArray()); } }
 }
 internal static Bitmap Render(string key,string custom,int size) {
  size=Math.Max(1,Math.Min(1024,size)); Bitmap b=new Bitmap(size,size,PixelFormat.Format32bppArgb);
  using(Graphics g=Graphics.FromImage(b)) { g.SmoothingMode=SmoothingMode.AntiAlias; g.InterpolationMode=InterpolationMode.HighQualityBicubic; g.ScaleTransform(size/100f,size/100f);
   if(!String.IsNullOrEmpty(custom) && custom.Length<1500000) { try { byte[] bytes=Convert.FromBase64String(custom); using(MemoryStream ms=new MemoryStream(bytes)) using(Image img=Image.FromStream(ms)) { if(img.Width<=4096 && img.Height<=4096) { float s=Math.Min(76f/img.Width,76f/img.Height); float w=img.Width*s,h=img.Height*s; g.DrawImage(img,(100-w)/2,(100-h)/2,w,h); return b; } } } catch {} }
   if (key == "folder" || key == null)
   {
       using (var stream=typeof(Symbols).Assembly.GetManifestResourceStream("RingPocket.Hub.png"))
       using (var glyph=Image.FromStream(stream)) { g.PixelOffsetMode=PixelOffsetMode.Half; g.DrawImage(glyph,new Rectangle(0,0,100,100),0,0,glyph.Width,glyph.Height,GraphicsUnit.Pixel); }
   }
   else DrawPreset(g,key);
  }
  return b;
 }

 static GraphicsPath Outline(params PointF[] points)
 {
     var path=new GraphicsPath();
     path.AddPolygon(points);
     return path;
 }
 static GraphicsPath Rounded(float x,float y,float w,float h,float r)
 {
     var path=new GraphicsPath();
     float d=r*2;
     path.AddArc(x,y,d,d,180,90); path.AddArc(x+w-d,y,d,d,270,90);
     path.AddArc(x+w-d,y+h-d,d,d,0,90); path.AddArc(x,y+h-d,d,d,90,90);
     path.CloseFigure(); return path;
 }
 static void Face(Graphics g,GraphicsPath p,Brush shade,Pen line)
 {
     g.FillPath(shade,p); g.DrawPath(line,p);
 }
 static void DrawPreset(Graphics g,string key)
 {
     using(var line=new Pen(Color.FromArgb(239,244,251),4.4f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
     using(var shade=new LinearGradientBrush(new Rectangle(10,10,80,80),Color.FromArgb(202,184,199,218),Color.FromArgb(190,100,116,140),62))
     using(var light=new SolidBrush(Color.FromArgb(236,242,250)))
     {
         switch(key)
         {
             case "groups":
                 using(var rear=Rounded(18,19,49,49,10)) Face(g,rear,shade,line);
                 using(var front=Rounded(34,35,49,49,10)) Face(g,front,shade,line);
                 g.DrawLine(line,47,59,68,59); g.DrawLine(line,57,49,57,69);
                 break;
             case "docs":
                 using(var rear=Rounded(21,25,48,57,5)) Face(g,rear,shade,line);
                 using(var face=Outline(new PointF(35,15),new PointF(63,15),new PointF(78,31),new PointF(78,72),new PointF(35,72))) Face(g,face,shade,line);
                 g.DrawLines(line,new[]{new PointF(62,17),new PointF(62,32),new PointF(76,32)});
                 g.DrawLine(line,45,46,66,46);g.DrawLine(line,45,56,60,56);
                 break;
             case "ai":
                 using(var star=new GraphicsPath()){
                     star.AddBezier(44,23,48,42,55,49,73,54);
                     star.AddBezier(73,54,55,58,48,66,44,86);
                     star.AddBezier(44,86,40,67,33,58,14,54);
                     star.AddBezier(14,54,32,49,40,43,44,23); star.CloseFigure();
                     Face(g,star,shade,line);
                 }
                 g.FillPolygon(light,new[]{new PointF(74,12),new PointF(78,22),new PointF(89,26),new PointF(78,31),new PointF(74,42),new PointF(69,31),new PointF(59,26),new PointF(70,22)});
                 break;
             case "games":
                 using(var pad=new GraphicsPath()){
                     pad.AddBezier(18,48,22,29,30,27,42,31); pad.AddBezier(42,31,48,34,52,34,58,31);
                     pad.AddBezier(58,31,73,26,79,31,83,48); pad.AddBezier(83,48,88,64,88,78,79,79);
                     pad.AddBezier(79,79,72,80,65,66,59,64); pad.AddLine(59,64,42,64);
                     pad.AddBezier(42,64,34,66,29,80,21,79); pad.AddBezier(21,79,12,77,13,65,18,48);
                     pad.CloseFigure();Face(g,pad,shade,line);
                 }
                 g.DrawLine(line,25,48,42,48);g.DrawLine(line,33.5f,39.5f,33.5f,56.5f);
                 g.FillEllipse(light,61,40,7,7);g.FillEllipse(light,70,48,7,7);
                 break;
             case "software":
                 using(var rear=Rounded(28,19,55,46,6)) Face(g,rear,shade,line);
                 using(var front=Rounded(15,32,57,46,6)) Face(g,front,shade,line);
                 g.DrawLine(line,18,44,69,44);
                 g.DrawLines(line,new[]{new PointF(32,53),new PointF(40,59),new PointF(32,65)});
                 g.DrawLine(line,47,65,55,65);break;
             case "utilities":
                 using(var wrench=new GraphicsPath()){
                     wrench.AddBezier(55,24,61,18,70,16,79,19); wrench.AddLine(79,19,66,33);
                     wrench.AddLines(new[]{new PointF(66,33),new PointF(69,41),new PointF(77,44),new PointF(90,31)});
                     wrench.AddBezier(90,31,95,52,79,63,63,57);wrench.AddLine(63,57,38,83);
                     wrench.AddBezier(38,83,28,92,16,80,24,70);wrench.AddLine(24,70,50,45);
                     wrench.AddBezier(50,45,47,38,49,29,55,24);wrench.CloseFigure();Face(g,wrench,shade,line);
                 }
                 g.FillEllipse(light,29,73,5,5); break;
             case "vpn":
                 g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                 using(var f=new Font("Segoe UI",36,FontStyle.Bold,GraphicsUnit.Pixel))
                 using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                     g.DrawString("VPN",f,light,new RectangleF(0,0,100,100),fmt);
                 break;
             default:
                 using(var folder=new GraphicsPath()){
                     folder.AddLines(new[]{new PointF(15,31),new PointF(42,31),new PointF(49,38),new PointF(82,38),new PointF(82,73),new PointF(15,73)});
                     folder.CloseFigure();Face(g,folder,shade,line);
                 }
                 using(var flap=Outline(new PointF(23,45),new PointF(88,45),new PointF(79,75),new PointF(15,75)))
                     Face(g,flap,shade,line);
                 break;
         }
     }
 }
}
