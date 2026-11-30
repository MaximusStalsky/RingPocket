using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;

internal sealed class DesktopShortcuts
{
    readonly string desktop;
    internal DesktopShortcuts(string desktop) { this.desktop = Path.GetFullPath(desktop); }

    internal static bool IsShortcut(string path)
    {
        string ext = Path.GetExtension(path);
        return string.Equals(ext, ".lnk", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(ext, ".url", StringComparison.OrdinalIgnoreCase);
    }

    internal bool IsOnDesktop(string path)
    {
        return IsShortcut(path) && string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)),
            desktop, StringComparison.OrdinalIgnoreCase);
    }

    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security,
        uint disposition, uint flags, IntPtr template);
    [StructLayout(LayoutKind.Sequential)]
    struct Disposition { public byte Delete; }
    [DllImport("kernel32.dll", SetLastError=true)]
    static extern bool SetFileInformationByHandle(SafeFileHandle file, int kind, ref Disposition info, uint size);

    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
    static extern void SHChangeNotify(int change,uint flags,string path,IntPtr other);

    internal static void NotifyExplorer(string path,bool created)
    {
        const uint pathW=5, flushNoWait=0x3000;
        SHChangeNotify(created ? 2 : 4, pathW|flushNoWait,path,IntPtr.Zero);
    }

    // Check and remove the very same file. Concurrent writers and renames are excluded.
    internal void RetireOriginal(string source, string saved)
    {
        if (!IsOnDesktop(source) || string.Equals(source,saved,StringComparison.OrdinalIgnoreCase)) return;
        var attributes = File.GetAttributes(source);
        if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new IOException("Исходный ярлык оставлен на рабочем столе: это точка повторной обработки.");
        using (var handle = CreateFile(source, 0x80010000, 1, IntPtr.Zero, 3, 0x00200000, IntPtr.Zero))
        {
            if (handle.IsInvalid) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            using (var input = new FileStream(handle, FileAccess.Read))
            using (var copy = File.OpenRead(saved))
            using (var hash = SHA256.Create())
            {
                if (input.Length != copy.Length || !Equals(Convert.ToBase64String(hash.ComputeHash(input)),
                    Convert.ToBase64String(hash.ComputeHash(copy))))
                    throw new IOException("Ярлык изменился во время добавления и оставлен на рабочем столе.");
                var remove = new Disposition { Delete=1 };
                if (!SetFileInformationByHandle(handle, 4, ref remove, 1))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            }
        }
        NotifyExplorer(source,false);
    }

    internal string Restore(string source)
    {
        if (!IsShortcut(source)) throw new IOException("Вернуть можно ярлык .lnk или .url.");
        string name = Path.GetFileNameWithoutExtension(source), ext = Path.GetExtension(source);
        string staged = Path.Combine(desktop, ".RingPocket-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.Copy(source, staged);
            for (int n=1; ; n++)
            {
                string target = Path.Combine(desktop, (n==1 ? name : name+" ("+n+")") + ext);
                try { File.Move(staged, target); NotifyExplorer(target,true); return target; }
                catch (IOException) { if (!File.Exists(target) && !Directory.Exists(target)) throw; }
            }
        }
        finally { if (File.Exists(staged)) File.Delete(staged); }
    }

    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint kind);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder name, int size);

    static string ClassName(IntPtr window)
    {
        var name = new StringBuilder(128);
        GetClassName(window, name, name.Capacity);
        return name.ToString();
    }

    internal static bool IsDesktopSurface(Point screen)
    {
        IntPtr hit = WindowFromPoint(screen);
        string root = ClassName(GetAncestor(hit, 2));
        if (root != "Progman" && root != "WorkerW") return false;
        string child = ClassName(hit);
        return child == "SysListView32" || child == "SHELLDLL_DefView" || child == root;
    }
}
