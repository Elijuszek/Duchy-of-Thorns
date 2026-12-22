namespace DuchyOfThorns;

/// <summary>
/// A place where a building can be built. Its origin is the middle of the front, where a building stands.
/// Pegs and a rope mark it until something is built. Nothing else on the map may stand on it.
/// </summary>
[Tool]
public partial class BuildingPlot : Node2D
{
    /// <summary>How high above the ground the rope hangs.</summary>
    private const float RopeHeight = 14;

    private Vector2 size = new(240, 192);
    private bool isBuilt;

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

    /// <summary>True when a building stands on it.</summary>
    [Export]
    public bool IsBuilt
    {
        get => isBuilt;
        set
        {
            isBuilt = value;
            ShowMarkers();
        }
    }

    /// <summary>One for each corner, clockwise from the back left.</summary>
    [Export] private Node2D[] pegs = [];
    [Export] private Line2D rope = null!;

    public override void _Ready() => ShowMarkers();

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
            pegs[i].Visible = !isBuilt;
        }
        rope.Points = [.. corners.Select(corner => corner - new Vector2(0, RopeHeight))];
        rope.Visible = !isBuilt;
    }
}
