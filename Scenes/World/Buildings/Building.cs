namespace DuchyOfThorns;

/// <summary>
/// Something that was built. Its origin is the middle of its front, so it sorts with the characters.
/// It fades while the player is behind it.
/// </summary>
public partial class Building : StaticBody2D, ICover
{
    private const float SeeThroughAlpha = 0.4f;
    protected const float FadeSeconds = 0.4f;
    private const float SecondsToLoad = 0.05f;

    /// <summary>What is in front of someone who is inside or behind it: pictures, or layers of tiles.</summary>
    [Export] private CanvasItem[] upperLayers = [];
    /// <summary>Outside, in front of the door, where people come out.</summary>
    [Export] private Marker2D? doorstep;
    /// <summary>Has the animation that brings it up out of the ground.</summary>
    [Export] private AnimationPlayer? buildPlayer;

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

    /// <summary>All the ground that it stands on, on the map.</summary>
    public Rect2 Footprint => GetChildren()
        .Select(child => child switch
        {
            CollisionPolygon2D wall => wall.GlobalTransform * wall.Polygon.Aggregate(new Rect2(wall.Polygon[0], Vector2.Zero), (area, corner) => area.Expand(corner)),
            CollisionShape2D { Disabled: false, Shape: RectangleShape2D shape } block => new Rect2(block.GlobalPosition - shape.Size / 2, shape.Size),
            _ => default,
        })
        .Where(area => area.HasArea())
        .Aggregate((all, area) => all.Merge(area));

    /// <summary>How high its pictures are, as a share of their full height. For the animation that builds it.</summary>
    private float Height
    {
        get;
        set
        {
            field = value;
            foreach (Sprite2D picture in GetChildren().OfType<Sprite2D>())
            {
                picture.Scale = new Vector2(1, value);
            }
        }
    } = 1;

    /// <summary>Comes up out of the ground, when the player has built it.</summary>
    public void RiseUp()
    {
        if (buildPlayer is null)
        {
            return;
        }
        buildPlayer.Play(AnimationNames.Build);
        buildPlayer.Advance(0);
        buildPlayer.Pause();
        ResetPhysicsInterpolation();
        // Loading its pictures can make one frame so long that most of the animation would be over in it.
        Tween start = CreateTween();
        start.TweenInterval(SecondsToLoad);
        start.TweenCallback(Callable.From(() => buildPlayer.Play()));
    }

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
