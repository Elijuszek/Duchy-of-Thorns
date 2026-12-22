namespace DuchyOfThorns;

/// <summary>
/// A character for the look test. It walks around and swings its sword, or follows the player's input.
/// It is drawn from the shared <see cref="CharacterAtlas"/>, or from a <see cref="SpriteSheet"/> to compare.
/// </summary>
public partial class LookTestCharacter : Node2D
{
    public static readonly StringName Idle = "Idle";
    public static readonly StringName Walk = "Walk";
    public static readonly StringName Swing = "SwordSwing";

    private const float Speed = 85;
    private const float TurnSpeed = 14;

    [Export] private Sprite2D sprite = null!;

    private CharacterAtlas? atlas;
    private HumanModel? model;
    private SpriteSheet? sheet;
    private int cell = -1;
    private StringName animation = Idle;
    private double animationTime;
    private double animationLength = 1;
    private double untilDecision;
    private Vector2 direction;
    private Vector2 facing = Vector2.Down;

    public Rect2 Area { get; set; }
    public bool Controlled { get; set; }
    public Color TeamColor { get; set; }

    public bool Armoured
    {
        get;
        set
        {
            field = value;
            if (model is not null)
            {
                model.Armoured = value;
            }
        }
    }

    public void ShowFrom(CharacterAtlas source)
    {
        Release();
        cell = source.Add(out model);
        if (model is null)
        {
            return;
        }
        atlas = source;
        model.SetTeamColor(TeamColor);
        model.Armoured = Armoured;
        sprite.Texture = source.GetTexture();
        sprite.RegionRect = source.Region(cell);
        SetDetail(source.Detail);
    }

    public void ShowFrom(SpriteSheet source, int detail)
    {
        Release();
        sheet = source;
        sprite.Texture = source.Texture;
        SetDetail(detail);
    }

    /// <summary>Gives the cell in the atlas back.</summary>
    public void Release()
    {
        if (cell >= 0)
        {
            atlas?.Remove(cell);
        }
        cell = -1;
        model = null;
        sheet = null;
        atlas = null;
    }

    private void SetDetail(int detail)
    {
        sprite.Scale = Vector2.One / detail;
        sprite.TextureFilter = detail > 1 ? TextureFilterEnum.Linear : TextureFilterEnum.Nearest;
    }

    public void Attack()
    {
        if (animation != Swing)
        {
            Play(Swing);
        }
    }

    public override void _Process(double delta)
    {
        Decide(delta);
        animationTime += delta;
        if (animationTime >= animationLength)
        {
            animationTime %= animationLength;
            if (animation == Swing)
            {
                Play(Idle);
            }
        }
        if (animation != Swing)
        {
            StringName wanted = direction == Vector2.Zero ? Idle : Walk;
            if (wanted != animation)
            {
                Play(wanted);
            }
            Position = (Position + direction * Speed * (float)delta).Clamp(Area.Position, Area.End);
        }
        if (direction != Vector2.Zero)
        {
            float turned = Mathf.LerpAngle(facing.Angle(), direction.Angle(), 1 - Mathf.Exp(-TurnSpeed * (float)delta));
            facing = Vector2.FromAngle(turned);
        }
        if (sheet is not null)
        {
            sprite.RegionRect = sheet.Region(animation, animationTime / animationLength, facing);
        }
    }

    /// <summary>Moves the bones to the current moment. Called when the atlas is about to be drawn.</summary>
    public void UpdateModel()
    {
        if (model is null)
        {
            return;
        }
        model.Face(facing);
        model.Pose(animation, animationTime);
    }

    private void Play(StringName name)
    {
        animation = name;
        animationTime = 0;
        animationLength = LookTest.AnimationLengths[name];
    }

    private void Decide(double delta)
    {
        if (Controlled)
        {
            direction = Input.GetVector(InputActions.Left, InputActions.Right, InputActions.Up, InputActions.Down);
            return;
        }
        untilDecision -= delta;
        if (untilDecision > 0)
        {
            return;
        }
        untilDecision = GD.RandRange(0.7, 2.2);
        direction = GD.Randf() < 0.65f ? Vector2.FromAngle(GD.Randf() * Mathf.Tau) : Vector2.Zero;
        if (GD.Randf() < 0.45f)
        {
            Attack();
        }
    }
}
