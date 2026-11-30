using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// One reusable top-down BGRA buffer, shared by GDI+ and the window compositor.
internal sealed class LayeredSurface : IDisposable
{
    [StructLayout(LayoutKind.Sequential)] struct Header {
        public int size, width, height; public short planes, bits;
        public int compression, bytes, xppm, yppm, colors, important;
    }
    [StructLayout(LayoutKind.Sequential, Pack=1)] struct Blend { public byte op,flags,alpha,format; }
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll",SetLastError=true)] static extern IntPtr CreateDIBSection(IntPtr dc,ref Header info,uint usage,out IntPtr bits,IntPtr section,uint offset);
    [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr screen,ref Point pos,ref Size size,IntPtr src,ref Point origin,int key,ref Blend blend,uint flags);
    IntPtr dc, dib, original;
    Bitmap image;
    internal Graphics Graphics { get; private set; }

    internal void Ensure(Size size)
    {
        if (image!=null && image.Size==size) return;
        Dispose();
        dc=CreateCompatibleDC(IntPtr.Zero);
        var header=new Header { size=40, width=size.Width, height=-size.Height, planes=1,bits=32 };
        IntPtr pixels;
        dib=CreateDIBSection(dc,ref header,0,out pixels,IntPtr.Zero,0);
        if(dc==IntPtr.Zero || dib==IntPtr.Zero) throw new Win32Exception();
        original=SelectObject(dc,dib);
        image=new Bitmap(size.Width,size.Height,size.Width*4,PixelFormat.Format32bppPArgb,pixels);
        Graphics=System.Drawing.Graphics.FromImage(image);
    }
    internal void Present(IntPtr handle,Point position,byte opacity=255)
    {
        Graphics.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
        var origin=Point.Empty; var size=image.Size; var blend=new Blend {alpha=opacity, format=1};
        if(!UpdateLayeredWindow(handle,IntPtr.Zero,ref position,ref size,dc,ref origin,0,ref blend,2))
            throw new Win32Exception();
    }
    public void Dispose()
    {
        if(Graphics!=null){Graphics.Dispose(); Graphics=null;}
        if(image!=null){image.Dispose(); image=null;}
        if(original!=IntPtr.Zero){SelectObject(dc,original);original=IntPtr.Zero;}
        if(dib!=IntPtr.Zero){DeleteObject(dib);dib=IntPtr.Zero;}
        if(dc!=IntPtr.Zero){DeleteDC(dc);dc=IntPtr.Zero;}
    }
}
