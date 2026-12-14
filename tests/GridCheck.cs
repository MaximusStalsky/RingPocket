using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using RingPocketShell;

// Exercises real placement handlers on an invisible desktop, reading Explorer's live grid.
// Only the test host's own temporary profile and windows are modified.
static class GridCheck
{
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr dpi);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, uint flags, uint access, IntPtr security);
    [DllImport("user32.dll")] static extern bool SetThreadDesktop(IntPtr desktop);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window, int index);

    static void CheckStacking(GroupWindow window)
    {
        Action<bool,string> verify = (expected, step) => {
            bool topmost = (GetWindowLong(window.Handle, -20) & 8) != 0;
            Check(topmost == expected && window.TopMost == expected, "Unexpected window order at " + step);
        };
        Action<string,object[]> invoke = (name,args) => typeof(GroupWindow).GetMethod(name,Hidden).Invoke(window,args);
        Func<MouseEventArgs> center = () => new MouseEventArgs(MouseButtons.Left,1,window.Width/2,window.Height/2,0);
        verify(false,"startup");
        invoke("Down",new object[]{window,center()});
        verify(true,"hold");
        invoke("Up",new object[]{window,center()});
        verify(false,"release");
        invoke("ToggleEditing",null);
        verify(true,"edit");
        window.Reposition();
        verify(true,"edit after repositioning");
        invoke("DoubleClickMouse",new object[]{window,center()});
        verify(false,"double click");
        invoke("ToggleEditing",null);
        invoke("KeyPressed",new object[]{window,new KeyEventArgs(Keys.Escape)});
        verify(false,"escape");
        invoke("Down",new object[]{window,center()});
        window.Capture=false;
        verify(false,"capture loss");
        Console.WriteLine("Native window order passed for hold, release, edit, double click, Escape and capture loss.");
    }

    static void Check(bool ok, string detail) { if (!ok) throw new Exception(detail); }
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static List<Group> Groups(Host host) { return (List<Group>)typeof(Host).GetField("groups",Hidden).GetValue(host); }
    static void WaitForGrid(Host host)
    {
        var clock = Stopwatch.StartNew();
        var busy = typeof(Host).GetField("readingGrid",Hidden);
        while ((bool)busy.GetValue(host)) {
            Application.DoEvents();
            Thread.Sleep(1);
            Check(clock.ElapsedMilliseconds < 3000, "Explorer did not complete the placement check");
        }
    }

    static void Run(string directory)
    {
        UiText.Initialize(directory);
        var signals = new[]{new Semaphore(0,4),new Semaphore(0,4),new Semaphore(0,4)};
        var host = new Host(directory,false,null,signals,directory);
        try {
            using (var menu = host.SettingsMenu()) {
                var snap = (ToolStripMenuItem)menu.DropDownItems[2];
                var home = Screen.PrimaryScreen.WorkingArea;
                var free = new Point(home.X + 189, home.Y + 155);
                host.NewGroup(free);
                Check(Groups(host)[0].X == 189 && Groups(host)[0].Y == 155,"Free creation");
                var initialWindows = (Dictionary<string,GroupWindow>)typeof(Host).GetField("windows",Hidden).GetValue(host);
                CheckStacking(initialWindows[Groups(host)[0].Id]);
                snap.PerformClick();
                Check(Groups(host)[0].X == 189 && Groups(host)[0].Y == 155,"Enabling moved an existing hub");

                DesktopGrid grid;
                using (var view = new DesktopView()) grid = view.ReadGrid();
                var elapsed = new List<double>();
                var group = Groups(host)[0];
                foreach (var screen in Screen.AllScreens) {
                    var area = screen.WorkingArea;
                    var point = new Point(area.Left+area.Width/2+13, area.Top+area.Height/2+19);
                    var center = grid.Nearest(area,point,new Point[0]).Value;
                    if (center == point) point.Offset(1,1);
                    var clock = Stopwatch.StartNew();
                    host.NewGroup(point);
                    WaitForGrid(host);
                    elapsed.Add(clock.Elapsed.TotalMilliseconds);
                    var created = Groups(host).Last();
                    Check(created.X == center.X-area.Left && created.Y == center.Y-area.Top,"New group missed cell on "+screen.DeviceName);
                    var windows = (Dictionary<string,GroupWindow>)typeof(Host).GetField("windows",Hidden).GetValue(host);
                    var window = windows[group.Id];
                    typeof(GroupWindow).GetField("originalCenter",Hidden).SetValue(window,free);
                    typeof(GroupWindow).GetField("dragOrigin",Hidden).SetValue(window,free);
                    typeof(GroupWindow).GetMethod("FinishMove",Hidden).Invoke(window,new object[]{point});
                    WaitForGrid(host);
                    var moved = Groups(host)[0];
                    var other = grid.Nearest(area,point,new[]{center}).Value;
                    Check(moved.Display == screen.DeviceName && moved.X == other.X-area.Left && moved.Y == other.Y-area.Top,
                        "Ctrl drop must avoid the new group on "+screen.DeviceName);
                }

                var pending = new Point(home.X+465,home.Y+176);
                host.NewGroup(pending);
                snap.PerformClick();
                WaitForGrid(host);
                Check(Groups(host).Last().X == pending.X-home.Left && Groups(host).Last().Y == pending.Y-home.Top,
                      "Late reply moved a group after disabling the setting");
                var testWindows = (Dictionary<string,GroupWindow>)typeof(Host).GetField("windows",Hidden).GetValue(host);
                var last = Groups(host).Last();
                var target = new Point(pending.X+17,pending.Y+33);
                typeof(GroupWindow).GetField("originalCenter",Hidden).SetValue(testWindows[last.Id],pending);
                typeof(GroupWindow).GetField("dragOrigin",Hidden).SetValue(testWindows[last.Id],pending);
                typeof(GroupWindow).GetMethod("FinishMove",Hidden).Invoke(testWindows[last.Id],new object[]{target});
                Check(Groups(host).Last().X == target.X-home.X && Groups(host).Last().Y == target.Y-home.Y,
                      "Free Ctrl drop moved off the pointer");
                Console.WriteLine("Creation and Ctrl release passed on {0} displays. Create-to-settle ms: {1}",
                    elapsed.Count,string.Join(", ",elapsed.Select(n=>n.ToString("F1",System.Globalization.CultureInfo.InvariantCulture))));

                foreach(bool enabled in new[]{false,true}) {
                    if(enabled)snap.PerformClick();
                    using(var process=Process.GetCurrentProcess())
                    using(var timer=new System.Windows.Forms.Timer { Interval=6000 })
                    using(var loop=new ApplicationContext()) {
                        timer.Tick+=delegate {timer.Stop();loop.ExitThread();};
                        var before=process.TotalProcessorTime;
                        timer.Start();
                        Application.Run(loop);
                        Console.WriteLine("Idle ({0}), six seconds: {1:F2} ms CPU",enabled?"on":"off",(process.TotalProcessorTime-before).TotalMilliseconds);
                    }
                }
            }
        } finally { host.Exit(); foreach(var signal in signals) signal.Dispose(); }
    }

    [STAThread] static int Main(string[] args)
    {
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        var desktop=CreateDesktop("RingPocket-Grid-"+Guid.NewGuid().ToString("N"),IntPtr.Zero,IntPtr.Zero,0,0x1ff,IntPtr.Zero);
        if(desktop==IntPtr.Zero)return 1;
        Exception error=null;
        try {
            var thread=new Thread(delegate() {
                try {
                    Check(SetThreadDesktop(desktop),"Could not select the isolated desktop");
                    Run(Path.Combine(args[0],"grid-profile"));
                } catch(Exception ex) {error=ex;}
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();thread.Join();
        } finally { CloseDesktop(desktop); }
        if(error!=null){Console.Error.WriteLine(error);return 1;}
        return 0;
    }
}
