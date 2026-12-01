using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

internal sealed class Fan
{
    internal const int Hub = 24, PageSize = 20;
    internal readonly Point Center;
    readonly List<Petal> petals = new List<Petal>();
    internal int Count { get { return petals.Count; } }
    internal int Radius { get; private set; }

    internal struct Petal { internal float Start, Sweep; internal int Inner, Outer; }
    internal Petal Geometry(int index) { return petals[index]; }
    internal float Span { get; private set; }
    internal float Direction { get; private set; }

    internal readonly int OrbitIconSize;
    internal int OrbitTileSize { get { return OrbitIconSize + OrbitArtwork.Padding * 2; } }

    internal Fan(Point center, Rectangle area, int count, int orbitIconSize = 0)
    {
        Center = center;
        OrbitIconSize = orbitIconSize;
        // Size the same fan against each progressively tighter edge constraint.
        float span = count <= 2 ? 152 : 360;
        float direction = -90;
        for (int attempt = 0; attempt < 4; attempt++)
        {
            Layout(count, span, direction);
            bool left = center.X - area.Left < Radius + 2, right = area.Right - center.X < Radius + 2;
            bool top = center.Y - area.Top < Radius + 2, bottom = area.Bottom - center.Y < Radius + 2;
            int dx = left ? 1 : right ? -1 : 0;
            int dy = top ? 1 : bottom ? -1 : 0;
            if (dx == 0 && dy == 0) break;
            float next = Math.Min(span, dx != 0 && dy != 0 ? 90 : 176);
            float facing = (float)(Math.Atan2(dy, dx) * 180 / Math.PI);
            if (next == span && direction == facing) break;
            span = next; direction = facing;
        }
    }

    void Layout(int count, float span, float direction)
    {
        Span = span;
        Direction = direction;
        petals.Clear();
        int inner = 31;
        Radius = Hub;
        while (petals.Count < count)
        {
            double clearance = OrbitTileSize * Math.Sqrt(2) + 3;
            int thickness = OrbitIconSize > 0 ? (int)Math.Ceiling(clearance) : 55;
            int outer = inner + thickness;
            float middle = (inner + outer) / 2f;
            double radians = span * Math.PI / 180;
            double slotAngle = OrbitIconSize > 0 ? 2 * Math.Asin(clearance / (2 * middle)) : 44 / middle;
            int capacity = Math.Max(1, (int)(radians / slotAngle));
            if (OrbitIconSize > 0 && petals.Count == 0 && span == 360 && count >= 6 && capacity < 6)
            {
                // In a flat-topped hexagon the rows of upright square tiles are
                // radius * sin(60°) apart. A full tile diagonal is unnecessary.
                double minRadius = (OrbitTileSize + 3) / Math.Sin(Math.PI / 3);
                outer = Math.Max(outer, (int)Math.Ceiling(2 * minRadius - inner));
                capacity = 6;
            }
            int onRing = Math.Min(count - petals.Count, capacity);
            float step = span / onRing;
            for (int i = 0; i < onRing; i++)
                petals.Add(new Petal { Start = direction - span / 2 + i * step, Sweep = step, Inner = inner, Outer = outer });
            Radius = outer;
            inner = outer + 4;
        }
    }

    internal Point IconCenter(int index)
    {
        Petal p = petals[index];
        double rad = (p.Start + p.Sweep / 2) * Math.PI / 180;
        double r = (p.Inner + p.Outer) / 2d;
        return new Point(Center.X + (int)Math.Round(r * Math.Cos(rad)), Center.Y + (int)Math.Round(r * Math.Sin(rad)));
    }

    internal Rectangle OrbitTile(int index)
    {
        Point center = IconCenter(index);
        int side = OrbitTileSize;
        return new Rectangle(center.X - side/2, center.Y - side/2, side, side);
    }

    internal int Hit(Point pt)
    {
        if (OrbitIconSize > 0)
            for (int i=0; i<petals.Count; i++)
                if (OrbitTile(i).Contains(pt)) return i;
        double x = pt.X - Center.X, y = pt.Y - Center.Y;
        double r = Math.Sqrt(x * x + y * y);
        double angle = Math.Atan2(y, x) * 180 / Math.PI;
        for (int i = 0; i < petals.Count; i++)
        {
            Petal p = petals[i];
            if (r >= p.Inner && r <= p.Outer && (angle - p.Start + 720) % 360 < p.Sweep) return i;
        }
        return -1;
    }

    internal GraphicsPath Sector(int index)
    {
        Petal p = petals[index];
        var path = new GraphicsPath();
        path.AddArc(Center.X - p.Outer, Center.Y - p.Outer, p.Outer * 2, p.Outer * 2, p.Start + 1, p.Sweep - 2);
        path.AddArc(Center.X - p.Inner, Center.Y - p.Inner, p.Inner * 2, p.Inner * 2, p.Start + p.Sweep - 1, 2 - p.Sweep);
        path.CloseFigure();
        return path;
    }
}
