using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// A place for one building, and the building once it is there. Its origin is the middle of the front, where a building stands.
/// Pegs and a rope mark it until something is built. Nothing else on the map may stand on it.
/// </summary>
[Tool]
public partial class BuildingPlot : BuildSite
{
    /// <summary>How high above the ground the rope hangs.</summary>
    private const float RopeHeight = 14;

    private Vector2 size = new(240, 192);

    /// <summary>In pixels: how wide and how deep.</summary>
    [Export]
    public Vector2 Size
    {
        get => size;
        set
        {
            size = value;
            ShowMarkers();
        }
    }

    /// <summary>Which of the looks of its building stands here.</summary>
    [Export] private int look;
    /// <summary>One for each corner, clockwise from the back left.</summary>
    [Export] private Node2D[] pegs = [];
    [Export] private Line2D rope = null!;

    /// <summary>Null on an empty plot.</summary>
    public Building? Building { get; private set; }
    public override IEnumerable<Building> Buildings => Building is null ? [] : [Building];
    public Rect2 Area => new(GlobalPosition - new Vector2(size.X / 2, size.Y), size);

    public override void _Ready()
    {
        base._Ready();
        ShowMarkers();
    }

    protected override void PlaceLevel()
    {
        if (Building is not null)
        {
            // At once, so that the new paths don't go around it.
            RemoveChild(Building);
            Building.QueueFree();
            Building = null;
        }
        if (CurrentLevel is BuildingLevel level)
        {
            Building = ResourceLoader.Load<PackedScene>(level.Scenes[look % level.Scenes.Length]).Instantiate<Building>();
            AddChild(Building);
        }
        ShowMarkers();
    }

    public override float DistanceTo(Vector2 position) => DistanceTo(Area, position);

    public override bool Covers(Vector2 position) => Area.HasPoint(position) || Building?.IsSeenAt(position) == true;

    public override Vector2 LabelPosition(Vector2 position) => LabelBelow(GlobalPosition, position);

    private void ShowMarkers()
    {
        if (!IsNodeReady())
        {
            return;
        }
        Vector2[] corners = [new(-size.X / 2, -size.Y), new(size.X / 2, -size.Y), new(size.X / 2, 0), new(-size.X / 2, 0)];
        for (int i = 0; i < pegs.Length; i++)
        {
            pegs[i].Position = corners[i];
            pegs[i].Visible = Level == 0;
        }
        rope.Points = [.. corners.Select(corner => corner - new Vector2(0, RopeHeight))];
        rope.Visible = Level == 0;
    }
}
