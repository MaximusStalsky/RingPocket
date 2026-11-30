using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class UiText
{
    internal static readonly string[] Codes = { "en", "ru", "es", "pt-BR", "de", "zh-CN", "ja" };
    internal static readonly string[] Names = { "English", "Русский", "Español", "Português (Brasil)", "Deutsch", "简体中文", "日本語" };
    static readonly Dictionary<string, Dictionary<string, string>> catalog = Load();
    const string Key = @"Software\RingPocket";
    static string preferenceFile;
    internal static string Current { get; private set; }

    static UiText() { Current = "en"; }

    static Dictionary<string, Dictionary<string, string>> Load()
    {
        using (var stream = typeof(UiText).Assembly.GetManifestResourceStream("RingPocket.Strings.json"))
        using (var reader = new StreamReader(stream, Encoding.UTF8))
            return new JavaScriptSerializer().Deserialize<Dictionary<string, Dictionary<string, string>>>(reader.ReadToEnd());
    }

    internal static void Initialize(string testDirectory)
    {
        preferenceFile = testDirectory == null ? null : Path.Combine(testDirectory, "language.txt");
        string saved = null;
        if (preferenceFile == null) {
            using (var key = Registry.CurrentUser.OpenSubKey(Key))
                if (key != null) saved = key.GetValue("Language") as string;
        } else if (File.Exists(preferenceFile)) saved = File.ReadAllText(preferenceFile).Trim();
        Apply(Codes.FirstOrDefault(c => string.Equals(c, saved, StringComparison.OrdinalIgnoreCase)) ?? "en");
    }

    static void Apply(string code)
    {
        Current = code;
        Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(code);
    }

    internal static void Set(string code)
    {
        if (!catalog.ContainsKey(code)) throw new ArgumentOutOfRangeException("code");
        if (preferenceFile == null) {
            using (var key = Registry.CurrentUser.CreateSubKey(Key))
                key.SetValue("Language", code);
            using (var menu = Registry.CurrentUser.OpenSubKey(@"Software\Classes\DesktopBackground\Shell\OrbitRadialMenu", true))
                if (menu != null && Equals(menu.GetValue("Owner"), "Orbit.DesktopGroups"))
                    menu.SetValue("", catalog[code]["CreateGroup"]);
        } else {
            Directory.CreateDirectory(Path.GetDirectoryName(preferenceFile));
            File.WriteAllText(preferenceFile, code, new UTF8Encoding(false));
        }
        Apply(code);
    }

    internal static string Get(string key) { return catalog[Current][key]; }
    internal static string Format(string key, params object[] args) { return string.Format(Get(key), args); }
    internal static void Alert(string message, string title) { Dialog(message, title, false); }
    internal static bool Confirm(string message) { return Dialog(message, "RingPocket", true) == DialogResult.Yes; }

    static DialogResult Dialog(string message, string title, bool question)
    {
        using (var dialog = new Form { Text = title, FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterScreen, MinimizeBox = false, MaximizeBox = false,
            AutoScaleMode = AutoScaleMode.Dpi, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(16), BackColor = Color.FromArgb(32,32,32), ForeColor = Color.White }) {
            var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
            layout.Controls.Add(new Label { Text = message, UseMnemonic = false, AutoSize = true,
                MaximumSize = new Size(480, 0), Margin = new Padding(0,0,0,16) });
            var actions = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right };
            var accept = new Button { Text = Get(question ? "Yes" : "OK"), AutoSize = true,
                ForeColor = SystemColors.ControlText, UseVisualStyleBackColor = true,
                DialogResult = question ? DialogResult.Yes : DialogResult.OK };
            actions.Controls.Add(accept);
            dialog.AcceptButton = accept;
            if (question) {
                var cancel = new Button { Text = Get("No"), AutoSize = true, ForeColor = SystemColors.ControlText,
                    UseVisualStyleBackColor = true, DialogResult = DialogResult.No };
                actions.Controls.Add(cancel);
                dialog.AcceptButton = cancel;
                dialog.CancelButton = cancel;
            }
            layout.Controls.Add(actions);
            dialog.Controls.Add(layout);
            return dialog.ShowDialog();
        }
    }
}
