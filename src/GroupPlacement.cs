using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows.Forms;

internal static class GroupPlacement
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DisplayDevice
    {
        internal int Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string Description;
        internal uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string DeviceId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string Key;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplayDevices(string adapter, uint index, ref DisplayDevice device, uint flags);

    // DISPLAY1, DISPLAY2, etc. can be reassigned during boot. Cache the monitor
    // interface paths only until Windows reports a change in display topology.
    static readonly Dictionary<string,string> monitorIds = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    internal static void DisplaysChanged() { monitorIds.Clear(); }
    internal static string MonitorId(string display)
    {
        if (string.IsNullOrEmpty(display)) return null;
        string id;
        if (monitorIds.TryGetValue(display, out id)) return id;
        var device = new DisplayDevice { Size = Marshal.SizeOf(typeof(DisplayDevice)) };
        const uint getInterfaceName = 1, active = 1;
        for (uint i = 0; EnumDisplayDevices(display, i, ref device, getInterfaceName); i++)
        {
            if ((device.Flags & active) == 0 || string.IsNullOrEmpty(device.DeviceId)) continue;
            monitorIds[display] = device.DeviceId;
            return device.DeviceId;
        }
        return null;
    }

    internal static Screen LegacyScreen()
    {
        var primary=Screen.PrimaryScreen;
        return Screen.AllScreens.Where(s=>!s.Primary && s.Bounds.Left<primary.Bounds.Left &&
                                  s.Bounds.Width>s.Bounds.Height).OrderBy(s=>s.Bounds.Left).FirstOrDefault() ?? primary;
    }
    internal static Screen Resolve(Group group)
    {
        var screens = Screen.AllScreens;
        if (!string.IsNullOrEmpty(group.MonitorId))
        {
            var match = screens.FirstOrDefault(s => string.Equals(MonitorId(s.DeviceName), group.MonitorId, StringComparison.OrdinalIgnoreCase));
            if (match != null) return match;
        }
        return screens.FirstOrDefault(s=>string.Equals(s.DeviceName,group.Display,StringComparison.OrdinalIgnoreCase))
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
        group.MonitorId=MonitorId(screen.DeviceName);
        group.X=center.X-screen.WorkingArea.Left;
        group.Y=center.Y-screen.WorkingArea.Top;
    }
}
