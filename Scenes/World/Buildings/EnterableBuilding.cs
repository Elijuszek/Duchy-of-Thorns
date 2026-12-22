namespace DuchyOfThorns;

/// <summary>
/// A building the player can walk into. Its origin is the middle of its front, so it sorts with the characters.
/// The walls and roof disappear while the player is inside, and fade while the player is behind it.
/// </summary>
public partial class EnterableBuilding : StaticBody2D, ICover
{
    private const float SeeThroughAlpha = 0.4f;
    private const float FadeSeconds = 0.4f;

    /// <summary>The layers in front of someone who is inside or behind it.</summary>
    [Export] private TileMapLayer[] upperLayers = [];

    /// <summary>False for towers and other places to fight from, which stay open during a wave.</summary>
    [Export] private bool closesInWave = true;
    [Export] private Area2D insideArea = null!;
    /// <summary>Shown while the door is closed.</summary>
    [Export] private Node2D? closedDoor;
    /// <summary>Blocks the doorway while the door is closed.</summary>
    [Export] private CollisionShape2D? doorway;
    /// <summary>Outside, in front of the door.</summary>
    [Export] private Marker2D? doorstep;

    private bool playerInside;
    private bool playerBehind;
    private Tween? tween;

    public Rect2 CoverArea { get; private set; }
    public float GroundLine => GlobalPosition.Y;

    public override void _Ready()
    {
        foreach (TileMapLayer layer in upperLayers)
        {
            Rect2I cells = layer.GetUsedRect();
            Vector2 cellSize = layer.TileSet.TileSize;
            Rect2 area = new(layer.GlobalPosition + cells.Position * cellSize, cells.Size * cellSize);
            CoverArea = CoverArea.HasArea() ? CoverArea.Merge(area) : area;
        }
        Scenery.AddCover(this);
    }

    public override void _ExitTree() => Scenery.RemoveCover(this);

    public void SetSeeThrough(bool seeThrough)
    {
        playerBehind = seeThrough;
        Fade();
    }

    /// <summary>Opens the door, or moves everyone out and closes it. Not for a physics callback.</summary>
    public void SetDoorOpen(bool open)
    {
        if (!closesInWave || closedDoor is null || doorway is null || doorstep is null)
        {
            return;
        }
        if (!open)
        {
            foreach (Actor actor in insideArea.GetOverlappingBodies().OfType<Actor>())
            {
                actor.GlobalPosition = doorstep.GlobalPosition;
                actor.ResetPhysicsInterpolation();
            }
        }
        closedDoor.Visible = !open;
        doorway.SetDeferred(CollisionShape2D.PropertyName.Disabled, open);
    }

    private void EnteredBuilding(Node2D body)
    {
        if (body is Player)
        {
            playerInside = true;
            Fade();
        }
    }

    private void ExitedBuilding(Node2D body)
    {
        if (body is Player)
        {
            playerInside = false;
            Fade();
        }
    }

    private void Fade()
    {
        float alpha = playerInside ? 0 : playerBehind ? SeeThroughAlpha : 1;
        tween?.Kill();
        tween = CreateTween().SetParallel();
        foreach (TileMapLayer layer in upperLayers)
        {
            tween.TweenProperty(layer, "modulate:a", alpha, FadeSeconds);
        }
    }
}
