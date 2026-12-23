namespace DuchyOfThorns;

/// <summary>
/// Something that was built. Its origin is the middle of its front, so it sorts with the characters.
/// It fades while the player is behind it.
/// </summary>
public partial class Building : StaticBody2D, ICover
{
    private const float SeeThroughAlpha = 0.4f;
    protected const float FadeSeconds = 0.4f;

    /// <summary>What is in front of someone who is inside or behind it: pictures, or layers of tiles.</summary>
    [Export] private CanvasItem[] upperLayers = [];
    /// <summary>Outside, in front of the door, where people come out.</summary>
    [Export] private Marker2D? doorstep;

    private bool somebodyBehind;
    private Tween? fade;

    public Vector2 Doorstep => (doorstep ?? (Node2D)this).GlobalPosition;
    public Rect2 CoverArea { get; private set; }
    public float GroundLine { get; private set; }
    public virtual bool ShowsEveryone => false;

    public override void _Ready()
    {
        GroundLine = GlobalPosition.Y;
        MeasureCover();
        Scenery.AddCover(this);
    }

    public override void _ExitTree() => Scenery.RemoveCover(this);

    /// <summary>True where it can be seen, not where its pictures are transparent.</summary>
    public bool IsSeenAt(Vector2 position) => CoverArea.HasPoint(position) && upperLayers.OfType<Sprite2D>()
        .Any(picture => picture.IsVisibleInTree() && picture.IsPixelOpaque(picture.ToLocal(position)));

    /// <summary>Call it again after a picture has changed its size.</summary>
    protected void MeasureCover()
    {
        CoverArea = default;
        foreach (CanvasItem layer in upperLayers)
        {
            Rect2 area = layer switch
            {
                TileMapLayer tiles => new Rect2(tiles.GetUsedRect().Position * tiles.TileSet.TileSize, tiles.GetUsedRect().Size * tiles.TileSet.TileSize),
                Sprite2D picture => picture.GetRect(),
                _ => default,
            };
            area.Position += ((Node2D)layer).GlobalPosition;
            CoverArea = CoverArea.HasArea() ? CoverArea.Merge(area) : area;
        }
    }

    public void SetSeeThrough(bool seeThrough)
    {
        somebodyBehind = seeThrough;
        Fade();
    }

    /// <summary>How visible its outside should be now.</summary>
    protected virtual float Alpha => somebodyBehind ? SeeThroughAlpha : 1;

    protected virtual Tween Fade()
    {
        fade?.Kill();
        fade = CreateTween().SetParallel();
        foreach (CanvasItem layer in upperLayers)
        {
            fade.TweenProperty(layer, "modulate:a", Alpha, FadeSeconds);
        }
        return fade;
    }
}
