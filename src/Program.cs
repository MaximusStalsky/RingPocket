using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

internal static class Program
{
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    const string desktopLaunch = "--from-desktop-shell";

    static bool HandOffElevatedLaunch(string[] args)
    {
        using (var identity=WindowsIdentity.GetCurrent())
            if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) return false;
        if (args.Contains(desktopLaunch))
            throw new InvalidOperationException("RingPocket снова запущен с правами администратора. Проверьте параметр «Запускать от имени администратора» в свойствах программы.");
        // Preserve the original quoting of paths and arguments when handing off.
        string command=Environment.CommandLine;
        bool quoted=false;
        int i=0;
        for (; i<command.Length; i++) {
            if(command[i]=='"') quoted=!quoted;
            else if(!quoted && char.IsWhiteSpace(command[i])) break;
        }
        RingPocketShell.DesktopView.LaunchRingPocket(desktopLaunch+" "+command.Substring(i).TrimStart());
        return true;
    }

    [STAThread] static int Main(string[] args)
    {
        bool demo = args.Contains("--visual-demo");
        bool verify = args.Contains("--self-test"), test = demo || args.Contains("--test-dir");
        try
        {
            SetProcessDpiAwarenessContext(new IntPtr(-4));
            Point? createAt=args.Contains("--new-group") ? (Point?)Cursor.Position : null;
            if (verify) { Checks.Run(); return 0; }
            int export = Array.IndexOf(args, "--render-styles");
            if (export >= 0) { Application.EnableVisualStyles(); StylePreview.Export(args[export+1]); return 0; }
            if (!args.Contains("--exit") && !args.Contains("--quit-test") && HandOffElevatedLaunch(args)) return 0;
            int option = Array.IndexOf(args, "--test-dir");
            string directory = demo ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Orbit\Demo")
                : test ? Path.GetFullPath(args[option + 1])
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Orbit");
            string prefix;
            using (var sha = SHA256.Create())
                prefix = @"Local\PCHelper.Orbit2." + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(directory.ToUpperInvariant()))).Substring(0, 29);
            bool first;
            using (var create = new Semaphore(0, int.MaxValue, prefix + ".new"))
            using (var reveal = new Semaphore(0, int.MaxValue, prefix + ".show"))
            using (var quit = new Semaphore(0, 1, prefix + ".testquit"))
            using (var mutex = new Mutex(true, prefix, out first))
            {
                bool stop = (test && args.Contains("--quit-test")) || args.Contains("--exit");
                if (!first)
                {
                    if(stop) {
                        try { quit.Release(); } catch(SemaphoreFullException) { }
                        try { if(!mutex.WaitOne(8000)) return 1; }
                        catch(AbandonedMutexException) { }
                        mutex.ReleaseMutex();
                    }
                    else if(createAt.HasValue) {
                        if(!CreationReceiver.Send(prefix,createAt.Value))
                            throw new InvalidOperationException("Не удалось передать команду создания группы запущенной версии.");
                    }
                    else reveal.Release();
                    return 0;
                }
                if (stop) return 0;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var host = new Host(directory, test, createAt, new[] { create, reveal, quit }))
                using (var receiver=new CreationReceiver(prefix,host.NewGroup))
                    Application.Run(host);
            }
            return 0;
        }
        catch (Exception ex)
        {
            if (test || verify) Console.Error.WriteLine(ex);
            else MessageBox.Show(ex.Message, "Круговое меню", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
