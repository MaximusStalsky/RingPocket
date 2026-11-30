using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// All paths are painted to premultiplied transparent surfaces. No readback of the desktop.
internal static class RingArt
{
    internal static readonly string[] Styles = { "graphite", "petals", "orbit" };
    internal static string[] Names { get { return new[] { UiText.Get("Graphite"), UiText.Get("Petals"), UiText.Get("Orbit") }; } }
    internal const int Margin = 7;

    static PointF Polar(Point c, float radius, double angle)
    {
        double a = angle * Math.PI / 180;
        return new PointF(c.X + radius * (float)Math.Cos(a), c.Y + radius * (float)Math.Sin(a));
    }

    static RectangleF Circle(Point c, float r) { return new RectangleF(c.X-r,c.Y-r,r*2,r*2); }
    static void Surface(Graphics g, GraphicsPath path, Color top, Color bottom, Color edge)
    {
        RectangleF rect = path.GetBounds();
        using (var fill = new LinearGradientBrush(rect, top, bottom, 68f))
        using (var rim = new Pen(edge, 1f) { Alignment = PenAlignment.Inset })
        {
            g.FillPath(fill,path); g.DrawPath(rim,path);
        }
    }

    internal static GraphicsPath Tile(RectangleF r, float rad)
    {
        var path = new GraphicsPath();
        float d = rad * 2;
        path.AddArc(r.Left,r.Top,d,d,180,90); path.AddArc(r.Right-d,r.Top,d,d,270,90);
        path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); path.AddArc(r.Left,r.Bottom-d,d,d,90,90);
        path.CloseFigure(); return path;
    }

    // Four tangent corners round the transitions between the radial lines and the two arcs.
    static GraphicsPath PetalPath(Point center, Fan.Petal p)
    {
        float inner = p.Inner - 3, outer = p.Outer - 1;
        float start = p.Start + 1.4f, end = p.Start+p.Sweep-1.4f;
        float corner = Math.Min(8, inner * (end-start) * (float)Math.PI / 720);
        float ai = corner/inner * 57.29578f, ao = corner/outer * 57.29578f;
        var path = new GraphicsPath();
        path.AddArc(Circle(center,outer),start+ao,end-start-ao*2);
        PointF a = Polar(center,outer,end), b = Polar(center,inner,end);
        path.AddBezier(path.GetLastPoint(),a,a,Polar(center,outer-corner,end));
        path.AddLine(path.GetLastPoint(),Polar(center,inner+corner,end));
        path.AddBezier(path.GetLastPoint(),b,b,Polar(center,inner,end-ai));
        path.AddArc(Circle(center,inner),end-ai,start-end+ai*2);
        a=Polar(center,inner,start); b=Polar(center,outer,start);
        path.AddBezier(path.GetLastPoint(),a,a,Polar(center,inner+corner,start));
        path.AddLine(path.GetLastPoint(),Polar(center,outer-corner,start));
        path.AddBezier(path.GetLastPoint(),b,b,Polar(center,outer,start+ao));
        path.CloseFigure(); return path;
    }

    internal static Rectangle IconBounds(Fan fan,int index,bool active)
    {
        Point center=fan.IconCenter(index);
        int size=fan.OrbitIconSize>0 ? fan.OrbitIconSize : 30;
        return new Rectangle(center.X-size/2,center.Y-size/2,size,size);
    }

    static void Glow(Graphics g, Rectangle icon)
    {
        int side=(int)Math.Ceiling(icon.Width*1.35)+10;
        var halo=new Rectangle(icon.X+(icon.Width-side)/2,icon.Y+(icon.Height-side)/2,side,side);
        using (var ellipse=new GraphicsPath())
        {
            ellipse.AddEllipse(halo);
            using (var light=new PathGradientBrush(ellipse))
            {
                light.CenterColor=Color.FromArgb(195,155,204,255);
                light.SurroundColors=new[]{Color.FromArgb(0,155,204,255)};
                light.FocusScales=new PointF(.42f,.42f);
                g.FillPath(light,ellipse);
            }
        }
    }

    internal static void Wheel(Graphics g, Fan fan, Bitmap[] icons, string style, int hover)
    {
        if (fan.Count == 0) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        bool petals = style == "petals", orbit = style == "orbit";
        if (!petals && !orbit)
        {
            using (var plate = new GraphicsPath())
            {
                if (fan.Span >= 359.9f) plate.AddEllipse(Circle(fan.Center, fan.Radius));
                else {
                    RectangleF r=Circle(fan.Center,fan.Radius);
                    plate.AddPie(r.X,r.Y,r.Width,r.Height,fan.Direction-fan.Span/2,fan.Span);
                }
                Surface(g,plate,Color.FromArgb(53,56,64),Color.FromArgb(29,31,37),Color.FromArgb(106,111,125));
            }
        }
        for (int i=0;i<fan.Count;i++)
        {
            Point pos=fan.IconCenter(i);
            bool active=i==hover;
            if (petals)
            {
                using (var p=PetalPath(fan.Center,fan.Geometry(i)))
                    Surface(g,p,active?Color.FromArgb(206,221,240):Color.FromArgb(94,103,120),
                              active?Color.FromArgb(137,160,197):Color.FromArgb(51,58,72),
                              active?Color.FromArgb(238,246,255):Color.FromArgb(132,143,161));
            }
            else if (orbit)
            {
                // Layered windows pass clicks through fully transparent pixels.
                using (var hitSurface = new SolidBrush(Color.FromArgb(1,0,0,0)))
                    g.FillRectangle(hitSurface,fan.OrbitTile(i));
                if (active) Glow(g,IconBounds(fan,i,true));
            }
            else if (active)
            {
                const float size=44;
                using (var p=Tile(new RectangleF(pos.X-size/2,pos.Y-size/2,size,size),14))
                    Surface(g,p,active?Color.FromArgb(78,100,136):Color.FromArgb(54,60,76),
                              active?Color.FromArgb(47,64,96):Color.FromArgb(28,32,46),
                              active?Color.FromArgb(147,179,219):Color.FromArgb(105,115,137));
            }
            Bitmap image = i<icons.Length?icons[i]:null;
            if (image==null) continue;
            var bounds=IconBounds(fan,i,active);
            if(image.Size==bounds.Size) g.DrawImageUnscaled(image,bounds.Location);
            else g.DrawImage(image,bounds);
        }
    }

    internal static void Hub(Graphics g, Point c, Bitmap glyph, bool editing, string page)
    {
        // Rasterize the two concentric fills at 4x before compositing onto the cached hub.
        const int half=28, side=half*2+1, scale=4;
        using (var raster=new Bitmap(side*scale,side*scale,PixelFormat.Format32bppPArgb))
        {
            var center=new Point(half,half);
            var face=Circle(center,22.35f);
            using (var hi=Graphics.FromImage(raster))
            using (var shadow=new SolidBrush(Color.FromArgb(70,0,0,0)))
            using (var rim=new SolidBrush(editing?Color.FromArgb(179,210,244):Color.FromArgb(147,156,171)))
            using (var fill=new LinearGradientBrush(face,Color.FromArgb(65,71,82),Color.FromArgb(31,35,44),68f))
            {
                hi.ScaleTransform(scale,scale);
                hi.SmoothingMode=SmoothingMode.AntiAlias;
                hi.FillEllipse(shadow,half-24,half-22,48,48);
                hi.FillEllipse(rim,Circle(center,23.5f));
                hi.FillEllipse(fill,face);
            }
            var state=g.Save();
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(raster,new Rectangle(c.X-half,c.Y-half,side,side),0,0,raster.Width,raster.Height,GraphicsUnit.Pixel);
            g.Restore(state);
        }
        if(glyph!=null) {
            var bounds=new Rectangle(c.X-15,c.Y-(page==null?15:19),30,30);
            if(glyph.Size==bounds.Size) g.DrawImageUnscaled(glyph,bounds.Location);
            else g.DrawImage(glyph,bounds);
        }
        if(page!=null)
        using(var font=new Font("Segoe UI",8,GraphicsUnit.Pixel))
        using(var align=new StringFormat{Alignment=StringAlignment.Center})
            g.DrawString(page,font,Brushes.White,new RectangleF(c.X-19,c.Y+9,38,12),align);
    }

    internal static Bitmap Layer(Fan fan, Bitmap[] icons, string style, int hover)
    {
        int side=(fan.Radius+Margin)*2+1;
        var layer=new Bitmap(side,side,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(layer)){
            g.TranslateTransform(side/2-fan.Center.X,side/2-fan.Center.Y);
            Wheel(g,fan,icons,style,hover);
        }
        return layer;
    }

    internal static void Frame(Graphics g, Point center, Bitmap layer, float reveal)
    {
        if (layer==null || reveal<=0) return;
        if (reveal>=1) { g.DrawImageUnscaled(layer,center.X-layer.Width/2,center.Y-layer.Height/2); return; }
        float scale=0.16f+0.84f*reveal;
        int w=Math.Max(1,(int)Math.Round(layer.Width*scale));
        g.InterpolationMode=InterpolationMode.Bilinear;
        g.DrawImage(layer,new Rectangle(center.X-w/2,center.Y-w/2,w,w));
    }
}
