using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

internal static class StylePreview
{
    internal static string[] Examples()
    {
        var system=Environment.SystemDirectory;
        return new[] { Path.Combine(system,"notepad.exe"), Path.Combine(system,"cmd.exe"),
                       Path.Combine(system,"mspaint.exe"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe") };
    }

    internal static void Export(string dir)
    {
        Directory.CreateDirectory(dir);
        var paths=Examples();
        var icons=paths.Select(p=>Targets.LoadIcon(p,48)).ToArray();
        var c=new Point(104,104);
        var orbitIcons=icons.Select(image=>OrbitArtwork.Fit(image,OrbitArtwork.DesktopSize)).ToArray();
        var area=new Rectangle(-300,-300,800,800);
        try {
            using(var hub=Symbols.Render("folder",null,30))
            foreach(var style in RingArt.Styles)
            {
            bool orbit=style=="orbit";
            var fan=new Fan(c,area,4,orbit?OrbitArtwork.DesktopSize:0);
            using(var rest=RingArt.Layer(fan,orbit?orbitIcons:icons,style,-1))
            using(var selected=RingArt.Layer(fan,orbit?orbitIcons:icons,style,0))
            {
                for(int frame=0;frame<=13;frame++)
                using(var bitmap=new Bitmap(209,209,PixelFormat.Format32bppPArgb))
                using(var g=Graphics.FromImage(bitmap)) {
                    RingArt.Frame(g,c,frame==13?selected:rest,GroupWindow.Ease(Math.Min(1,frame/12f)));
                    RingArt.Hub(g,c,hub,false,null);
                    if(frame==13){
                        string name=HoverCaption.NameFor(paths[0]);
                        var label=HoverCaption.Place(RingArt.IconBounds(fan,0,true),c,new Rectangle(0,0,bitmap.Width,bitmap.Height),HoverCaption.Measure(name));
                        HoverCaption.PaintLabel(g,label,name);
                    }
                    bitmap.Save(Path.Combine(dir,style+"-"+frame+".png"),ImageFormat.Png);
                }
            }
            }
            foreach(var key in Symbols.Keys)
            using(var glyph=Symbols.Render(key,null,48))
            using(var bitmap=new Bitmap(59,59,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(bitmap)) {
                RingArt.Hub(g,new Point(29,29),glyph,false,null);
                bitmap.Save(Path.Combine(dir,"symbol-"+key+".png"),ImageFormat.Png);
            }
            using(var menu=new ContextMenuStrip()) {
                menu.Items.Add(UiText.Get("Edit"));
                menu.Items.Add(UiText.Get("RenameAction"));
                var icon=new ToolStripMenuItem(UiText.Get("ChangeIcon")); icon.DropDownItems.Add(UiText.Get("Folder"));menu.Items.Add(icon);
                var style=new ToolStripMenuItem(UiText.Get("Appearance"));style.DropDownItems.Add(UiText.Get("Graphite"));menu.Items.Add(style);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(new ToolStripMenuItem(UiText.Get("AlwaysOnTop")){Checked=true});menu.Items.Add(UiText.Get("NewGroup"));
                menu.Items.Add(new ToolStripSeparator());menu.Items.Add(UiText.Get("DeleteGroup"));menu.Items.Add(UiText.Get("Exit"));
                DarkMenu.Apply(menu); menu.PerformLayout(); menu.Size=menu.GetPreferredSize(Size.Empty);
                using(var image=new Bitmap(menu.Width,menu.Height)) {
                    menu.DrawToBitmap(image,new Rectangle(Point.Empty,menu.Size));
                    image.Save(Path.Combine(dir,"context.png"),ImageFormat.Png);
                }
            }
        }
        finally { foreach(var image in icons) image.Dispose(); foreach(var image in orbitIcons) image.Dispose(); }
    }
}
