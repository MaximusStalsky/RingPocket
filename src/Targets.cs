using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Reflection;

internal static class Targets {
 [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)] struct Info { public IntPtr icon; public int index; public uint attributes; [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string name; [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)] public string type; }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string path,uint attrs,out Info info,uint size,uint flags);
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
 delegate bool Visitor(IntPtr h,IntPtr p);
 [DllImport("user32.dll")] static extern bool EnumWindows(Visitor cb,IntPtr p);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int cmd);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,uint flag);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowTextLength(IntPtr h);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int size);
 [DllImport("shell32.dll", CharSet=CharSet.Unicode)] static extern int SHDefExtractIcon(string file, int index, uint flags, out IntPtr large, IntPtr small, uint size);
 [DllImport("shell32.dll", EntryPoint="#727")] static extern int SHGetImageList(int list, ref Guid iid, out IImageList imageList);
 [ComImport, Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IImageList {
  void Add(); void ReplaceIcon(); void SetOverlayImage(); void Replace(); void AddMasked(); void Draw(); void Remove();
  [PreserveSig] int GetIcon(int index, int flags, out IntPtr icon);
 }
 static Bitmap IconBitmap(IntPtr handle,int size) {
  if(handle==IntPtr.Zero)return null;
  try {
   using(Bitmap source=Icon.FromHandle(handle).ToBitmap()) return OrbitArtwork.Fit(source,size);
  } finally { DestroyIcon(handle); }
 }
 static Bitmap Extract(string file,int index,int size) {
  if(String.IsNullOrWhiteSpace(file))return null;
  file=Environment.ExpandEnvironmentVariables(file.Trim().Trim('"'));
  uint pixels=(uint)(size<=16?16:size<=32?32:size<=48?48:size<=64?64:256);
  IntPtr icon;
  try { if(SHDefExtractIcon(file,index,0,out icon,IntPtr.Zero,pixels)==0 && icon!=IntPtr.Zero) return IconBitmap(icon,size); }
  catch(EntryPointNotFoundException) { }
  return null;
 }
 static Bitmap ShellIcon(string path,int size) {
  Info info; IImageList list=null;
  try {
   // System image lists provide original icons without shortcut overlays.
   if(SHGetFileInfo(path,0,out info,(uint)Marshal.SizeOf(typeof(Info)),0x4000)!=IntPtr.Zero) {
    Guid iid=typeof(IImageList).GUID; int kind=size>48?4:(size>16?2:1);
    if(SHGetImageList(kind,ref iid,out list)==0 && list!=null) { IntPtr icon; if(list.GetIcon(info.index,1,out icon)==0 && icon!=IntPtr.Zero)return IconBitmap(icon,size); }
   }
  } catch {} finally { if(list!=null && Marshal.IsComObject(list))Marshal.ReleaseComObject(list); }
  try { if(SHGetFileInfo(path,0,out info,(uint)Marshal.SizeOf(typeof(Info)),0x100 | (size<=16?1u:0u))!=IntPtr.Zero && info.icon!=IntPtr.Zero)return IconBitmap(info.icon,size); } catch {} return null;
 }
 internal static Bitmap LoadIcon(string path,int size) {
  size=Math.Max(1,Math.Min(size,512));
  try {
   if(!String.IsNullOrWhiteSpace(path)) {
    path=Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
    if(File.Exists(path)||Directory.Exists(path)) {
     string ext=Path.GetExtension(path); Bitmap bmp;
     if(String.Equals(ext,".lnk",StringComparison.OrdinalIgnoreCase)) {
      object shell=null,link=null;
      try {
       Type t=Type.GetTypeFromProgID("WScript.Shell"); if(t!=null) {
        shell=Activator.CreateInstance(t); link=t.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{path}); Type lt=link.GetType();
        string location=(string)lt.InvokeMember("IconLocation",BindingFlags.GetProperty,null,link,null);
        if(!String.IsNullOrWhiteSpace(location)) {
         int comma=location.LastIndexOf(','); int index=0; string file=location;
         if(comma>=0 && Int32.TryParse(location.Substring(comma+1).Trim(),out index))file=location.Substring(0,comma);
         bmp=Extract(file,index,size); if(bmp!=null)return bmp;
        }
        string target=(string)lt.InvokeMember("TargetPath",BindingFlags.GetProperty,null,link,null);
        target=Environment.ExpandEnvironmentVariables(target ?? "");
        if(File.Exists(target)||Directory.Exists(target)) { bmp=ShellIcon(target,size); if(bmp!=null)return bmp; }
       }
      } catch {} finally { if(link!=null && Marshal.IsComObject(link))Marshal.FinalReleaseComObject(link); if(shell!=null && Marshal.IsComObject(shell))Marshal.FinalReleaseComObject(shell); }
     }
     bmp=ShellIcon(path,size); if(bmp!=null)return bmp;
    }
   }
  } catch {} return Symbols.Render("folder-preset",null,size);
 }
 static string FocusTarget(string path) {
  if(String.Equals(Path.GetExtension(path),".exe",StringComparison.OrdinalIgnoreCase)) return path;
  if(!String.Equals(Path.GetExtension(path),".lnk",StringComparison.OrdinalIgnoreCase)) return null;
  object shell=null, link=null;
  try { Type t=Type.GetTypeFromProgID("WScript.Shell"); if(t==null)return null; shell=Activator.CreateInstance(t); link=t.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{path}); Type lt=link.GetType(); string target=(string)lt.InvokeMember("TargetPath",BindingFlags.GetProperty,null,link,null); string args=(string)lt.InvokeMember("Arguments",BindingFlags.GetProperty,null,link,null); string name=Path.GetFileName(target); if(String.IsNullOrWhiteSpace(args) && (String.Equals(name,"vivaldi.exe",StringComparison.OrdinalIgnoreCase)||String.Equals(name,"throne.exe",StringComparison.OrdinalIgnoreCase)))return target; }
  catch {} finally { if(link!=null && Marshal.IsComObject(link))Marshal.FinalReleaseComObject(link); if(shell!=null && Marshal.IsComObject(shell))Marshal.FinalReleaseComObject(shell); } return null;
 }
 static IntPtr FindWindow(string path) {
  string expected; try { expected=Path.GetFullPath(path); } catch { return IntPtr.Zero; }
  var ids=new System.Collections.Generic.HashSet<int>();
  foreach(Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(expected))) using(p) { try { if(String.Equals(Path.GetFullPath(p.MainModule.FileName),expected,StringComparison.OrdinalIgnoreCase))ids.Add(p.Id); } catch {} }
  IntPtr found=IntPtr.Zero;
  EnumWindows(delegate(IntPtr h,IntPtr unused) { int pid,cloaked; GetWindowThreadProcessId(h,out pid); if(!ids.Contains(pid)||!IsWindowVisible(h)||GetWindow(h,4)!=IntPtr.Zero||GetWindowTextLength(h)==0)return true; try { if(DwmGetWindowAttribute(h,14,out cloaked,4)==0 && cloaked!=0)return true; } catch {} found=h; return false; },IntPtr.Zero); return found;
 }
 internal static void Open(string path) {
  if(String.IsNullOrWhiteSpace(path))throw new ArgumentException(UiText.Get("EmptyPath")); path=Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
  if(!File.Exists(path)&&!Directory.Exists(path))throw new FileNotFoundException(UiText.Get("TargetNotFound"),path);
  string target=FocusTarget(path); if(target!=null) { IntPtr h=FindWindow(target); if(h!=IntPtr.Zero) { if(IsIconic(h))ShowWindowAsync(h,9); if(!SetForegroundWindow(h))throw new InvalidOperationException(UiText.Get("ActivationFailed")); return; } }
  var start=new ProcessStartInfo(path){UseShellExecute=true}; string dir=Directory.Exists(path)?path:Path.GetDirectoryName(Path.GetFullPath(path)); if(!String.IsNullOrEmpty(dir))start.WorkingDirectory=dir; Process proc=Process.Start(start); if(proc!=null)proc.Dispose();
 }
}
