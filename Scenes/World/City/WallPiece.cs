namespace DuchyOfThorns;

/// <summary>
/// A piece of the city wall. Enemies who find it in their way break it down, and then walk through.
/// </summary>
public partial class WallPiece : Building
{
    /// <summary>From this share of its health it looks damaged.</summary>
    private const float DamagedShare = 0.5f;
    /// <summary>To plan a way through a closed gate counts as walking this much further, in pixels.</summary>
    private const float BreakingCost = 500;
    /// <summary>How much of the wall next to a piece isn't a piece itself, at most: half a watchtower, or the tower of a gate.</summary>
    private const float NeighbourWidth = 80;

    [Export] private Sprite2D whole = null!;
    /// <summary>A gate has none.</summary>
    [Export] private Sprite2D? damaged;
    /// <summary>Only there while it stands. The towers of a gate always do.</summary>
    [Export] private CanvasItem? shadow;
    [Export] private Sprite2D broken = null!;
    [Export] private TextureProgressBar healthBar = null!;
    /// <summary>What stands in the way until it is broken: this itself, or the door between the towers of a gate.</summary>
    [Export] protected CollisionObject2D barrier = null!;
    [Export] private CollisionShape2D barrierShape = null!;
    /// <summary>Leads enemies through it once it is broken.</summary>
    [Export] private NavigationLink2D way = null!;
    [Export] private AudioStreamPlayer2D breakSound = null!;
    [ExportGroup("Straight piece")]
    /// <summary>These show as much of their picture as the piece is long.</summary>
    [Export] private Sprite2D[] stretched = [];
    /// <summary>True for a piece that runs away from the camera; its origin is the end in front.</summary>
    [Export] private bool isAlong;

    private float maxHealth = 1;
    private uint barrierLayer;

    public float Health { get; private set; }
    public bool IsStanding => Health > 0;
    /// <summary>The share of its health that is gone, from 0 to 1.</summary>
    public float Damage => 1 - Health / maxHealth;
    /// <summary>How many troops are breaking it down now.</summary>
    public int Attackers { get; set; }
    /// <summary>What stands in the way, on the map.</summary>
    public Rect2 Ground { get; private set; }
    /// <summary>The same, with the towers and corners next to it.</summary>
    public Rect2 Line { get; private set; }
    public override bool ShowsEveryone => true;
    /// <summary>Whether enemies plan their way through it.</summary>
    protected virtual bool LeadsThrough => !IsStanding;

    /// <summary>The piece that a body of the physics world belongs to, or null.</summary>
    public static WallPiece? Of(GodotObject? body) => body as WallPiece ?? (body as Node)?.GetParent() as WallPiece;

    public override void _EnterTree() => Battlefield.Walls.Add(this);

    public override void _ExitTree()
    {
        base._ExitTree();
        Battlefield.Walls.Remove(this);
    }

    public override void _Ready()
    {
        base._Ready();
        barrierLayer = barrier.CollisionLayer;
        Vector2 size = ((RectangleShape2D)barrierShape.Shape).Size;
        Ground = new Rect2(barrierShape.GlobalPosition - size / 2, size);
        Line = size.X > size.Y ? Ground.GrowIndividual(NeighbourWidth, 0, NeighbourWidth, 0) : Ground.GrowIndividual(0, NeighbourWidth, 0, NeighbourWidth);
        ShowState();
    }

    /// <summary>Call it before the piece enters the scene.</summary>
    /// <param name="damage">The share of its health that is gone already.</param>
    public void SetHealth(float most, float damage)
    {
        maxHealth = most;
        Health = most * (1 - damage);
    }

    /// <summary>For a straight piece, before it enters the scene. In pixels on the map.</summary>
    public void SetLength(float length)
    {
        foreach (Sprite2D picture in stretched)
        {
            Rect2 region = picture.RegionRect;
            // The pictures of a piece that runs away begin at its far end.
            region.Size = isAlong ? new Vector2(region.Size.X, length) : new Vector2(length, region.Size.Y);
            picture.Offset -= isAlong ? new Vector2(0, length) : new Vector2(length / 2, 0);
            picture.RegionRect = region;
        }
        var shape = (RectangleShape2D)barrierShape.Shape;
        shape.Size = isAlong ? new Vector2(shape.Size.X, length) : new Vector2(length, shape.Size.Y);
        if (isAlong)
        {
            Vector2 middle = new(0, -length / 2);
            barrierShape.Position += middle;
            way.Position += middle;
            healthBar.Position += middle;
        }
    }

    public void Repair()
    {
        if (!IsStanding)
        {
            RiseUp();
        }
        Health = maxHealth;
        ShowState();
    }

    public void TakeHit(Hit hit)
    {
        if (!IsStanding)
        {
            return;
        }
        Health = Mathf.Max(Health - hit.Damage, 0);
        ShowState();
        if (!IsStanding)
        {
            breakSound.Play();
        }
    }

    /// <summary>Whether a body of this piece is still where it was: a broken wall and an open door aren't.</summary>
    public virtual bool IsInPlace(Node body) => body != barrier || IsStanding;

    /// <summary>Where somebody at <paramref name="position"/> hits it.</summary>
    public Vector2 ClosestPoint(Vector2 position) => position.Clamp(Ground.Position, Ground.End);

    protected virtual void ShowState()
    {
        bool looksDamaged = IsStanding && damaged is not null && Damage > DamagedShare;
        whole.Visible = IsStanding && !looksDamaged;
        damaged?.Visible = looksDamaged;
        broken.Visible = !IsStanding;
        shadow?.Visible = IsStanding;
        healthBar.Visible = IsStanding && Damage > 0;
        healthBar.Value = Health / maxHealth * 100;
        way.Enabled = LeadsThrough;
        way.EnterCost = IsStanding ? BreakingCost : 0;
        // Deferred: a hit comes from a physics callback, where the physics world can't change.
        barrier.SetDeferred(CollisionObject2D.PropertyName.CollisionLayer, IsStanding ? barrierLayer : 0);
    }
}
