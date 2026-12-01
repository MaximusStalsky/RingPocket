using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace RingPocketShell
{
 [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x,y; public POINT(int a,int b){x=a;y=b;} }
 [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IServiceProvider { void QueryService(ref Guid service, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object result); }
 [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellBrowser {
 void GetWindow(out IntPtr h); void ContextSensitiveHelp(bool enter); void InsertMenusSB(); void SetMenuSB(); void RemoveMenusSB(); void SetStatusTextSB(); void EnableModelessSB(); void TranslateAcceleratorSB(); void BrowseObject(); void GetViewStateStream(); void GetControlWindow(); void SendControlMsg(); void QueryActiveShellView([MarshalAs(UnmanagedType.Interface)] out IShellView view); }
 [ComImport, Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellView { void GetWindow(out IntPtr h); }
 [ComImport, Guid("CDE725B0-CCC9-4519-917E-325D72FAB4CE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IFolderView {
 void GetCurrentViewMode(out uint mode); void SetCurrentViewMode(uint mode); void GetFolder(ref Guid iid, out IntPtr folder); void Item(int index, out IntPtr pidl); void ItemCount(uint flags, out int count); void Items(uint flags, ref Guid iid, out IntPtr items); void GetSelectionMarkedItem(out int index); void GetFocusedItem(out int index); void GetItemPosition(IntPtr pidl, out POINT p); void GetSpacing(out POINT p); void GetDefaultSpacing(out POINT p); [PreserveSig] int GetAutoArrange(); void SelectItem(int index, uint flags); void SelectAndPositionItems(uint count, [MarshalAs(UnmanagedType.LPArray, SizeParamIndex=0)] IntPtr[] pidls, [MarshalAs(UnmanagedType.LPArray, SizeParamIndex=0)] POINT[] points, uint flags);
 }
 [ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
 interface IShellWindows {
  void GetCount(); void Item(); void NewEnum(); void Register(); void RegisterPending(); void Revoke(); void OnNavigate(); void OnActivated();
  [return: MarshalAs(UnmanagedType.IDispatch)] object FindWindowSW(ref object location, ref object root, int windowClass, out int hwnd, int options);
 }

 internal sealed class DesktopView : IDisposable
 {
    object desktop, browser;
    IShellView view;
    IFolderView folder;
    IntPtr root;
    IntPtr viewWindow;
    POINT origin, spacing;

    [DllImport("shell32.dll")] static extern int SHGetSpecialFolderLocation(IntPtr owner, int folder, out IntPtr pidl);
    [DllImport("shell32.dll")] static extern IntPtr ILCombine(IntPtr parent, IntPtr child);
    [DllImport("shell32.dll")] static extern int SHGetNameFromIDList(IntPtr pidl, uint format, out IntPtr name);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window, ref POINT point);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr window);

    static object DesktopWindow()
    {
        var windows=(IShellWindows)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
        try {
            object location=0, rootLocation=null; int unused;
            var window=windows.FindWindowSW(ref location,ref rootLocation,8,out unused,1);
            if(window==null) throw new IOException(UiText.Get("NoDesktopView"));
            return window;
        } finally { Marshal.ReleaseComObject(windows); }
    }

    internal static void LaunchRingPocket(string arguments)
    {
        // Use the automation object owned by the interactive desktop's Explorer process.
        dynamic window=DesktopWindow();
        try {
            dynamic document=window.Document;
            try {
                dynamic shell=document.Application;
                try { shell.ShellExecute(Application.ExecutablePath,arguments,Environment.CurrentDirectory,"open",1); }
                finally { Marshal.ReleaseComObject(shell); }
            } finally { Marshal.ReleaseComObject(document); }
        } finally { Marshal.ReleaseComObject(window); }
    }

    internal DesktopView()
    {
        try {
            desktop=DesktopWindow();
            Guid service=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"), iid=typeof(IShellBrowser).GUID;
            ((IServiceProvider)desktop).QueryService(ref service,ref iid,out browser);
            ((IShellBrowser)browser).QueryActiveShellView(out view);
            folder=(IFolderView)view;
            view.GetWindow(out viewWindow);
            if(!ClientToScreen(viewWindow,ref origin)) throw new IOException(UiText.Get("NoDesktopCoordinates"));
            folder.GetSpacing(out spacing);
            if(spacing.x<=0 || spacing.y<=0) throw new IOException(UiText.Get("NoDesktopGrid"));
            Marshal.ThrowExceptionForHR(SHGetSpecialFolderLocation(IntPtr.Zero,0,out root));
        } catch { Dispose(); throw; }
    }

    string ItemPath(IntPtr child)
    {
        IntPtr full=ILCombine(root,child), name=IntPtr.Zero;
        try {
            if(full==IntPtr.Zero || SHGetNameFromIDList(full,0x80058000,out name)!=0) return null;
            return Marshal.PtrToStringUni(name);
        } finally { Marshal.FreeCoTaskMem(name); Marshal.FreeCoTaskMem(full); }
    }

    IntPtr Find(string path,List<Point> occupied)
    {
        int count; folder.ItemCount(2,out count);
        IntPtr found=IntPtr.Zero;
        try {
            for(int i=0;i<count;i++){
                IntPtr item;
                try { folder.Item(i,out item); }
                catch(COMException ex) {
                    // Explorer can remove an item between ItemCount and Item.
                    if(ex.ErrorCode==unchecked((int)0x8000000B) || ex.ErrorCode==unchecked((int)0x80070057)) break;
                    throw;
                }
                if(item==IntPtr.Zero) continue;
                try {
                    if(found==IntPtr.Zero && string.Equals(ItemPath(item),path,StringComparison.OrdinalIgnoreCase)){
                        found=item; item=IntPtr.Zero;
                        if(occupied==null) break;
                    } else if(occupied!=null) occupied.Add(ReadPosition(item));
                } finally { Marshal.FreeCoTaskMem(item); }
            }
            return found;
        } catch { Marshal.FreeCoTaskMem(found); throw; }
    }

    Point ReadPosition(IntPtr item)
    {
        POINT p; folder.GetItemPosition(item,out p);
        return new Point(p.x+origin.x,p.y+origin.y);
    }

    internal Point? Position(string path)
    {
        IntPtr item=Find(path,null);
        if(item==IntPtr.Zero) return null;
        try { return ReadPosition(item); } finally { Marshal.FreeCoTaskMem(item); }
    }

    internal DesktopGrid ReadGrid()
    {
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        int count;
        folder.ItemCount(2, out count);
        var points = new List<Point>();
        for (int i = 0; i < count; i++)
        {
            if ((i % 16) == 0 && elapsed.ElapsedMilliseconds > 750) return null;
            IntPtr item;
            folder.Item(i, out item);
            if (item == IntPtr.Zero) continue;
            try { points.Add(ReadPosition(item)); }
            finally { Marshal.FreeCoTaskMem(item); }
        }
        // Explorer's desktop image is drawn below the reported item origin.
        // At 96 DPI the 43px image in the reference desktop starts five pixels lower.
        int inset = (int)Math.Round(5 * GetDpiForWindow(viewWindow) / 96.0);
        return new DesktopGrid(new Size(spacing.x, spacing.y), OrbitArtwork.ReadSize(), inset, points,
                               Screen.AllScreens.Select(s => s.WorkingArea).ToArray());
    }

    Point NearestFree(Point pointer,List<Point> occupied)
    {
        var area=Screen.FromPoint(pointer).WorkingArea;
        int cellW=spacing.x, cellH=spacing.y;
        // IFolderView positions refer to the top left of an item, including its label area.
        Point desired=new Point(Math.Max(area.Left,Math.Min(area.Right-cellW,pointer.X-cellW/2)),
                                Math.Max(area.Top,Math.Min(area.Bottom-cellH,pointer.Y-OrbitArtwork.DesktopSize/2)));
        Point best=Point.Empty; double distance=double.MaxValue;
        int cols=area.Width/cellW+1, rows=area.Height/cellH+1;
        for(int dy=-rows;dy<=rows;dy++)
        for(int dx=-cols;dx<=cols;dx++){
            Point candidate=new Point(desired.X+dx*cellW,desired.Y+dy*cellH);
            if(!area.Contains(new Rectangle(candidate,new Size(cellW,cellH)))) continue;
            double d=(double)dx*dx*cellW*cellW+(double)dy*dy*cellH*cellH;
            if(d>=distance) continue;
            if(occupied.Exists(p=>Math.Abs(candidate.X-p.X)<cellW*.55 && Math.Abs(candidate.Y-p.Y)<cellH*.55)) continue;
            best=candidate; distance=d;
            if(d==0) return best;
        }
        if(distance==double.MaxValue) throw new IOException(UiText.Get("NoFreeCell"));
        return best;
    }

    internal void Place(string path,Point pointer)
    {
        int arrange=folder.GetAutoArrange();
        Marshal.ThrowExceptionForHR(arrange);
        if(arrange==0) throw new IOException(UiText.Get("AutoArrange"));
        var occupied=new List<Point>();
        IntPtr item=IntPtr.Zero;
        for(int attempt=0;attempt<24;attempt++){
            occupied.Clear(); item=Find(path,occupied);
            if(item!=IntPtr.Zero) break;
            Thread.Sleep(35);
        }
        if(item==IntPtr.Zero) throw new IOException(UiText.Get("ItemNotVisible"));
        try {
            var desired=NearestFree(pointer,occupied);
            folder.SelectAndPositionItems(1,new[]{item},new[]{new POINT(desired.X-origin.x,desired.Y-origin.y)},0x80);
            var actual=ReadPosition(item);
            var area=Screen.FromPoint(pointer).WorkingArea;
            if(!area.Contains(actual) || Math.Abs(actual.X-desired.X)>spacing.x || Math.Abs(actual.Y-desired.Y)>spacing.y)
                throw new IOException(UiText.Get("PositionNotConfirmed"));
        } finally { Marshal.FreeCoTaskMem(item); }
    }

    public void Dispose()
    {
        Marshal.FreeCoTaskMem(root); root=IntPtr.Zero;
        folder=null;
        if(view!=null) Marshal.ReleaseComObject(view);
        if(browser!=null) Marshal.ReleaseComObject(browser);
        if(desktop!=null) Marshal.ReleaseComObject(desktop);
    }
 }
}
