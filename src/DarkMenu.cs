using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// Apply after adding the menu items, including the contents of submenus.
internal static class DarkMenu
{
    static readonly Color Surface = Color.FromArgb(32, 32, 32);
    static readonly Color Text = Color.FromArgb(245, 245, 245);
    static readonly Color Muted = Color.FromArgb(145, 145, 145);
    static readonly Renderer MenuRenderer = new Renderer();

    internal static void Apply(ContextMenuStrip menu)
    {
        if (menu == null) throw new ArgumentNullException("menu");
        ApplyDropDown(menu);
    }

    static void ApplyDropDown(ToolStripDropDown menu)
    {
        menu.Renderer = MenuRenderer;
        menu.BackColor = Surface;
        menu.ForeColor = Text;
        menu.Font = SystemFonts.MenuFont;
        menu.Padding = new Padding(4, 5, 4, 5);
        menu.SizeChanged -= RoundMenu;
        menu.SizeChanged += RoundMenu;
        RoundMenu(menu, EventArgs.Empty);
        foreach (ToolStripItem item in menu.Items)
        {
            item.ForeColor = Text;
            if (item is ToolStripSeparator)
                item.Margin = new Padding(4, 4, 4, 4);
            else
            {
                item.AutoSize = true;
                item.Padding = new Padding(2, 4, 12, 4);
                ToolStripMenuItem child = item as ToolStripMenuItem;
                if (child != null && child.HasDropDownItems) ApplyDropDown(child.DropDown);
            }
        }
    }

    static GraphicsPath Rounded(Rectangle bounds, int radius)
    {
        GraphicsPath path = new GraphicsPath();
        int d = Math.Max(1, Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height)));
        path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    static void RoundMenu(object sender, EventArgs e)
    {
        ToolStripDropDown menu = sender as ToolStripDropDown;
        if (menu == null || menu.Width < 2 || menu.Height < 2) return;
        using (GraphicsPath path = Rounded(new Rectangle(0, 0, menu.Width, menu.Height), 8))
        {
            Region old = menu.Region;
            menu.Region = new Region(path);
            if (old != null) old.Dispose();
        }
    }

    sealed class Renderer : ToolStripProfessionalRenderer
    {
        internal Renderer() : base(new Palette()) { RoundedEdges = false; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (Brush brush = new SolidBrush(Surface)) e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Rectangle bounds = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            if (bounds.Width < 2 || bounds.Height < 2) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Rounded(bounds, 8))
            using (Pen pen = new Pen(Color.FromArgb(65, 65, 65))) e.Graphics.DrawPath(pen, path);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected && !e.Item.Pressed) return;
            Rectangle rect = new Rectangle(1, 1, e.Item.Width - 2, e.Item.Height - 2);
            if (rect.Width < 2 || rect.Height < 2) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Rounded(rect, 5))
            using (Brush brush = new SolidBrush(Color.FromArgb(56, 56, 56))) e.Graphics.FillPath(brush, path);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Text : Muted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (Pen pen = new Pen(Color.FromArgb(65, 65, 65)))
                e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 9, y);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = e.Item.Enabled ? Text : Muted;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle r = e.ImageRectangle;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(e.Item.Enabled ? Text : Muted, 1.7f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                e.Graphics.DrawLines(pen, new PointF[] {
                    new PointF(r.Left + r.Width * .23f, r.Top + r.Height * .52f),
                    new PointF(r.Left + r.Width * .43f, r.Top + r.Height * .70f),
                    new PointF(r.Left + r.Width * .78f, r.Top + r.Height * .31f) });
            }
        }
    }

    sealed class Palette : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Surface; } }
        public override Color ImageMarginGradientBegin { get { return Surface; } }
        public override Color ImageMarginGradientMiddle { get { return Surface; } }
        public override Color ImageMarginGradientEnd { get { return Surface; } }
    }
}
