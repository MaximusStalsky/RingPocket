using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

internal sealed class GroupWindow : Form
{
    readonly Host host;
    Group group;
    Fan fan;
    Point centerScreen, dragOrigin, originalCenter;
    bool expanded, editing, menuOpen, pressed, moving, releasing;
    int page, hover = -1;
    int reorderFrom = -1;
    Rectangle dragThreshold;
    DragPreview dragPreview;
    Point lastDragPoint;
    bool reordering, acceptsDrop;
    Group reorderPreview;
    readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
    readonly HoverCaption caption = new HoverCaption();
    Bitmap symbol;
    readonly LayeredSurface surface = new LayeredSurface();
    readonly Timer motion = new Timer { Interval = 15 };
    readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
    Bitmap wheel, hubCache;
    int iconGeneration; bool loadingIcons, lastEditing;
    string lastCounter;
    float progress, from, duration;
    bool largeCanvas, painting;
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SystemParametersInfo(uint action, uint param, out int value, uint flags);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr WindowFromPoint(Point point);
    internal static float Ease(float t) { return 1f-(1f-t)*(1f-t)*(1f-t); }

    internal GroupWindow(Host host, Group group)
    {
        this.host = host;
        Icon = host.AppIcon;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = host.IsTest;
        StartPosition = FormStartPosition.Manual;
        motion.Tick += delegate { Advance(); };
        KeyPreview = true;
        AllowDrop = true;
        SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, true);
        MouseDown += Down; MouseMove += MoveMouse; MouseUp += Up; MouseLeave += LeaveMouse;
        MouseDoubleClick += DoubleClickMouse; MouseWheel += Wheel;
        MouseCaptureChanged += CaptureChanged; KeyDown += KeyPressed;
        DragEnter += EnterDrag; DragOver += OverDrag; DragDrop += DropFiles;
        DragLeave += delegate { if (!pressed && !menuOpen && !editing) SetExpanded(false); };
        RefreshGroup(group);
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get { CreateParams cp = base.CreateParams; if (host != null && !host.IsTest) cp.ExStyle |= 0x80; cp.ExStyle |= 0x80000; return cp; }
    }
    int OrbitSize { get { return group.Style=="orbit" ? OrbitArtwork.DesktopSize : 0; } }

    internal void RefreshGroup(Group value)
    {
        EndReorder();
        bool itemsChanged = group==null || (group.Style=="orbit") != (value.Style=="orbit") ||
            !new HashSet<string>(group.Items,StringComparer.OrdinalIgnoreCase).SetEquals(value.Items);
        ClearHover();
        group = value.Copy();
        page = Math.Max(0, Math.Min(page, (Math.Max(1, group.Items.Count) - 1) / Fan.PageSize));
        Text = group.Name; AccessibleName = group.Name;
        if(hubCache!=null){hubCache.Dispose();hubCache=null;}
        if (symbol != null) symbol.Dispose();
        try { symbol = Symbols.Render(group.Symbol, group.CustomIcon, 30); } catch { symbol = null; }
        if(itemsChanged) ClearIcons();
        DropWheel(); if (expanded) LoadPageIcons();
        Reposition();
    }
    // Called only after saving an add/remove of shortcuts. Normal opening and drawing
    // keep the same path as 0.3.0. In-flight Shell results for the old list are discarded.
    internal void RefreshEditedShortcuts(Group value,bool showLastPage)
    {
        EndReorder();
        ClearHover();
        System.Threading.Interlocked.Increment(ref iconGeneration);
        loadingIcons=false;
        group=value.Copy();
        int lastPage=(Math.Max(1,group.Items.Count)-1)/Fan.PageSize;
        page=showLastPage ? lastPage : Math.Min(page,lastPage);
        if(showLastPage) editing=true;
        var visible=new HashSet<string>(group.Items.GetRange(page*Fan.PageSize,PageCount()),StringComparer.OrdinalIgnoreCase);
        var members=new HashSet<string>(group.Items,StringComparer.OrdinalIgnoreCase);
        int pixels=Math.Max(36,OrbitSize);
        int spare=Math.Min(Fan.PageSize,1048576/(pixels*pixels*4));
        foreach(string path in new List<string>(icons.Keys))
        {
            if(visible.Contains(path)) continue;
            if(members.Contains(path) && spare>0){spare--;continue;}
            if(icons[path]!=null) icons[path].Dispose();
            icons.Remove(path);
        }
        DropWheel();
        if(expanded) LoadPageIcons();
        Reposition();
    }

    void ClearIcons()
    {
        System.Threading.Interlocked.Increment(ref iconGeneration);
        loadingIcons=false;
        foreach(Bitmap b in icons.Values) if(b!=null)b.Dispose();
        icons.Clear();
    }
    void LoadPageIcons()
    {
        if(loadingIcons || !IsHandleCreated)return;
        var paths=(reorderPreview??group).Items.GetRange(page*Fan.PageSize,PageCount()).FindAll(p=>!icons.ContainsKey(p));
        if(reorderFrom>=0 && !icons.ContainsKey(group.Items[reorderFrom]) && !paths.Contains(group.Items[reorderFrom]))
            paths.Add(group.Items[reorderFrom]);
        if(paths.Count==0)return;
        loadingIcons=true;
        int generation=iconGeneration;
        IconReader.Request(this,paths.ToArray(),OrbitSize,delegate {return generation!=System.Threading.Volatile.Read(ref iconGeneration);},delegate(Dictionary<string,Bitmap> images){
            if(IsDisposed || generation!=iconGeneration){
                foreach(var b in images.Values) if(b!=null)b.Dispose();
                return;
            }
            loadingIcons=false;
            foreach(var pair in images) icons[pair.Key]=pair.Value;
            if(reordering) UpdateDragPreview(lastDragPoint);
            DropWheel();if(largeCanvas)DrawFrame();
            if (expanded) LoadPageIcons();
        });
    }
    int PageCount() { return Math.Min(Fan.PageSize, Math.Max(0, group.Items.Count - page * Fan.PageSize)); }
    internal void Reposition()
    {
        EndReorder();
        Screen screen = GroupPlacement.Resolve(group);
        ClearHover();
        if (screen == null) { Hide(); return; }
        Rectangle area = screen.WorkingArea;
        if (area.Width <= Fan.Hub * 2 || area.Height <= Fan.Hub * 2) { Hide(); return; }
        centerScreen = GroupPlacement.Clamp(new Point(area.Left+group.X,area.Top+group.Y),area);
        LayoutFan(area);
        if (!Visible)
        {
            Show();
            if (!expanded) SendToBack();
        }
    }
    void LayoutFan(Rectangle area)
    {
        Fan screenFan = new Fan(centerScreen, area, PageCount(), OrbitSize);
        int radius = largeCanvas ? screenFan.Radius + RingArt.Margin : Fan.Hub + 3;
        Rectangle wanted = new Rectangle(centerScreen.X - radius, centerScreen.Y - radius, radius * 2 + 1, radius * 2 + 1);
        Bounds = Rectangle.Intersect(area, wanted);
        Rectangle localArea = new Rectangle(area.Left - Left, area.Top - Top, area.Width, area.Height);
        var next = new Fan(new Point(centerScreen.X - Left, centerScreen.Y - Top), localArea, PageCount(), OrbitSize);
        if (fan == null || fan.Span != next.Span || fan.Direction != next.Direction || fan.Count != next.Count) DropWheel();
        fan = next;
        DrawFrame();
    }
    void DropWheel()
    {
        if(wheel!=null){wheel.Dispose();wheel=null;}
    }
    void SetExpanded(bool value)
    {
        // A drag hovering over a closed group can preview its contents without
        // pinning it. A successful drop enters edit mode on the same canvas.
        bool raise = value && (editing || (pressed && !moving));
        if (TopMost != raise) TopMost = raise;
        if (expanded == value) return;
        expanded = value;
        if (value) {
            LoadPageIcons();
            largeCanvas = true;
        }
        ClearHover();
        Screen screen=Screen.FromPoint(centerScreen);
        if(screen==null) return;
        from=progress;
        duration=(value?160f:120f)*Math.Abs((value?1f:0f)-from);
        int animate;
        if (!SystemParametersInfo(0x1042,0,out animate,0) || animate==0 || duration<1) duration=0;
        clock.Restart();
        LayoutFan(screen.WorkingArea);
        Advance();
        if(duration>0 && clock.IsRunning) motion.Start();
    }
    void Advance()
    {
        float t=duration<=0?1:Math.Min(1,(float)clock.Elapsed.TotalMilliseconds/duration);
        progress=from+((expanded?1:0)-from)*t;
        if(t>=1){
            motion.Stop();clock.Reset();
            if(!expanded && largeCanvas){
                largeCanvas=false;
                Screen screen=Screen.FromPoint(centerScreen);
                if(screen!=null) LayoutFan(screen.WorkingArea);
                SendToBack();
                var cursor=Cursor.Position;
                if(WindowFromPoint(cursor)==Handle) UpdateClosedCaption(PointToClient(cursor));
                return;
            }
        }
        DrawFrame();
        if (t>=1 && expanded) UpdateCaption();
    }
    void DrawFrame()
    {
        if(fan==null || !IsHandleCreated || IsDisposed || painting || ClientSize.Width<1 || ClientSize.Height<1) return;
        painting=true;
#if ORBIT_BENCH
        long stamp=System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        try {
            surface.Ensure(ClientSize);
            Graphics g=surface.Graphics;
            g.Clear(Color.Transparent);
            if(progress>0){
                if(wheel==null){
                    var images=new Bitmap[fan.Count];
                    for(int i=0;i<images.Length;i++)
                        icons.TryGetValue((reorderPreview??group).Items[page*Fan.PageSize+i],out images[i]);
                    wheel=RingArt.Layer(fan,images,group.Style,hover);
                }
                RingArt.Frame(g,fan.Center,wheel,Ease(progress));
            }
            string counter=expanded && group.Items.Count>Fan.PageSize?(page+1)+"/"+((group.Items.Count+Fan.PageSize-1)/Fan.PageSize):null;
            if(hubCache==null || lastEditing!=editing || lastCounter!=counter){
                if(hubCache!=null)hubCache.Dispose();
                hubCache=new Bitmap(57,57,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using(var brush=Graphics.FromImage(hubCache))RingArt.Hub(brush,new Point(28,28),symbol,editing,counter);
                lastCounter=counter;lastEditing=editing;
            }
            g.DrawImageUnscaled(hubCache,fan.Center.X-28,fan.Center.Y-28);
            surface.Present(Handle,Location);
        } finally {
            painting=false;
#if ORBIT_BENCH
            MotionCheck.Record(stamp);
#endif
        }
    }
    protected override void OnShown(EventArgs e) {base.OnShown(e);DrawFrame();}
    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e) { DrawFrame(); }
    bool InHub(Point p) { int x = p.X - fan.Center.X, y = p.Y - fan.Center.Y; return x * x + y * y <= Fan.Hub * Fan.Hub; }
    void Down(object sender, MouseEventArgs e)
    {
        if (fan == null) return;
        host.CancelSnap(group.Id);
        if (!expanded && caption.Visible) caption.Hide();
        Activate();
        if (e.Button != MouseButtons.Left) return;
        if (!InHub(e.Location))
        {
            int hit=fan.Hit(e.Location);
            if (editing && expanded && progress>=1 && hit>=0)
            {
                reorderFrom=page*Fan.PageSize+hit;
                var size=SystemInformation.DragSize;
                dragThreshold=new Rectangle(e.X-size.Width/2,e.Y-size.Height/2,size.Width,size.Height);
                ClearHover();
                Capture=true;
            }
            return;
        }
        pressed = true;
        if ((ModifierKeys & Keys.Control) != 0) { moving = true; dragOrigin = Cursor.Position; originalCenter = centerScreen; }
        else SetExpanded(true);
        Capture = true;
    }
    void MoveMouse(object sender, MouseEventArgs e)
    {
        if (fan == null) return;
        if (reorderFrom>=0) { PreviewReorder(e.Location); return; }
        if (moving)
        {
            Point now=Cursor.Position;
            Rectangle a=Screen.FromPoint(now).WorkingArea;
            centerScreen=GroupPlacement.DragCenter(now,dragOrigin,originalCenter,a);
            LayoutFan(a); return;
        }
        if (!expanded) { UpdateClosedCaption(e.Location); return; }
        int hit = fan.Hit(e.Location);
        if (menuOpen || hover==hit) return;
        hover=hit;
        DropWheel(); DrawFrame(); UpdateCaption();
    }
    void ClearHover()
    {
        if (caption.Visible) caption.Hide();
        if (hover<0) return;
        hover=-1; DropWheel();
    }
    void PreviewReorder(Point cursor)
    {
        if (!reordering)
        {
            if (dragThreshold.Contains(cursor)) return;
            reordering=true;
        }
        lastDragPoint=cursor;
        UpdateDragPreview(cursor);
        int slot=fan.Hit(cursor);
        Cursor=slot>=0 ? Cursors.SizeAll : CanReturnToDesktop(cursor) ? Cursors.Hand : Cursors.No;
        if (slot==hover) return;
        hover=slot;
        int to=page*Fan.PageSize+slot;
        reorderPreview=slot>=0 && to!=reorderFrom ? group.WithItemMoved(reorderFrom,to) : null;
        LoadPageIcons();
        DropWheel(); DrawFrame();
    }

    void UpdateDragPreview(Point local)
    {
        if (!OutsideWithShortcut(local))
        {
            if (dragPreview!=null) dragPreview.Hide();
            return;
        }
        var pointer=PointToScreen(local);
        if (dragPreview==null)
        {
            Bitmap icon;
            if (!icons.TryGetValue(group.Items[reorderFrom],out icon) || icon==null) return;
            dragPreview=new DragPreview(icon,pointer);
        }
        dragPreview.Follow(pointer);
    }

    bool OutsideWithShortcut(Point local)
    {
        if (reorderFrom < 0 || !DesktopShortcuts.IsShortcut(group.Items[reorderFrom])) return false;
        int dx=local.X-fan.Center.X, dy=local.Y-fan.Center.Y;
        return (long)dx*dx+(long)dy*dy > (long)fan.Radius*fan.Radius;
    }

    bool CanReturnToDesktop(Point local)
    {
        return OutsideWithShortcut(local) && DesktopShortcuts.IsDesktopSurface(PointToScreen(local));
    }

    void EndReorder()
    {
        if (reorderFrom<0) return;
        reorderFrom=-1; reordering=false; reorderPreview=null;
        if (dragPreview!=null) { dragPreview.Dispose(); dragPreview=null; }
        Cursor=Cursors.Default;
        Capture=false;
        ClearHover(); DropWheel();
    }
    void UpdateClosedCaption(Point cursor)
    {
        if (largeCanvas || menuOpen || pressed || moving || MouseButtons!=MouseButtons.None || !InHub(cursor))
        {
            if(caption.Visible) caption.Hide();
            return;
        }
        if(caption.Visible) return;
        var bounds=new Rectangle(centerScreen.X-Fan.Hub,centerScreen.Y-Fan.Hub,Fan.Hub*2,Fan.Hub*2);
        caption.Display(this,bounds,centerScreen,Screen.FromPoint(centerScreen).WorkingArea,group.Name);
    }
    void UpdateCaption()
    {
        if (!Visible || !expanded || progress<1 || moving || menuOpen || reorderFrom>=0 || hover<0 || hover>=fan.Count)
        { if(caption.Visible) caption.Hide(); return; }
        Rectangle icon=RectangleToScreen(RingArt.IconBounds(fan,hover,true));
        string path=group.Items[page*Fan.PageSize+hover];
        caption.Display(this,icon,PointToScreen(fan.Center),Screen.FromRectangle(icon).WorkingArea,HoverCaption.NameFor(path));
    }
    void Up(object sender, MouseEventArgs e)
    {
        if (reorderFrom>=0)
        {
            if (e.Button!=MouseButtons.Left) return;
            PreviewReorder(e.Location);
            var result=reorderPreview;
            int restore = reordering && CanReturnToDesktop(e.Location) ? reorderFrom : -1;
            var dropPoint=PointToScreen(e.Location);
            EndReorder();
            if (restore >= 0) { host.RestoreItem(group,restore,dropPoint); DrawFrame(); return; }
            if (result==null || !host.Commit(result)) DrawFrame();
            return;
        }
        if (e.Button == MouseButtons.Right) { ShowMenu(e.Location); return; }
        if (e.Button != MouseButtons.Left) return;
        if (!pressed)
        {
            // Editing a petal via its context menu must never launch its target.
            return;
        }
        pressed = false; releasing = true; Capture = false; releasing = false;
        if (moving)
        {
            moving=false;
            FinishMove(Cursor.Position);
            return;
        }
        if (!editing) SelectItem(fan.Hit(e.Location));
        if (!editing && !menuOpen) SetExpanded(false);
    }
    void FinishMove(Point pointer)
    {
        if (!expanded) SendToBack();
        var target=Screen.FromPoint(pointer);
        var center=GroupPlacement.DragCenter(pointer,dragOrigin,originalCenter,target.WorkingArea);
        if (center == originalCenter) { Reposition(); return; }
        var copy=group.Copy();
        GroupPlacement.SavePosition(copy,target,center);
        if(!host.Commit(copy)) Reposition();
        else host.RequestSnap(copy, center);
    }

    void SelectItem(int hit)
    {
        if (hit < 0 || hit >= fan.Count) return;
        string target = group.Items[page * Fan.PageSize + hit];
        if (host.IsTest) { AccessibleDescription = target; Text = group.Name + " — " + target; }
        else try { Targets.Open(target); } catch (Exception ex) { UiText.Alert(ex.Message, UiText.Get("OpenFailed")); }
    }
    void CaptureChanged(object sender, EventArgs e)
    {
        if (reorderFrom>=0 && !Capture) { EndReorder(); DrawFrame(); }
        if (!releasing && pressed && !Capture) { pressed = false; moving = false; Reposition(); if (!editing) SetExpanded(false); }
    }
    void KeyPressed(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Escape) return;
        if (reorderFrom>=0) { EndReorder(); DrawFrame(); e.Handled=true; return; }
        pressed = false; moving = false; releasing = true; Capture = false; releasing = false;
        editing = false; Reposition(); SetExpanded(false); e.Handled = true;
    }
    void LeaveMouse(object sender, EventArgs e)
    {
        if (reorderFrom>=0) return;
        if (!expanded && caption.Visible) caption.Hide();
        if (hover>=0) { ClearHover(); DrawFrame(); }
        if (!pressed && !menuOpen && !editing && expanded) SetExpanded(false);
    }
    void DoubleClickMouse(object sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && InHub(e.Location) && editing)
        { editing = false; pressed = false; releasing = true; Capture = false; releasing = false; SetExpanded(false); }
    }
    void Wheel(object sender, MouseEventArgs e) { if (expanded) ChangePage(e.Delta < 0 ? 1 : -1); }
    void ChangePage(int delta)
    {
        ClearHover();
        reorderPreview=null;
        int pages = Math.Max(1, (group.Items.Count + Fan.PageSize - 1) / Fan.PageSize);
        page = (page + delta + pages) % pages;
        if (reorderFrom<0) ClearIcons();
        DropWheel(); if (expanded) LoadPageIcons();
        Screen screen = Screen.FromPoint(centerScreen); LayoutFan(screen.WorkingArea);
        if (reorderFrom>=0) PreviewReorder(PointToClient(Cursor.Position));
    }
    void EnterDrag(object sender, DragEventArgs e)
    {
        string[] files=e.Data!=null && e.Data.GetDataPresent(DataFormats.FileDrop) ? e.Data.GetData(DataFormats.FileDrop) as string[] : null;
        acceptsDrop=files!=null && Array.Exists(files,DesktopShortcuts.IsShortcut);
        OverDrag(sender,e);
        if(e.Effect!=DragDropEffects.None) SetExpanded(true);
    }
    void OverDrag(object sender, DragEventArgs e)
    {
        e.Effect=acceptsDrop ? e.AllowedEffect & DragDropEffects.Copy : DragDropEffects.None;
    }
    void DropFiles(object sender, DragEventArgs e)
    {
        e.Effect = DragDropEffects.None;
        if (e.Data == null || (e.AllowedEffect & DragDropEffects.Copy) == 0) return;
        string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (paths == null) return;
        bool shortcutEdit;
        if (host.AddDropped(group, paths,out shortcutEdit))
        {
            e.Effect = DragDropEffects.Copy;
            page = (group.Items.Count - 1) / Fan.PageSize;
            editing = true;
            if (expanded && !shortcutEdit) ChangePage(0);
            SetExpanded(true);
        }
        else if (!editing) SetExpanded(false);
    }
    void ToggleEditing()
    {
        editing = !editing;
        SetExpanded(editing);
    }

    void ShowMenu(Point p)
    {
        if (fan == null) return;
        int hit = expanded ? fan.Hit(p) : -1;
        if (hit >= 0 && !editing) return;
        if (hit < 0 && !InHub(p)) return;
        Point invokedAt = PointToScreen(p);
        ClearHover(); DrawFrame();
        var menu = new ContextMenuStrip(); var previews = new List<Bitmap>(); menuOpen = true;
        if (hit >= 0)
        {
            int index = page * Fan.PageSize + hit; string label = HoverCaption.NameFor(group.Items[index]);
            menu.Items.Add(new ToolStripMenuItem(label) { Enabled = false });
            if (DesktopShortcuts.IsShortcut(group.Items[index]))
                menu.Items.Add(UiText.Get("RestoreDesktop"), null, delegate { host.RestoreItem(group,index,null); });
            menu.Items.Add(UiText.Get("RemoveItem"), null, delegate { host.RemoveItem(group,index); });
        }
        else
        {
            menu.Items.Add(editing ? UiText.Get("FinishEditing") : UiText.Get("Edit"), null, delegate { ToggleEditing(); });
            menu.Items.Add(UiText.Get("RenameAction"), null, delegate { RenameGroup(); });
            var changeIcon = new ToolStripMenuItem(UiText.Get("ChangeIcon"));
            foreach (string key in Symbols.Keys)
            {
                string selected = key; Bitmap preview = null;
                try {
                    preview = new Bitmap(24, 24);
                    using (var g = Graphics.FromImage(preview))
                    using (var glyph = Symbols.Render(key, null, 22))
                    using (var background = new SolidBrush(Color.FromArgb(43, 48, 57)))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.FillEllipse(background, 0, 0, 23, 23);
                        g.DrawEllipse(Pens.Silver, 0, 0, 23, 23);
                        g.DrawImage(glyph, 1, 1, 22, 22);
                    }
                } catch { }
                if (preview != null) previews.Add(preview);
                var item = new ToolStripMenuItem(Symbols.Label(key), preview);
                item.Click += delegate { Group copy = group.Copy(); copy.Symbol = selected; copy.CustomIcon = null; host.Commit(copy); };
                changeIcon.DropDownItems.Add(item);
            }
            changeIcon.DropDownItems.Add(UiText.Get("CustomIconAction"), null, delegate { ImportIcon(); });
            menu.Items.Add(changeIcon);
            var styleMenu=new ToolStripMenuItem(UiText.Get("Appearance"));
            for(int i=0;i<RingArt.Styles.Length;i++){
                string key=RingArt.Styles[i];
                var item=new ToolStripMenuItem(RingArt.Names[i]) {Checked=key==(group.Style??"graphite")};
                item.Click+=delegate { var copy=group.Copy();copy.Style=key;host.Commit(copy); };
                styleMenu.DropDownItems.Add(item);
            }
            menu.Items.Add(styleMenu);
            menu.Items.Add(host.SettingsMenu());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(UiText.Get("NewGroup"), null, delegate { host.NewGroup(invokedAt); });
            if (group.Items.Count > Fan.PageSize) { menu.Items.Add(UiText.Get("PreviousPage"), null, delegate { ChangePage(-1); }); menu.Items.Add(UiText.Get("NextPage"), null, delegate { ChangePage(1); }); }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(UiText.Get("DeleteGroup"), null, delegate { host.Delete(group); });
            menu.Items.Add(UiText.Get("Exit"), null, delegate { host.Exit(); });
        }
        menu.Closed += delegate { menuOpen = false; if (!pressed && !editing && !IsDisposed) SetExpanded(false); };
        menu.Disposed += delegate { foreach (Bitmap preview in previews) preview.Dispose(); };
        // ToolStrip still routes the pending click after its Closed event.
        menu.Closed += delegate { if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)menu.Dispose); };
        DarkMenu.Apply(menu, delegate { return invokedAt; });
        menu.Show(this, p);
    }
    void RenameGroup()
    {
        using (var dialog=new Form())
        {
            dialog.Text=UiText.Get("RenameTitle");
            dialog.Icon=host.AppIcon;
            dialog.Font=SystemFonts.MenuFont;
            dialog.FormBorderStyle=FormBorderStyle.FixedDialog;
            dialog.StartPosition=FormStartPosition.CenterParent;
            dialog.ShowInTaskbar=false;
            dialog.MinimizeBox=dialog.MaximizeBox=false;
            dialog.BackColor=Color.FromArgb(32,32,32);
            dialog.ForeColor=Color.WhiteSmoke;
            dialog.ClientSize=new Size(340,120);
            var label=new Label { Text=UiText.Get("GroupName"), AutoSize=true, Location=new Point(16,12) };
            var input=new TextBox { Text=group.Name, AccessibleName=label.Text, Location=new Point(16,36),
                Width=308, BackColor=Color.FromArgb(48,48,48), ForeColor=dialog.ForeColor, TabIndex=0 };
            var save=new Button { Text=UiText.Get("Save"), DialogResult=DialogResult.OK, Bounds=new Rectangle(128,78,100,28), TabIndex=1 };
            var cancel=new Button { Text=UiText.Get("Cancel"), DialogResult=DialogResult.Cancel, Bounds=new Rectangle(236,78,88,28), TabIndex=2 };
            save.FlatStyle=cancel.FlatStyle=FlatStyle.Flat;
            dialog.Controls.AddRange(new Control[]{label,input,save,cancel});
            dialog.AcceptButton=save; dialog.CancelButton=cancel;
            save.Enabled=!string.IsNullOrWhiteSpace(input.Text);
            input.TextChanged+=delegate { save.Enabled=!string.IsNullOrWhiteSpace(input.Text); };
            dialog.Shown+=delegate { input.Focus(); input.SelectAll(); };
            if(dialog.ShowDialog(this)!=DialogResult.OK) return;
            string name=input.Text.Trim();
            if(name.Length==0 || name==group.Name) return;
            var copy=group.Copy(); copy.Name=name; host.Commit(copy);
        }
    }
    void ImportIcon()
    {
        using (var file = new OpenFileDialog())
        {
            file.Title = UiText.Get("ChangeIcon");
            file.Filter = UiText.Get("Images") + " (*.png;*.ico)|*.png;*.ico";
            if (file.ShowDialog() != DialogResult.OK) return;
            try { Group copy = group.Copy(); copy.CustomIcon = Symbols.Import(file.FileName); host.Commit(copy); }
            catch (Exception ex) { UiText.Alert(ex.Message, UiText.Get("IconError")); }
        }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { if(dragPreview!=null){dragPreview.Dispose();dragPreview=null;} caption.Dispose(); motion.Dispose(); DropWheel(); if(hubCache!=null)hubCache.Dispose(); surface.Dispose(); ClearIcons(); if (symbol != null) { symbol.Dispose(); symbol = null; } }
        base.Dispose(disposing);
    }
}
