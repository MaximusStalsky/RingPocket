using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Microsoft.Win32;

internal static class OrbitArtwork
{
    internal const int Padding = 2;
    // Explorer stores its current desktop view size here. Read once per process.
    internal static readonly int DesktopSize = ReadSize();

    internal static int ReadSize()
    {
        const string key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\Shell\Bags\1\Desktop";
        object configured = Registry.GetValue(key, "IconSize", 48);
        int pixels = configured is int ? (int)configured : 48;
        return pixels >= 16 && pixels <= 256 ? pixels : 48;
    }

    // Shell icons can contain asymmetric transparent padding. Measure alpha only on a cache miss.
    internal static Bitmap Fit(Bitmap image, int size)
    {
        Rectangle canvas = new Rectangle(0, 0, image.Width, image.Height);
        var data = image.LockBits(canvas, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int left=image.Width, top=image.Height, right=-1, bottom=-1;
        try
        {
            var row = new byte[image.Width * 4];
            for (int y=0; y<image.Height; y++)
            {
                Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, row.Length);
                for (int x=0; x<image.Width; x++)
                {
                    if (row[x*4+3] < 8) continue;
                    left=Math.Min(left,x); top=Math.Min(top,y);
                    right=Math.Max(right,x); bottom=Math.Max(bottom,y);
                }
            }
        }
        finally { image.UnlockBits(data); }
        var result = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        if (right < left) return result;
        var source = Rectangle.FromLTRB(left,top,right+1,bottom+1);
        float scale = Math.Min((float)size/source.Width, (float)size/source.Height);
        int w = Math.Max(1,(int)Math.Round(source.Width*scale));
        int h = Math.Max(1,(int)Math.Round(source.Height*scale));
        using (var g = Graphics.FromImage(result))
        using (var attributes = new ImageAttributes())
        {
            if (canvas == source && image.Size == result.Size)
            {
                g.DrawImageUnscaled(image, 0, 0);
                return result;
            }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            attributes.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(image, new Rectangle((size-w)/2,(size-h)/2,w,h),
                        source.X,source.Y,source.Width,source.Height,GraphicsUnit.Pixel,attributes);
        }
        return result;
    }


}
