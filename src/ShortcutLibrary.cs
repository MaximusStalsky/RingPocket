using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

internal sealed class ShortcutLibrary
{
    readonly string folder;
    internal ShortcutLibrary(string dataDirectory) { folder = Path.Combine(dataDirectory, "Shortcuts"); }

    internal string Import(string path)
    {
        string extension = Path.GetExtension(path);
        if (!extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase) &&
            !extension.Equals(".url", StringComparison.OrdinalIgnoreCase)) return path;
        byte[] bytes = File.ReadAllBytes(path);
        string digest;
        using (var sha = SHA256.Create())
            digest = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
        string dir = Path.Combine(folder, digest);
        Directory.CreateDirectory(dir);
        string target = Path.Combine(dir, Path.GetFileName(path));
        if (File.Exists(target)) return target;
        string temp = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".tmp");
        try { File.WriteAllBytes(temp, bytes); File.Move(temp, target); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
        return target;
    }

    internal void DiscardUnused(IEnumerable<string> candidates, IEnumerable<Group> groups)
    {
        var kept = new HashSet<string>(groups.SelectMany(g => g.Items), StringComparer.OrdinalIgnoreCase);
        foreach (var path in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (kept.Contains(path)) continue;
            try
            {
                string dir = Path.GetDirectoryName(Path.GetFullPath(path));
                if (!string.Equals(Path.GetDirectoryName(dir), folder, StringComparison.OrdinalIgnoreCase)) continue;
                string hash = Path.GetFileName(dir);
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (hash.Length != 64 || !hash.All(Uri.IsHexDigit) || (ext != ".lnk" && ext != ".url")) continue;
                // Only discard an unmodified private copy that matches its content-addressed directory.
                if (!File.Exists(path)) continue;
                using (var sha = SHA256.Create())
                using (var stream = File.OpenRead(path))
                    if (BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "") != hash) continue;
                File.Delete(path);
                if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
