namespace DuchyOfThorns;

/// <summary>
/// A tree, bush or tent. Its origin is where it stands, so it sorts with the characters.
/// It doesn't move while the game runs.
/// </summary>
public partial class SceneryObject : Sprite2D, ICover
{
    private const float SeeThroughAlpha = 0.4f;
    private const float FadeSeconds = 0.25f;
    private const float RustleSeconds = 0.7f;
    /// <summary>The corners of a picture are mostly empty, so this much of each side doesn't count as cover.</summary>
    private const float EmptyEdge = 0.12f;
    private const string RustleParameter = "instance_shader_parameters/rustle";

    /// <summary>True for a plant people can walk through. False for something that hides who is behind it.</summary>
    [Export] public bool Rustles { get; set; }

    public Vector2 Foot { get; private set; }
    public Rect2 CoverArea { get; private set; }
    public float GroundLine => Foot.Y;

    private Tween? tween;

    public override void _EnterTree()
    {
        Foot = GlobalPosition;
        Vector2 edge = RegionRect.Size * EmptyEdge;
        CoverArea = new Rect2(Foot + Offset + edge, RegionRect.Size - edge * 2);
        if (Rustles)
        {
            Scenery.AddPlant(this);
        }
        else
        {
            Scenery.AddCover(this);
        }
    }

    public override void _ExitTree()
    {
        Scenery.RemovePlant(this);
        Scenery.RemoveCover(this);
    }

    public void SetSeeThrough(bool seeThrough)
    {
        tween?.Kill();
        tween = CreateTween();
        // Only the picture: the shadow stays on the ground.
        tween.TweenProperty(this, "self_modulate:a", seeThrough ? SeeThroughAlpha : 1, FadeSeconds);
    }

    public void Rustle()
    {
        if (tween is not null && tween.IsRunning())
        {
            return;
        }
        tween = CreateTween();
        tween.TweenProperty(this, RustleParameter, 0.0f, RustleSeconds).From(1.0f);
    }
}
