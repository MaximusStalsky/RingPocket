using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

static class LanguageCheck
{
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }

    [STAThread] static int Main(string[] args)
    {
        try {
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
            } finally {
                if (host != null) typeof(Host).GetMethod("Exit", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(host, null);
                foreach (var signal in signals) signal.Dispose();
            }
            Console.WriteLine("Language catalog, menu switching, order and persistence passed.");
            return 0;
        } catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
