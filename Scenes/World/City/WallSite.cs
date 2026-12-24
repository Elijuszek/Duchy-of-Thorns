namespace DuchyOfThorns;

/// <summary>
/// A place in the city wall, for a straight piece, a gate or a corner. All of them get the same level at once.
/// </summary>
public partial class WallSite : Node2D
{
    [Export] public WallShape Shape { get; private set; }
    /// <summary>Of a straight piece, in pixels on the map. Its origin is the middle of the front, or the end in front.</summary>
    [Export] private float length;
    /// <summary>The plot of the watchtower that takes its place once that is built.</summary>
    [Export] private BuildingPlot? tower;
    /// <summary>Shows where a gate comes, while there are no walls.</summary>
    [Export] private Node2D? marker;
    /// <summary>All of the marker, with the road between its towers. From the origin of the gate.</summary>
    [Export] private Rect2 markerArea;

    private BuildingLevel? level;

    /// <summary>What stands here now: a piece, a gate or a corner.</summary>
    public Building? Placed { get; private set; }
    public WallPiece? Piece => Placed as WallPiece;
    private Rect2 MarkerArea => new(GlobalPosition + markerArea.Position, markerArea.Size);

    public override void _Ready()
    {
        if (tower is not null)
        {
            tower.Changed += () => Place(level, 0);
        }
    }

    /// <param name="damage">The share of its health that is gone.</param>
    public void Place(BuildingLevel? newLevel, float damage)
    {
        level = newLevel;
        if (Placed is not null)
        {
            // At once, so that the new paths don't go around it.
            RemoveChild(Placed);
            Placed.QueueFree();
            Placed = null;
        }
        marker?.Visible = level is null;
        if (level is null || tower is { Level: > 0 })
        {
            return;
        }
        Placed = ResourceLoader.Load<PackedScene>(level.Scenes[(int)Shape]).Instantiate<Building>();
        if (Piece is WallPiece piece)
        {
            piece.SetHealth(level.Health, damage);
            if (length > 0)
            {
                piece.SetLength(length);
            }
        }
        AddChild(Placed);
    }

    public Vector2 ClosestPoint(Vector2 position) => Piece?.ClosestPoint(position) ?? position.Clamp(MarkerArea.Position, MarkerArea.End);

    public float DistanceTo(Vector2 position) => position.DistanceTo(ClosestPoint(position));

    /// <summary>True when the mouse at this place points at it.</summary>
    public bool Covers(Vector2 position) => Piece is WallPiece piece
        ? piece.Ground.HasPoint(position) || piece.CoverArea.HasPoint(position)
        : MarkerArea.HasPoint(position);
}
