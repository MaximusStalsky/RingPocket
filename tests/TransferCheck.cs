using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// Compile standalone as /target:winexe, run with the release executable and an empty scratch folder.
static class TransferCheck
{
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly string desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    static string root, name;
    static readonly List<string> created=new List<string>();
    static object Call(object o,string method,params object[] args) {return o.GetType().GetMethod(method,Instance).Invoke(o,args);}
    static object Field(object o,string field) {return o.GetType().GetField(field,Instance).GetValue(o);}
    static object New(Type type,params object[] args) {return Activator.CreateInstance(type,Instance,null,args,null);}
    static object StaticCall(Assembly app,string type,string method,params object[] args)
    {return app.GetType(type).GetMethod(method,Static).Invoke(null,args);}
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left,Top,Right,Bottom; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out Rect r);

    static void Check(bool ok,string msg) { if(!ok) throw new Exception(msg); File.AppendAllText(Path.Combine(root,"report.txt"),msg+Environment.NewLine); }
    static string Link()
    {
        string path=Path.Combine(desktop,name+".lnk"); created.Add(path);
        Type type=Type.GetTypeFromProgID("WScript.Shell");
        dynamic shell=Activator.CreateInstance(type);
        dynamic link=shell.CreateShortcut(path);
        try {
            link.TargetPath=Application.ExecutablePath;
            link.Arguments="--probe " + name;
            link.WorkingDirectory=root;
            link.Save();
        } finally {Marshal.FinalReleaseComObject(link); Marshal.FinalReleaseComObject(shell);}
        return path;
    }
    static void Launched() {
        var marker=Path.Combine(root,name+".ok");
        for (int i=0;i<100 && !File.Exists(marker);i++) Thread.Sleep(50);
        Check(File.Exists(marker),"Target launched with original argument and working directory.");
        File.Delete(marker);
    }
    static void Pump(int ms) {
        var watch=Stopwatch.StartNew();
        do {Application.DoEvents();Thread.Sleep(10);} while(watch.ElapsedMilliseconds<ms);
    }
    [ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem {
        void BindToHandler(IntPtr context,ref Guid handler,ref Guid iid,
            [MarshalAs(UnmanagedType.Interface)] out System.Runtime.InteropServices.ComTypes.IDataObject result);
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
    static extern void SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,out IShellItem item);

    static System.Runtime.InteropServices.ComTypes.IDataObject FileData(string path)
    {
        Guid iid=typeof(IShellItem).GUID;
        IShellItem item; SHCreateItemFromParsingName(path,IntPtr.Zero,ref iid,out item);
        try {
            var handler=new Guid("B8C0BD9F-ED24-455C-83E6-D5390C4FE8C4");
            iid=typeof(System.Runtime.InteropServices.ComTypes.IDataObject).GUID;
            System.Runtime.InteropServices.ComTypes.IDataObject data;
            item.BindToHandler(IntPtr.Zero,ref handler,ref iid,out data);
            return data;
        } finally { Marshal.ReleaseComObject(item); }
    }

    static void Drop(Form window,params string[] files) {
        var native=files.Length==1 ? FileData(files[0]) : null;
        try {
        var data=native!=null ? new DataObject(native) : new DataObject(DataFormats.FileDrop,files);
        var e=new DragEventArgs(data,1,window.Left+25,window.Top+25,DragDropEffects.Copy|DragDropEffects.Move,DragDropEffects.None);
        Call(window,"OnDragEnter",e);
        Check(e.Effect==DragDropEffects.Copy,"Group accepts Explorer FileDrop.");
        Call(window,"OnDragDrop",e);
        Check(e.Effect==DragDropEffects.Copy,"Import was acknowledged.");
        Pump(200);
        } finally { if(native!=null) Marshal.ReleaseComObject(native); }
    }
    static int Run(string[] args)
    {
        root=args[1]; name="RingPocket-Test-"+Guid.NewGuid().ToString("N"); Directory.CreateDirectory(root);
        var app=Assembly.LoadFile(Path.GetFullPath(args[0]));
        string original;
        string profile=Path.Combine(root,"profile");
        var signals=new[]{new Semaphore(0,4),new Semaphore(0,4),new Semaphore(0,4)};
        var bounds=Screen.FromPoint(Cursor.Position).WorkingArea;
        Point hub=new Point(bounds.Left+130,bounds.Top+140);
        object host=New(app.GetType("Host"),profile,false,(Point?)hub,signals,null);
        try {
            var window=Application.OpenForms.Cast<Form>().Single(f=>f.GetType().Name=="GroupWindow");
            original=Link();
            Drop(window,original);
            Check(File.Exists(original),"Default keeps the desktop shortcut.");
            using(var settings=(ToolStripMenuItem)Call(host,"SettingsMenu")) ((ToolStripMenuItem)settings.DropDownItems[0]).PerformClick();
            Drop(window,original);
            Check(!File.Exists(original),"Enabled option retires a duplicate only after it is saved.");
            Call(host,"Exit"); host=null;
            host=New(app.GetType("Host"),profile,false,null,signals,null);
            window=Application.OpenForms.Cast<Form>().Single(f=>f.GetType().Name=="GroupWindow");
            Call(window,"SetExpanded",true); Pump(200);
            Call(window,"SelectItem",0); Launched();
            string other=Path.Combine(desktop,name+".url"); created.Add(other);
            File.WriteAllText(other,"[InternetShortcut]\r\nURL=https://example.invalid/\r\n");
            var doc=Path.Combine(desktop,name+".txt"); created.Add(doc); File.WriteAllText(doc,"document");
            Drop(window,other,doc);
            Check(!File.Exists(other) && File.Exists(doc),"Preference survives restart; .url moves and document stays.");
            string outside=Path.Combine(root,name+"-outside.url"); File.WriteAllText(outside,"[InternetShortcut]\r\nURL=https://example.invalid/outside\r\n");
            Drop(window,outside);
            Check(File.Exists(outside),"Shortcut outside Desktop stays in place.");
            var group=Field(window,"group");
            List<string> items=(List<string>)group.GetType().GetProperty("Items").GetValue(group,null);
            Check(!items.Contains(doc),"New document drops are ignored.");
            string managed=items[0];
            File.WriteAllText(original,"occupied");
            string numbered=Path.Combine(desktop,name+" (2).lnk"); created.Add(numbered);
            Check((bool)Call(host,"RestoreItem",group,0,null),"Return completed.");
            Check(File.ReadAllText(original)=="occupied" && File.Exists(numbered),"Collision preserves existing desktop file.");
            StaticCall(app,"Targets","Open",numbered); Launched();
            Check(!File.Exists(managed),"Last private copy removed after successful return.");

            var fan=Field(window,"fan");
            var icon=(Point)Call(fan,"IconCenter",0);
            Point? target=null;
            foreach (var s in Screen.AllScreens) {
                for (int y=s.WorkingArea.Top+30;y<s.WorkingArea.Bottom && !target.HasValue;y+=60)
                for (int x=s.WorkingArea.Left+30;x<s.WorkingArea.Right && !target.HasValue;x+=60) {
                    var p=new Point(x,y);
                    if (!window.Bounds.Contains(p) && (bool)StaticCall(app,"DesktopShortcuts","IsDesktopSurface",p)) target=p;
                }
            }
            if(target.HasValue){
                Pump(350);
                var end=window.PointToClient(target.Value);
                Call(window,"Down",window,new MouseEventArgs(MouseButtons.Left,1,icon.X,icon.Y,0));
                Call(window,"MoveMouse",window,new MouseEventArgs(MouseButtons.Left,1,end.X,end.Y,0));
                var preview=(NativeWindow)Field(window,"dragPreview"); Rect first;
                Check(preview!=null && IsWindowVisible(preview.Handle) && GetWindowRect(preview.Handle,out first),
                    "Visible native icon preview outside the orbit.");
                GetWindowRect(preview.Handle,out first);
                var next=new Point(end.X+3,end.Y+3); Rect moved;
                Call(window,"MoveMouse",window,new MouseEventArgs(MouseButtons.Left,1,next.X,next.Y,0));
                Check(window.Capture && GetWindowRect(preview.Handle,out moved) &&
                    moved.Left==first.Left+3 && moved.Top==first.Top+3,"Preview follows pointer; group keeps capture.");
                var second=(Point)Call(fan,"IconCenter",1);
                Call(window,"MoveMouse",window,new MouseEventArgs(MouseButtons.Left,1,second.X,second.Y,0));
                Check(!IsWindowVisible(preview.Handle) && Field(window,"reorderPreview")!=null,
                    "Re-entering the orbit hides the preview and enables the usual reorder.");
                Call(window,"MoveMouse",window,new MouseEventArgs(MouseButtons.Left,1,end.X,end.Y,0));
                Call(window,"KeyPressed",window,new KeyEventArgs(Keys.Escape));
                Check(preview.Handle==IntPtr.Zero && Field(window,"dragPreview")==null && !File.Exists(other),
                    "Escape disposes preview and cancels the return.");
                Call(window,"Down",window,new MouseEventArgs(MouseButtons.Left,1,icon.X,icon.Y,0));
                Call(window,"MoveMouse",window,new MouseEventArgs(MouseButtons.Left,1,end.X,end.Y,0));
                preview=(NativeWindow)Field(window,"dragPreview");
                window.Capture=false;
                Check(preview.Handle==IntPtr.Zero && !File.Exists(other),"Capture loss cancels the preview.");
                Call(window,"Down",window,new MouseEventArgs(MouseButtons.Left,1,icon.X,icon.Y,0));
                Call(window,"MoveMouse",window,new MouseEventArgs(MouseButtons.Left,1,end.X,end.Y,0));
                preview=(NativeWindow)Field(window,"dragPreview");
                Check((bool)Call(window,"CanReturnToDesktop",end),"Release point belongs to the Windows desktop.");
                Call(window,"Up",window,new MouseEventArgs(MouseButtons.Left,1,end.X,end.Y,0));
                Check(preview.Handle==IntPtr.Zero && File.Exists(other),"Release disposes preview and restores the shortcut.");
                using(var view=(IDisposable)New(app.GetType("RingPocketShell.DesktopView"))) {
                    var clock=Stopwatch.StartNew();
                    bool placed=false;
                    while(clock.ElapsedMilliseconds<2500 && !placed) {
                        var actual=(Point?)Call(view,"Position",other);
                        placed=actual.HasValue && Screen.FromPoint(actual.Value).DeviceName==Screen.FromPoint(target.Value).DeviceName &&
                            Math.Abs(actual.Value.X-target.Value.X)<180 && Math.Abs(actual.Value.Y-target.Value.Y)<180;
                        if(!placed) Pump(20);
                    }
                    Check(placed,"Restored item occupies the drop area reported by Explorer.");
                }
            } else File.AppendAllText(Path.Combine(root,"report.txt"),"No exposed desktop surface to test drag-release.\r\n");
        } finally { if(host!=null) Call(host,"Exit"); foreach(var s in signals)s.Dispose(); }
        return 0;
    }
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [STAThread] static int Main(string[] args)
    {
        if(args.Length==2 && args[0]=="--probe") {File.WriteAllText(args[1]+".ok","ok");return 0;}
        try {SetProcessDpiAwarenessContext(new IntPtr(-4));Application.EnableVisualStyles();return Run(args);}
        catch(Exception ex){File.AppendAllText(Path.Combine(root,"report.txt"),ex.ToString());return 1;}
        finally {foreach(string path in created) if(File.Exists(path))File.Delete(path);}
    }
}
