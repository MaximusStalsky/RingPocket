using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

static class LanguageCheck
{
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }

    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr buttons, IntPtr point);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);

    static void CheckCascade(Host host)
    {
        int cases = 0;
        foreach (var screen in Screen.AllScreens) {
            Rectangle work = screen.WorkingArea;
            foreach (int x in new[] { work.Left+25, work.Left+100, work.Left+work.Width/2, work.Right-335, work.Right-200, work.Right-26 })
            foreach (int y in new[] { work.Top+28, work.Top+work.Height/2, work.Bottom-26 })
            using (var menu = new ContextMenuStrip()) {
                var anchor = new Point(x,y);
                menu.Items.Add(UiText.Get("ChangeIcon"));
                var settings = host.SettingsMenu();
                menu.Items.Add(settings);
                menu.Items.Add(UiText.Get("Exit"));
                DarkMenu.Apply(menu, delegate { return anchor; });
                menu.Show(anchor);
                settings.ShowDropDown();
                var language = (ToolStripMenuItem)settings.DropDownItems[1];
                language.ShowDropDown();
                Application.DoEvents();
                if (x == work.Right-200 && y == work.Top+work.Height/2) {
                    var pause = System.Diagnostics.Stopwatch.StartNew();
                    while (pause.ElapsedMilliseconds < 1000) { Application.DoEvents(); Thread.Sleep(10); }
                }
                foreach (var item in new[] { settings, language }) {
                    var parent = item.Owner;
                    var child = item.DropDown;
                    var ownerRow = parent.RectangleToScreen(item.Bounds);
                    Check(child.Visible && work.Contains(parent.Bounds) && work.Contains(child.Bounds),
                        "A menu closed or left its invoking display at " + anchor);
                    Check(parent.Bounds.IntersectsWith(child.Bounds) &&
                        child.Top <= ownerRow.Top + ownerRow.Height/2 && child.Bottom > ownerRow.Top + ownerRow.Height/2,
                        "No direct pointer path from menu row at " + anchor);
                }
                int index = cases++ % UiText.Codes.Length;
                var row = language.DropDownItems[index].Bounds;
                var point = new IntPtr((row.Left + row.Width/2) | ((row.Top + row.Height/2) << 16));
                IntPtr handle = language.DropDown.Handle;
                SendMessage(handle, 0x0200, IntPtr.Zero, point); // WM_MOUSEMOVE
                SendMessage(handle, 0x0201, new IntPtr(1), point); // WM_LBUTTONDOWN
                SendMessage(handle, 0x0202, IntPtr.Zero, point); // WM_LBUTTONUP
                Application.DoEvents();
                Check(UiText.Current == UiText.Codes[index], "Pointer selection failed at " + anchor);
            }
        }
        Console.WriteLine("Menu placement, row contact and pointer selection passed at " + cases + " anchors.");
    }

    [STAThread] static int Main(string[] args)
    {
        try {
            SetProcessDpiAwarenessContext(new IntPtr(-4));
            string dir = Path.Combine(Path.GetFullPath(args[0]), "language-profile");
            Directory.CreateDirectory(dir);
            UiText.Initialize(dir);
            string[] expected = { "en", "ru", "es", "pt-BR", "de", "zh-CN", "ja" };
            Check(UiText.Codes.SequenceEqual(expected), "Language order mismatch.");
            Check(UiText.Current == "en", "Fresh profile must default to English.");
            Dictionary<string, Dictionary<string, string>> catalog;
            using (var stream = typeof(UiText).Assembly.GetManifestResourceStream("RingPocket.Strings.json"))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
                catalog = new JavaScriptSerializer().Deserialize<Dictionary<string, Dictionary<string, string>>>(reader.ReadToEnd());
            Check(catalog.Count == expected.Length && expected.All(catalog.ContainsKey), "Catalog language set mismatch.");
            var keys = new HashSet<string>(catalog["en"].Keys);
            Check(keys.Count > 0, "Empty catalog.");
            foreach (string code in expected) {
                Check(keys.SetEquals(catalog[code].Keys), "Catalog keys mismatch: " + code);
                foreach (var item in catalog[code]) {
                    Check(!String.IsNullOrWhiteSpace(item.Value), "Empty translation: " + code + "/" + item.Key);
                    Check(!item.Value.Contains("??") && !Regex.IsMatch(item.Value, @"\?\{\d+\}\?"), "Possible encoding corruption: " + code + "/" + item.Key);
                }
            }
            var signals = new[] { new Semaphore(0, 4), new Semaphore(0, 4), new Semaphore(0, 4) };
            Host host = null;
            try {
                host = new Host(Path.Combine(dir, "groups"), false, null, signals, dir);
                using (var settings = host.SettingsMenu()) {
                    var language = (ToolStripMenuItem)settings.DropDownItems[1];
                    Check(language.DropDownItems.Count == expected.Length, "Menu language count mismatch.");
                    for (int i = 0; i < expected.Length; i++) {
                        var choice = (ToolStripMenuItem)language.DropDownItems[i];
                        Check((string)choice.Tag == expected[i], "Menu language order mismatch.");
                        choice.PerformClick();
                        Check(UiText.Current == expected[i], "Menu selection did not take effect: " + expected[i]);
                        foreach (string key in keys)
                            Check(UiText.Get(key) == catalog[expected[i]][key], "Incorrect translation: " + expected[i] + "/" + key);
                        Check(File.ReadAllText(Path.Combine(dir, "language.txt")) == expected[i], "Language preference not saved.");
                    }
                }
                UiText.Initialize(dir);
                Check(UiText.Current == "ja", "Language preference not restored.");
                CheckCascade(host);
            } finally {
                if (host != null) typeof(Host).GetMethod("Exit", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(host, null);
                foreach (var signal in signals) signal.Dispose();
            }
            Console.WriteLine("Language catalog, menu switching, order and persistence passed.");
            return 0;
        } catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
