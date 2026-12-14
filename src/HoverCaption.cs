using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class HoverCaption : Form
{
    readonly LayeredSurface surface = new LayeredSurface();
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    internal HoverCaption()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            // Non-activating, click-through layered tool window, including over other petals.
            cp.ExStyle |= 0x08000000 | 0x80000 | 0x80 | 0x20;
            return cp;
        }
    }

    internal static string NameFor(string path)
    {
        string clean = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string name = Path.GetFileName(clean);
        if (string.IsNullOrEmpty(name)) return path;
        string ext = Path.GetExtension(name);
        if (ext.Length == 0) return name;
        bool shortcut = ext.Equals(".lnk",StringComparison.OrdinalIgnoreCase) || ext.Equals(".url",StringComparison.OrdinalIgnoreCase);
        if (!shortcut && Directory.Exists(path)) return name;
        string title = Path.GetFileNameWithoutExtension(name);
        if (shortcut)
        {
            foreach (string suffix in new[]{" — ярлык"," - ярлык"," - Shortcut"})
                if (title.EndsWith(suffix,StringComparison.OrdinalIgnoreCase))
                { title=title.Substring(0,title.Length-suffix.Length); break; }
            if (title.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)) title=Path.GetFileNameWithoutExtension(title);
        }
        return string.IsNullOrWhiteSpace(title) ? name : title;
    }

    enum Side { Above, Below, Left, Right }

    internal static Rectangle Place(Rectangle icon, Point hub, Rectangle work, Size size)
    {
        int w=Math.Min(work.Width,size.Width), h=Math.Min(work.Height,size.Height);
        int cx=icon.Left+icon.Width/2, cy=icon.Top+icon.Height/2;
        int dx=cx-hub.X, dy=cy-hub.Y;
        Side vertical=dy<=0 ? Side.Above : Side.Below, horizontal=dx<0 ? Side.Left : Side.Right;
        Side otherVertical=dy<=0 ? Side.Below : Side.Above, otherHorizontal=dx<0 ? Side.Right : Side.Left;
        // A diagonal pair shares the upper or lower side on every ring.
        var choices=dx==0 && dy==0 ? new[]{Side.Above,Side.Below,Side.Right,Side.Left}
            : Math.Abs(dy)>=Math.Abs(dx)
            ? new[]{vertical,horizontal,otherHorizontal,otherVertical}
            : new[]{horizontal,vertical,otherVertical,otherHorizontal};
        const int gap=6;
        Rectangle candidate=Rectangle.Empty;
        foreach (Side side in choices)
        {
            int x=Math.Max(work.Left,Math.Min(work.Right-w,cx-w/2));
            int y=Math.Max(work.Top,Math.Min(work.Bottom-h,cy-h/2));
            switch(side) {
                case Side.Above: y=icon.Top-gap-h; break;
                case Side.Below: y=icon.Bottom+gap; break;
                case Side.Left:  x=icon.Left-gap-w; break;
                case Side.Right: x=icon.Right+gap; break;
            }
            candidate=new Rectangle(x,y,w,h);
            if(work.Contains(candidate)) return candidate;
        }
        candidate.X=Math.Max(work.Left,Math.Min(work.Right-w,candidate.X));
        candidate.Y=Math.Max(work.Top,Math.Min(work.Bottom-h,candidate.Y));
        return candidate;
    }

    internal static Size Measure(string title)
    {
        Size size=TextRenderer.MeasureText(title,SystemFonts.MenuFont,Size.Empty,
            TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        return new Size(Math.Min(360,size.Width+22),Math.Max(25,size.Height+10));
    }

    internal static void PaintLabel(Graphics g, Rectangle rect, string title)
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        var bounds=new RectangleF(rect.X+.5f,rect.Y+.5f,rect.Width-1,rect.Height-1);
        using (var shape=RingArt.Tile(bounds,6))
        using (var fill=new SolidBrush(Color.FromArgb(32,32,32)))
        using (var edge=new Pen(Color.FromArgb(65,65,65)))
        using (var format=new StringFormat { Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,
            Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap })
        {
            g.FillPath(fill,shape);
            g.DrawPath(edge,shape);
            g.DrawString(title,SystemFonts.MenuFont,Brushes.White,RectangleF.Inflate(bounds,-7,0),format);
        }
    }

    internal void Display(Form owner, Rectangle icon, Point hub, Rectangle work, string title)
    {
        var rect=Place(icon,hub,work,Measure(title));
        surface.Ensure(rect.Size);
        surface.Graphics.Clear(Color.Transparent);
        PaintLabel(surface.Graphics,new Rectangle(Point.Empty,rect.Size),title);
        Bounds=rect;
        if (!Visible) Show(owner);
        surface.Present(Handle,rect.Location);
        // Match the owner's stacking band without activating or raising the hub.
        const uint keepSizePositionFocusAndOwnerOrder=0x0001 | 0x0002 | 0x0010 | 0x0200;
        SetWindowPos(Handle,new IntPtr(owner.TopMost ? -1 : -2),0,0,0,0,keepSizePositionFocusAndOwnerOrder);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) surface.Dispose();
        base.Dispose(disposing);
    }
}
