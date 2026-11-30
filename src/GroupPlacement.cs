using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

internal static class GroupPlacement
{
    internal static Screen LegacyScreen()
    {
        var primary=Screen.PrimaryScreen;
        return Screen.AllScreens.Where(s=>!s.Primary && s.Bounds.Left<primary.Bounds.Left &&
                                  s.Bounds.Width>s.Bounds.Height).OrderBy(s=>s.Bounds.Left).FirstOrDefault() ?? primary;
    }
    internal static Screen Resolve(Group group)
    {
        return Screen.AllScreens.FirstOrDefault(s=>string.Equals(s.DeviceName,group.Display,StringComparison.OrdinalIgnoreCase))
               ?? Screen.PrimaryScreen;
    }
    internal static Point Clamp(Point center,Rectangle work)
    {
        return new Point(Math.Max(work.Left+Fan.Hub,Math.Min(work.Right-Fan.Hub,center.X)),
                         Math.Max(work.Top+Fan.Hub,Math.Min(work.Bottom-Fan.Hub,center.Y)));
    }
    internal static Point DragCenter(Point pointer,Point pointerStart,Point centerStart,Rectangle work)
    {
        return Clamp(new Point(pointer.X+(centerStart.X-pointerStart.X),pointer.Y+(centerStart.Y-pointerStart.Y)),work);
    }
    internal static void SavePosition(Group group,Screen screen,Point center)
    {
        group.Display=screen.DeviceName;
        group.X=center.X-screen.WorkingArea.Left;
        group.Y=center.Y-screen.WorkingArea.Top;
    }
}
