using System;
using System.Collections.Generic;

public sealed class Group
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Symbol { get; set; }
    public string Style { get; set; }
    public string CustomIcon { get; set; }
    // Center in pixels relative to the selected display's working area.
    public string Display { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public bool Pinned { get; set; }
    public List<string> Items { get; set; }
    public Group()
    {
        Id = Guid.NewGuid().ToString("N");
        Name = UiText.Get("Group");
        Symbol = "folder";
        Pinned = true;
        Items = new List<string>();
    }
    public Group Copy()
    {
        var copy = (Group)MemberwiseClone();
        copy.Items = new List<string>(Items);
        return copy;
    }

    internal Group WithItemMoved(int from, int to)
    {
        var copy=Copy();
        string item=copy.Items[from];
        copy.Items.RemoveAt(from);
        copy.Items.Insert(to,item);
        return copy;
    }
}
