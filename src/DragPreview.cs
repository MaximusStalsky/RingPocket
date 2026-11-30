using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// A drag-only surface. Windows moves its cached pixels without repainting the icon.
internal sealed class DragPreview : NativeWindow, IDisposable
{
    const int Layered = 0x80000, Transparent = 0x20, ToolWindow = 0x80, NoActivate = 0x08000000;
    const uint NoResize = 1, KeepFocus = 0x10, Show = 0x40;
    readonly LayeredSurface surface = new LayeredSurface();
    readonly Size size;
    Point lastPosition;
    bool visible;

    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window,int command);

    internal DragPreview(Bitmap icon, Point pointer)
    {
        size = icon.Size;
        lastPosition = PositionNear(pointer);
        try {
            CreateHandle(new CreateParams {
                Style = unchecked((int)0x80000000), // WS_POPUP
                ExStyle = Layered | Transparent | ToolWindow | NoActivate,
                X = lastPosition.X, Y = lastPosition.Y, Width = size.Width, Height = size.Height
            });
            surface.Ensure(size);
            surface.Graphics.Clear(Color.Transparent);
            surface.Graphics.DrawImageUnscaled(icon,0,0);
            surface.Present(Handle,lastPosition,200);
        } catch { Dispose(); throw; }
    }

    Point PositionNear(Point pointer)
    {
        const int offset = 8;
        var bounds = Screen.FromPoint(pointer).Bounds;
        int x = pointer.X + offset, y = pointer.Y + offset;
        if (x + size.Width > bounds.Right) x = pointer.X - offset - size.Width;
        if (y + size.Height > bounds.Bottom) y = pointer.Y - offset - size.Height;
        return new Point(x,y);
    }

    internal void Follow(Point pointer)
    {
        var position = PositionNear(pointer);
        if (visible && position == lastPosition) return;
        SetWindowPos(Handle,new IntPtr(-1),position.X,position.Y,0,0,NoResize | KeepFocus | Show);
        lastPosition = position;
        visible = true;
    }

    internal void Hide()
    {
        if (visible) ShowWindow(Handle,0);
        visible = false;
    }

    public void Dispose()
    {
        if (Handle != IntPtr.Zero) DestroyHandle();
        surface.Dispose();
    }
}
