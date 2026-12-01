using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

// Immutable for the duration of a placement, in physical screen pixels.
internal sealed class DesktopGrid
{
    readonly Size step;
    readonly int iconSize;
    readonly int imageTopInset;
    readonly Point[] icons;
    readonly Rectangle[] workAreas;

    internal DesktopGrid(Size spacing, int size, int topInset, IEnumerable<Point> iconOrigins, Rectangle[] areas)
    {
        step = spacing;
        iconSize = size;
        imageTopInset = topInset;
        icons = iconOrigins.Select(p => new Point(p.X + size / 2, p.Y + size / 2 + topInset)).ToArray();
        workAreas = areas;
    }

    static int Phase(int value, int period) { return ((value % period) + period) % period; }

    Point FirstCenter(Rectangle work)
    {
        // Prefer observations on this display. On an empty display reuse the offset
        // inside another display's work area, never its virtual-screen coordinates.
        var samples = new List<Point>();
        var local = icons.Where(work.Contains).ToArray();
        foreach (var icon in local.Length > 0 ? local : icons)
        {
            var area = local.Length > 0 ? work : workAreas.FirstOrDefault(r => r.Contains(icon));
            if (area.IsEmpty) continue;
            samples.Add(new Point(Phase(icon.X - area.X, step.Width), Phase(icon.Y - area.Y, step.Height)));
        }
        var phase = samples.Count == 0 ? new Point(step.Width / 2, iconSize / 2 + 2 + imageTopInset)
                                       : samples.GroupBy(p => p).OrderByDescending(g => g.Count()).First().Key;
        return new Point(work.Left + phase.X, work.Top + phase.Y);
    }

    void Block(HashSet<Point> blocked, Point first, Point center, int clearance)
    {
        int left = (int)Math.Ceiling((center.X - first.X - clearance + 1) / (double)step.Width);
        int right = (int)Math.Floor((center.X - first.X + clearance - 1) / (double)step.Width);
        int top = (int)Math.Ceiling((center.Y - first.Y - clearance + 1) / (double)step.Height);
        int bottom = (int)Math.Floor((center.Y - first.Y + clearance - 1) / (double)step.Height);
        for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++) blocked.Add(new Point(x,y));
    }

    internal Point? Nearest(Rectangle work, Point preferred, IEnumerable<Point> groupCenters)
    {
        Point first = FirstCenter(work);
        var blocked = new HashSet<Point>();
        foreach (var icon in icons) Block(blocked, first, icon, Fan.Hub + (iconSize + 1) / 2);
        foreach (var group in groupCenters) Block(blocked, first, group, Fan.Hub * 2);
        Point? best = null;
        long bestDistance = long.MaxValue;
        for (int row = 0, y = first.Y; y <= work.Bottom - Fan.Hub; row++, y += step.Height)
        for (int col = 0, x = first.X; x <= work.Right - Fan.Hub; col++, x += step.Width)
        {
            if (x < work.Left + Fan.Hub || y < work.Top + Fan.Hub || blocked.Contains(new Point(col,row))) continue;
            long dx = (long)x - preferred.X, dy = (long)y - preferred.Y;
            long distance = dx * dx + dy * dy;
            if (distance < bestDistance) { bestDistance = distance; best = new Point(x,y); }
        }
        return best;
    }
}
