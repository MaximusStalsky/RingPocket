using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

internal sealed class Store
{
    internal sealed class Catalog
    {
        public bool MoveDesktopShortcuts { get; set; }
        public bool SnapGroupsToGrid { get; set; }
        public int Version { get; set; }
        public List<Group> Groups { get; set; }
    }

    internal bool MoveDesktopShortcuts { get; set; }
    internal bool SnapGroupsToGrid { get; set; }
    readonly string file;
    internal Store(string directory) { file = Path.Combine(directory, "groups.json"); }
    internal bool Exists { get { return File.Exists(file); } }

    internal List<Group> Read()
    {
        var data = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<Catalog>(File.ReadAllText(file));
        if (data == null || data.Version != 1 || data.Groups == null ||
            data.Groups.Any(g => g == null || string.IsNullOrEmpty(g.Id) || g.Items == null || g.Items.Any(string.IsNullOrEmpty)) ||
            data.Groups.Select(g => g.Id).Distinct().Count() != data.Groups.Count)
            throw new InvalidDataException(UiText.Format("ReadGroupsError", file));
        foreach (var group in data.Groups)
            if (string.IsNullOrWhiteSpace(group.Name)) group.Name=UiText.Get("Group");
        MoveDesktopShortcuts = data.MoveDesktopShortcuts;
        SnapGroupsToGrid = data.SnapGroupsToGrid;
        return data.Groups;
    }

    internal void Write(List<Group> groups)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string staged = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            var catalog = new Catalog { Version = 1, Groups = groups, MoveDesktopShortcuts = MoveDesktopShortcuts, SnapGroupsToGrid = SnapGroupsToGrid };
            string json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(catalog);
            using (var stream = new FileStream(staged, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(json);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (Exists) File.Replace(staged, file, null);
            else File.Move(staged, file);
        }
        finally { if (File.Exists(staged)) File.Delete(staged); }
    }
}
