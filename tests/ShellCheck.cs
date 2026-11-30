using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using RingPocketShell;

static class ShellCheck
{
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr dpi);
    static void Check(bool success,string detail) { if(!success)throw new Exception(detail); Console.WriteLine(detail); }
    static void WaitFor(DesktopView view,string path,bool visible)
    {
        var clock=Stopwatch.StartNew();
        while(view.Position(path).HasValue!=visible) {
            if(clock.ElapsedMilliseconds>4000) throw new TimeoutException("Timed out waiting for Explorer visible="+visible+" exists="+File.Exists(path));
            Thread.Sleep(8);
        }
    }

    [STAThread] static int Main(string[] args)
    {
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        try {
            var desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            var links=new DesktopShortcuts(desktop);
            var root=Path.GetFullPath(args[0]);
            string source=Path.Combine(root,"RP-QA-"+Guid.NewGuid().ToString("N")+".lnk");
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            try {
                dynamic shortcut=shell.CreateShortcut(source);
                try { shortcut.TargetPath=Application.ExecutablePath; shortcut.Save(); }
                finally { Marshal.ReleaseComObject(shortcut); }
            } finally { Marshal.ReleaseComObject(shell); }
            using(var view=new DesktopView()){
                foreach(var screen in Screen.AllScreens) {
                    var r=screen.WorkingArea;
                    var pointer=new Point(r.Left+r.Width/2,r.Top+r.Height/2);
                    var path=links.Restore(source);
                    try {
                        view.Place(path,pointer);
                        Thread.Sleep(160);
                        Point actual=view.Position(path).Value;
                        Check(r.Contains(actual) && Math.Abs(actual.X-pointer.X)<180 && Math.Abs(actual.Y-pointer.Y)<180,
                            screen.DeviceName+" drop "+pointer+" -> Explorer "+actual);
                    } finally {File.Delete(path);DesktopShortcuts.NotifyExplorer(path,false);WaitFor(view,path,false);}
                }
                var pathToRemove=links.Restore(source);
                try {
                    WaitFor(view,pathToRemove,true);
                    links.RetireOriginal(pathToRemove,source);
                    WaitFor(view,pathToRemove,false);
                    Check(!File.Exists(pathToRemove),"Explorer and filesystem both confirm removal.");
                } finally { if(File.Exists(pathToRemove)) File.Delete(pathToRemove); }
            }
            File.Delete(source);
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
