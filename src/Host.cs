using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class Host : ApplicationContext
{
    readonly Dictionary<string, GroupWindow> windows = new Dictionary<string, GroupWindow>();
    readonly Store store;
    readonly DesktopShortcuts desktop;
    internal Icon AppIcon { get { return appIcon; } }
    readonly ShortcutLibrary links;
    readonly Control dispatcher = new Control();
    readonly NotifyIcon tray;
    readonly Icon appIcon;
    readonly ContextMenuStrip trayMenu = new ContextMenuStrip();
    readonly List<RegisteredWaitHandle> listeners = new List<RegisteredWaitHandle>();
    List<Group> groups;
    bool stopping;
    readonly Dictionary<string, Point> pendingSnaps = new Dictionary<string, Point>();
    bool readingGrid;
    internal bool IsTest { get; private set; }

    internal Host(string directory, bool test, Point? createAt, Semaphore[] signals, string desktopDirectory = null)
    {
        IsTest = test;
        store = new Store(directory);
        links = new ShortcutLibrary(directory);
        desktop = new DesktopShortcuts(desktopDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
        bool existing=store.Exists;
        groups=existing ? store.Read() : new List<Group>();
        if(!existing && test && !createAt.HasValue) groups.Add(FirstGroup());
        var legacy=groups.Where(g=>string.IsNullOrEmpty(g.Display)).ToList();
        if(legacy.Count>0){
            var screen=GroupPlacement.LegacyScreen();
            foreach(var g in legacy) g.Display=screen.DeviceName;
        }
        bool migrated = false;
        foreach (var group in groups.Where(g => string.IsNullOrEmpty(g.MonitorId)))
        {
            group.MonitorId = GroupPlacement.MonitorId(group.Display);
            if (!string.IsNullOrEmpty(group.MonitorId)) migrated = true;
        }
        if(migrated || legacy.Count>0 || (!existing && !createAt.HasValue)) store.Write(groups);
        IntPtr handle = dispatcher.Handle;
        appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Point trayPoint=Point.Empty;
        trayMenu.Opening+=delegate { trayPoint=Cursor.Position; };
        trayMenu.Items.Add(UiText.Get("CreateGroup"), null, delegate { NewGroup(trayPoint); });
        trayMenu.Items.Add(UiText.Get("ShowGroups"), null, delegate { Reveal(); });
        trayMenu.Items.Add(SettingsMenu());
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add(UiText.Get("Exit"), null, delegate { Exit(); });
        DarkMenu.Apply(trayMenu, delegate { return trayPoint; });
        tray = new NotifyIcon { Icon = appIcon, Text = test ? UiText.Get("TestTray") : "RingPocket",
                                ContextMenuStrip = trayMenu, Visible = true };
        tray.DoubleClick += delegate { Reveal(); };
        foreach (var group in groups) Display(group);
        SystemEvents.DisplaySettingsChanged += ScreensChanged;
        Listen(signals[0], NewGroup);
        Listen(signals[1], Reveal);
        Listen(signals[2], Exit);
        if (createAt.HasValue) NewGroup(createAt.Value);
    }

    internal ToolStripMenuItem SettingsMenu()
    {
        var settings = new ToolStripMenuItem(UiText.Get("Settings"));
        var move = new ToolStripMenuItem(UiText.Get("MoveShortcuts"));
        settings.DropDownOpening += delegate { move.Checked = store.MoveDesktopShortcuts; };
        move.Click += delegate {
            bool previous = store.MoveDesktopShortcuts;
            store.MoveDesktopShortcuts = !previous;
            if (!Save(groups)) store.MoveDesktopShortcuts = previous;
            move.Checked = store.MoveDesktopShortcuts;
        };
        settings.DropDownItems.Add(move);
        var language = new ToolStripMenuItem(UiText.Get("Language"));
        for (int i = 0; i < UiText.Codes.Length; i++) {
            string code = UiText.Codes[i];
            var choice = new ToolStripMenuItem(UiText.Names[i]) { Checked = code == UiText.Current, Tag = code };
            choice.Click += delegate {
                try { UiText.Set(code); }
                catch (Exception ex) { UiText.Alert(ex.Message, UiText.Get("Settings")); }
                RefreshTray();
            };
            language.DropDownItems.Add(choice);
        }
        language.DropDownOpening += delegate {
            foreach (ToolStripMenuItem choice in language.DropDownItems) choice.Checked = (string)choice.Tag == UiText.Current;
        };
        settings.DropDownOpening += delegate {
            move.Text = UiText.Get("MoveShortcuts");
            language.Text = UiText.Get("Language");
        };
        settings.DropDownItems.Add(language);
        var snap = new ToolStripMenuItem(UiText.Get("SnapGroups"));
        settings.DropDownOpening += delegate {
            snap.Text = UiText.Get("SnapGroups");
            snap.Checked = store.SnapGroupsToGrid;
        };
        snap.Click += delegate {
            bool previous = store.SnapGroupsToGrid;
            store.SnapGroupsToGrid = !previous;
            if (!Save(groups)) store.SnapGroupsToGrid = previous;
            if (!store.SnapGroupsToGrid) pendingSnaps.Clear();
            snap.Checked = store.SnapGroupsToGrid;
        };
        settings.DropDownItems.Add(snap);
        return settings;
    }

    void RefreshTray()
    {
        trayMenu.Items[0].Text = UiText.Get("CreateGroup");
        trayMenu.Items[1].Text = UiText.Get("ShowGroups");
        trayMenu.Items[2].Text = UiText.Get("Settings");
        trayMenu.Items[4].Text = UiText.Get("Exit");
        if (IsTest) tray.Text = UiText.Get("TestTray");
    }

    Group FirstGroup()
    {
        var screen = Screen.FromPoint(Cursor.Position);
        var area = screen.WorkingArea;
        var group=new Group { Name=UiText.Get("DemoGroup"), Symbol="folder", Display=screen.DeviceName,
                            X=area.Width/2, Y=area.Height-260 };
        group.Items.AddRange(StylePreview.Examples());
        return group;
    }

    void Listen(WaitHandle signal, Action action)
    {
        listeners.Add(ThreadPool.RegisterWaitForSingleObject(signal, delegate {
            if (dispatcher.IsDisposed || !dispatcher.IsHandleCreated) return;
            try { dispatcher.BeginInvoke((Action)delegate { if (!stopping) action(); }); }
            catch (InvalidOperationException) { /* Message loop has exited. */ }
        }, null, Timeout.Infinite, false));
    }

    void Display(Group g)
    {
        var window = new GroupWindow(this, g);
        windows.Add(g.Id, window);
    }

    void ScreensChanged(object sender, EventArgs args)
    {
        if (dispatcher.IsDisposed || !dispatcher.IsHandleCreated) return;
        try { dispatcher.BeginInvoke((Action)delegate {
            if (stopping) return;
            pendingSnaps.Clear();
            GroupPlacement.DisplaysChanged();
            foreach (var window in windows.Values)
            {
                window.Reposition();
            }
        }); }
        catch (InvalidOperationException) { }
    }

    void Reveal()
    {
        if (groups.Count == 0) { NewGroup(); return; }
        foreach (var window in windows.Values) { window.Show(); window.BringToFront(); }
    }

    bool Save(List<Group> next)
    {
        try { store.Write(next); groups = next; return true; }
        catch (Exception ex) { UiText.Alert(ex.Message, UiText.Get("SaveGroupError")); return false; }
    }

    internal bool Commit(Group changed)
    {
        return Commit(changed,false,false);
    }

    bool Commit(Group changed,bool shortcutEdit,bool showLastPage)
    {
        int i = groups.FindIndex(g => g.Id == changed.Id);
        if (i < 0) return false;
        var next = new List<Group>(groups);
        next[i] = changed;
        var previous = groups[i].Items;
        if (!Save(next)) return false;
        links.DiscardUnused(previous, groups);
        if (shortcutEdit) windows[changed.Id].RefreshEditedShortcuts(changed,showLastPage);
        else windows[changed.Id].RefreshGroup(changed);
        return true;
    }

    internal bool RestoreItem(Group group, int index, Point? dropPoint)
    {
        if (index < 0 || index >= group.Items.Count) return false;
        string target;
        try { target=desktop.Restore(group.Items[index]); }
        catch (Exception ex) { UiText.Alert(ex.Message, UiText.Get("RestoreDesktop")); return false; }
        if (dropPoint.HasValue) {
            var point=dropPoint.Value;
            var thread=new Thread(delegate() {
                try { using(var view=new RingPocketShell.DesktopView()) view.Place(target,point); }
                catch(Exception ex) {
                    try { dispatcher.BeginInvoke((Action)delegate {
                        if (!stopping) UiText.Alert(ex.Message, UiText.Get("RestoredDesktop"));
                    }); } catch(InvalidOperationException) { }
                }
            });
            thread.IsBackground=true; thread.SetApartmentState(ApartmentState.STA); thread.Start();
        }
        return RemoveItem(group,index);
    }

    internal bool RemoveItem(Group group,int index)
    {
        if(index<0 || index>=group.Items.Count) return false;
        var changed=group.Copy();
        changed.Items.RemoveAt(index);
        return Commit(changed,DesktopShortcuts.IsShortcut(group.Items[index]),false);
    }

    internal bool AddDropped(Group group, IEnumerable<string> paths,out bool shortcutEdit)
    {
        shortcutEdit=false;
        var changed = group.Copy();
        var seen = new HashSet<string>(changed.Items, StringComparer.OrdinalIgnoreCase);
        var added = new List<string>();
        var originals = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (string input in paths)
            {
                if (string.IsNullOrWhiteSpace(input)) continue;
                string path = Path.GetFullPath(input);
                if (!DesktopShortcuts.IsShortcut(path) || !File.Exists(path)) continue;
                string entry = links.Import(path);
                if (store.MoveDesktopShortcuts && desktop.IsOnDesktop(path) &&
                    !string.Equals(entry,path,StringComparison.OrdinalIgnoreCase)) originals[path]=entry;
                if (seen.Add(entry)) { changed.Items.Add(entry); added.Add(entry); }
            }
            if (added.Count == 0 && originals.Count == 0) return false;
            shortcutEdit = added.All(DesktopShortcuts.IsShortcut);
            if (added.Count > 0 && !Commit(changed, shortcutEdit, true)) return false;
            var referenced = new HashSet<string>(groups.SelectMany(g => g.Items),StringComparer.OrdinalIgnoreCase);
            var errors = new List<string>();
            foreach (var pair in originals)
            {
                if (referenced.Contains(pair.Key) || !referenced.Contains(pair.Value)) continue;
                try { desktop.RetireOriginal(pair.Key, pair.Value); }
                catch (Exception ex) { errors.Add(Path.GetFileName(pair.Key) + " — " + ex.Message); }
            }
            if (errors.Count > 0) UiText.Alert(string.Join(Environment.NewLine,errors),
                UiText.Get("OriginalsRemain"));
            return true;
        }
        catch (Exception ex) { UiText.Alert(ex.Message, UiText.Get("AddToGroup")); return false; }
        finally { links.DiscardUnused(added, groups); }
    }

    internal void NewGroup()
    {
        NewGroup(Cursor.Position);
    }

    internal void NewGroup(Point cursor)
    {
        var screen=Screen.FromPoint(cursor);
        Rectangle area = screen.WorkingArea;
        Point preferred=new Point(cursor.X-area.Left,cursor.Y-area.Top);
        var pos = FreeSpot(area.Size, preferred, groups.Where(g=>GroupPlacement.Resolve(g).DeviceName==screen.DeviceName).ToList());
        int n = 1;
        while (groups.Any(g => g.Name == UiText.Format("NumberedGroup", n))) n++;
        var fresh = new Group { Name = UiText.Format("NumberedGroup", n) };
        GroupPlacement.SavePosition(fresh,screen,new Point(area.Left+pos.X,area.Top+pos.Y));
        var next = new List<Group>(groups) { fresh };
        if (!Save(next)) return;
        Display(fresh);
        RequestSnap(fresh, cursor);
    }

    internal void CancelSnap(string id) { pendingSnaps.Remove(id); }

    internal void RequestSnap(Group group, Point preferred)
    {
        if (!store.SnapGroupsToGrid) return;
        pendingSnaps[group.Id] = preferred;
        if (readingGrid) return;
        readingGrid = true;
        var worker = new Thread(delegate() {
            DesktopGrid grid = null;
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            try { using (var desktopView = new RingPocketShell.DesktopView()) grid = desktopView.ReadGrid(); }
            catch (Exception ex) { System.Diagnostics.Trace.WriteLine(ex); }
            try {
                dispatcher.BeginInvoke((Action)delegate {
                    readingGrid = false;
                    var requests = pendingSnaps.ToArray();
                    pendingSnaps.Clear();
                    // A late Explorer reply should never move a group seconds after the drop.
                    if (stopping || grid == null || elapsed.ElapsedMilliseconds > 750) return;
                    foreach (var request in requests) ApplySnap(grid, request.Key, request.Value);
                });
            } catch (InvalidOperationException) { /* Message loop has exited. */ }
        });
        worker.IsBackground = true;
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }

    void ApplySnap(DesktopGrid grid, string id, Point preferred)
    {
        var group = groups.FirstOrDefault(g => g.Id == id);
        if (group == null) return;
        var screen = GroupPlacement.Resolve(group);
        var area = screen.WorkingArea;
        var others = groups.Where(g => g.Id != id && GroupPlacement.Resolve(g).DeviceName == screen.DeviceName)
                           .Select(g => GroupPlacement.Clamp(new Point(area.Left + g.X, area.Top + g.Y), area));
        Point? snapped = grid.Nearest(area, preferred, others);
        if (!snapped.HasValue || snapped.Value == new Point(area.Left + group.X, area.Top + group.Y)) return;
        var changed = group.Copy();
        GroupPlacement.SavePosition(changed, screen, snapped.Value);
        Commit(changed);
    }

    internal static Point FreeSpot(Size area, Point preferred, List<Group> existing)
    {
        int gap = Fan.Hub * 2 + 8;
        Point best = Point.Empty;
        double distance = double.MaxValue;
        int maxX = area.Width - Fan.Hub - 3, maxY = area.Height - Fan.Hub - 3;
        preferred = new Point(Math.Max(Fan.Hub + 3, Math.Min(maxX, preferred.X)),
                              Math.Max(Fan.Hub + 3, Math.Min(maxY, preferred.Y)));
        if (existing.All(g => Math.Abs((long)g.X - preferred.X) >= gap || Math.Abs((long)g.Y - preferred.Y) >= gap))
            return preferred;
        for (int y = Fan.Hub + 3; y <= maxY; y += gap)
        for (int x = Fan.Hub + 3; x <= maxX; x += gap)
        {
            if (existing.Any(g => Math.Abs((long)g.X - x) < gap && Math.Abs((long)g.Y - y) < gap)) continue;
            double dx = x - preferred.X, dy = y - preferred.Y, d = dx * dx + dy * dy;
            if (d < distance) { distance = d; best = new Point(x, y); }
        }
        return distance < double.MaxValue ? best : preferred;
    }

    internal void Delete(Group group)
    {
        if (!UiText.Confirm(UiText.Format("DeleteConfirm", group.Name))) return;
        if (!Save(groups.Where(g => g.Id != group.Id).ToList())) return;
        links.DiscardUnused(group.Items, groups);
        windows[group.Id].Dispose();
        windows.Remove(group.Id);
    }

    internal void Exit()
    {
        if (stopping) return;
        stopping = true;
        SystemEvents.DisplaySettingsChanged -= ScreensChanged;
        foreach (var registration in listeners) registration.Unregister(null);
        tray.Visible = false;
        tray.Dispose();
        trayMenu.Dispose();
        appIcon.Dispose();
        foreach (var window in windows.Values) window.Dispose();
        dispatcher.Dispose();
        ExitThread();
    }
}
