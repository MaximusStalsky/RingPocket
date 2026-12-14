using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static class Checks
{
    static void Check(bool success, string label)
    {
        if (!success) throw new InvalidOperationException(label);
    }

    internal static void Run()
    {
        foreach(var display in Screen.AllScreens)
        {
            var areaOnScreen=display.WorkingArea;
            Point pointer=new Point(areaOnScreen.Left+80,areaOnScreen.Top+90);
            Point center=GroupPlacement.DragCenter(pointer,new Point(100,100),new Point(95,102),areaOnScreen);
            var g=new Group();
            GroupPlacement.SavePosition(g,display,center);
            Check(g.X==75 && g.Y==92 && GroupPlacement.Resolve(g).DeviceName==display.DeviceName,
                  "Move preserves the grab offset and destination display");
            if (!string.IsNullOrEmpty(g.MonitorId))
            {
                g.Display = "old-display-number";
                GroupPlacement.DisplaysChanged();
                Check(GroupPlacement.Resolve(g).DeviceName == display.DeviceName,
                      "Monitor interface survives display renumbering");
            }
            Check(GroupPlacement.Clamp(areaOnScreen.Location,areaOnScreen)==new Point(areaOnScreen.Left+Fan.Hub,areaOnScreen.Top+Fan.Hub),"Clamp to monitor work area");
        }
        Check(GroupPlacement.Resolve(new Group{Display="offline-test-display"}).Primary,"Temporary fallback display");
        var leftWork = new Rectangle(-800,-300,800,600);
        var emptyWork = new Rectangle(0,0,800,600);
        var grid = new DesktopGrid(new Size(75,94), 44, 5, new[]{new Point(-784,-293),new Point(-709,-199)}, new[]{leftWork,emptyWork});
        var occupied = new Point(-762,-266);
        var neighbor = new Point(-687,-266);
        Check(grid.Nearest(leftWork,occupied,new Point[0]) == neighbor, "Skip a real desktop icon on a negative-coordinate screen");
        Check(grid.Nearest(leftWork,occupied,new[]{neighbor}) == new Point(-762,-172), "Skip another group");
        Check(grid.Nearest(emptyWork,new Point(44,40),new Point[0]) == new Point(38,34), "Reuse grid offset on an empty monitor");
        Check(grid.Nearest(new Rectangle(0,0,10,10),Point.Empty,new Point[0]) == null,"No room for a hub");
        Check(HoverCaption.NameFor(@"C:\Apps\ArtCraft Launcher.lnk")=="ArtCraft Launcher" &&
              HoverCaption.NameFor(@"C:\Apps\Paint.NET.lnk")=="Paint.NET" &&
              HoverCaption.NameFor(@"C:\Apps\SolidCraft.exe — ярлык.lnk")=="SolidCraft" &&
              HoverCaption.NameFor(@"C:\Apps\My.Tool.exe")=="My.Tool","Clean hover names");
        var area = new Rectangle(-2560, -491, 2560, 1440);
        var hub=new Point(-1400,200);
        var hubIcon=new Rectangle(hub.X-Fan.Hub,hub.Y-Fan.Hub,Fan.Hub*2,Fan.Hub*2);
        Check(HoverCaption.Place(hubIcon,hub,area,new Size(120,25)).Bottom==hubIcon.Top-6,"Closed group caption above hub");
        foreach (int radius in new[]{50,125})
        foreach (int dx in new[]{-radius,0,radius})
        foreach (int dy in new[]{-radius,0,radius})
        {
            if(dx==0 && dy==0) continue;
            var icon=new Rectangle(hub.X+dx-23,hub.Y+dy-23,47,47);
            var label=HoverCaption.Place(icon,hub,area,new Size(151,27));
            bool outward=dy<0 ? label.Bottom==icon.Top-6 : dy>0 ? label.Top==icon.Bottom+6 :
                dx<0 ? label.Right==icon.Left-6 : label.Left==icon.Right+6;
            Check(outward && area.Contains(label),"Outward caption at "+dx+","+dy);
        }
        foreach (int x in new[] { area.Left+24, area.Left+90, area.Left+180, area.Left+310, area.Left+1000, area.Right-25 })
        foreach (int y in new[] { area.Top+24, area.Top+110, area.Top+180, area.Top+500, area.Bottom-25 })
        foreach (int n in new[] { 0,1,2,7,10,19,20 })
        {
            var fan = new Fan(new Point(x,y), area,n);
            Check(fan.Count == n && fan.Hit(fan.Center) == -1, "Hub cancellation");
            for (int i=0; i<n; i++)
            using (var shape = fan.Sector(i))
            {
                var point = fan.IconCenter(i);
                Check(shape.IsVisible(point) && fan.Hit(point) == i && area.Contains(Rectangle.Ceiling(shape.GetBounds())),
                      "Off-screen/unreachable petal: " + x + "," + y + "," + n + "," + i);
            }
        }

        // Every supported Explorer icon size must produce a flat-topped hexagon in open space.
        for (int size = 16; size <= 256; size++) {
            var six = new Fan(hub, area, 6, size);
            var centers = Enumerable.Range(0, 6).Select(six.IconCenter).ToArray();
            Check(six.Span == 360 && centers.Count(p => p.Y < hub.Y) == 2 &&
                  centers.Count(p => p.Y == hub.Y) == 2 && centers.Count(p => p.Y > hub.Y) == 2,
                  "Six orbit icons form three rows of two");
            for (int i = 0; i < 6; i++) {
                var cell = six.OrbitTile(i);
                Check(six.Geometry(i).Inner == six.Geometry(0).Inner && six.Geometry(i).Sweep == 60 &&
                      six.Hit(centers[i]) == i && Enumerable.Range(0,i).All(j => !cell.IntersectsWith(six.OrbitTile(j))),
                      "Six distinct hexagon slots on the same ring");
            }
        }

        foreach(int size in new[]{32,43,48,96})
        foreach(int n in new[]{1,4,5,6,7,10,20})
        foreach(Point origin in new[]{new Point(-1300,200),new Point(area.Left+24,area.Top+24),new Point(area.Right-25,area.Bottom-25)})
        {
            var orbit=new Fan(origin,area,n,size);
            var cells=new List<Rectangle>();
            for(int i=0;i<n;i++){
                var cell=orbit.OrbitTile(i);
                var icon=RingArt.IconBounds(orbit,i,true);
                var label=HoverCaption.Place(icon,origin,area,new Size(360,27));
                Check(area.Contains(label) && !icon.IntersectsWith(label),"Visible caption at monitor edge");
                Check(cell.Width==size+4 && area.Contains(cell) && !cells.Any(cell.IntersectsWith) &&
                      orbit.Hit(orbit.IconCenter(i))==i, "Orbit tile spacing and hit target");
                cells.Add(cell);
            }
        }
        using(var uneven=new Bitmap(48,48)){
            using(var g=Graphics.FromImage(uneven)) g.FillRectangle(Brushes.White,23,4,12,24);
            using(var fit=OrbitArtwork.Fit(uneven,43)){
                var visible=new List<int>();
                for(int x=0;x<43;x++) if(fit.GetPixel(x,21).A>=128)visible.Add(x);
                Check(Math.Abs(visible.First()+visible.Last()-42)<=1 && Math.Abs(visible.Count-22)<=1 &&
                      fit.GetPixel(21,0).A>=128 && fit.GetPixel(21,42).A>=128,"Orbit artwork padding and aspect ratio");
            }
        }

        string directory = Path.Combine(Path.GetTempPath(), "OrbitChecks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var store = new Store(directory);
            File.WriteAllText(Path.Combine(directory,"groups.json"), "{\"Version\":1,\"Groups\":[]}");
            store.Read();
            Check(!store.SnapGroupsToGrid, "Existing profiles default to free placement");
            store.SnapGroupsToGrid = true;
            store.Write(new List<Group>());
            var reopened = new Store(directory);
            reopened.Read();
            Check(reopened.SnapGroupsToGrid, "Grid choice survives restart");
            var first = new Group { Name = "Документы", X = 2227, Y = 704 };
            string doc = Path.Combine(directory, "тест.pdf");
            File.WriteAllText(doc, "fixture");
            first.Items.Add(doc);
            var clone = first.Copy(); clone.Items.Clear();
            Check(first.Items.Count == 1, "Shared mutable contents");
            var list = new List<Group> { first, new Group() };
            store.Write(list);
            var read = store.Read();
            Check(read.Count == 2 && read[0].Items.Single() == doc && read[0].X == 2227, "Group round-trip");
            read[0]=read[0].Copy();
            read[0].Name="Работа и VPN";
            store.Write(read);
            read=store.Read();
            Check(read[0].Name=="Работа и VPN" && read[0].Id==first.Id && read[0].Items.Single()==doc &&
                  read[1].Name==list[1].Name,"Rename only the selected group");
            read[0].Items.Clear(); store.Write(read);
            Check(store.Read()[0].Items.Count == 0 && File.Exists(doc), "Remove only reference");
            var ordered=new Group();
            ordered.Items.AddRange(Enumerable.Range(0,Fan.PageSize+3).Select(i=>"item-"+i));
            var originalOrder=ordered.Items.ToArray();
            foreach(int from in new[]{0,6,Fan.PageSize+2})
            foreach(int to in new[]{0,1,6,12,Fan.PageSize+2})
            {
                var moved=ordered.WithItemMoved(from,to);
                Check(moved.Items[to]==originalOrder[from] && moved.Items.Count==originalOrder.Length &&
                      moved.Items.Where((item,i)=>i!=to).SequenceEqual(originalOrder.Where((item,i)=>i!=from)) &&
                      ordered.Items.SequenceEqual(originalOrder),"Reorder preview and remaining item order");
                store.Write(new List<Group>{moved});
                Check(store.Read().Single().Items.SequenceEqual(moved.Items),"Persist reordered slots");
            }
            var bytes = File.ReadAllBytes(Path.Combine(directory, "groups.json"));
            Check(bytes[0] == (byte)'{' && !new UTF8Encoding(false,true).GetString(bytes).Contains("\uFFFD"), "UTF-8 data");
            foreach (var key in Symbols.Keys)
            using (var bitmap = Symbols.Render(key,null,32))
                Check(bitmap.Width == 32 && bitmap.Height == 32, "Icon size");
            using (var logo=Symbols.Render("folder",null,30))
            {
                var blue=logo.GetPixel(5,13);
                var violet=logo.GetPixel(16,13);
                Check(blue.A>230 && blue.B>blue.R+65 && blue.G>blue.R+40 &&
                      violet.A>230 && violet.B>violet.G+40 && violet.R>violet.G+16,
                      "Hub uses the cyan R and violet P from Graphite Violet");
            }
            string png = Path.Combine(directory, "custom.png");
            using (var icon = Symbols.Render("folder",null,48)) icon.Save(png,System.Drawing.Imaging.ImageFormat.Png);
            string embeddedIco = Symbols.Import(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "RingPocket.ico"));
            Check(Convert.FromBase64String(embeddedIco).Length > 16, "ICO import");
            string encoded = Symbols.Import(png);
            File.Delete(png);
            using (var icon = Symbols.Render("folder",encoded,40)) Check(icon.Width == 40,"Embedded icon");
            var library = new ShortcutLibrary(directory);
            string original = Path.Combine(directory, "Ярлык.url");
            File.WriteAllText(original, "[InternetShortcut]\r\nURL=https://example.com/\r\n");
            string managed = library.Import(original);
            Check(managed != original && managed == library.Import(original), "Copy and deduplicate dropped shortcut");
            File.Delete(original);
            first.Items.Add(managed);
            library.DiscardUnused(new[] { managed, doc }, list);
            Check(File.Exists(managed) && File.Exists(doc), "Keep a referenced private shortcut and source document");
            first.Items.Remove(managed); library.DiscardUnused(new[] { managed, doc }, list);
            Check(!File.Exists(managed) && File.Exists(doc), "Cleanup only unused private shortcut");
            var spot = Host.FreeSpot(area.Size, new Point(first.X,first.Y), list);
            Check(Math.Abs(spot.X-first.X) >= 56 || Math.Abs(spot.Y-first.Y) >= 56, "Overlapping new group");
            using (var shellIcon = Targets.LoadIcon(doc,32)) Check(shellIcon.Width == 32,"Document icon");
        }
        finally { Directory.Delete(directory,true); }
    }
}
