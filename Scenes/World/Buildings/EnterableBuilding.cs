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
