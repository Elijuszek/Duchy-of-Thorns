namespace DuchyOfThorns;

/// <summary>
/// A character in the 2D world, at the place of its feet. The picture comes from the
/// <see cref="CharacterRenderer"/>, which also advances the animations.
///
/// It always moves in some way (<see cref="Move"/>), and can do one action on top of that, such as an attack.
/// </summary>
public partial class CharacterSprite : Node2D
{
    /// <summary>World pixels from the feet up to the chest, where weapons are held and hits land.</summary>
    public const float ChestHeight = 48;
    /// <summary>World pixels from the feet to just above the head.</summary>
    public const float FullHeight = 72;

    /// <summary>
    /// The speed in pixels per second that the feet of each clip go back over the ground. The gaits in
    /// ArtSource/build_characters.py have the same numbers, so that no foot slides.
    /// </summary>
    private const float WalkSpeed = 90;
    private const float JogSpeed = 105;
    private const float RunSpeed = 150;
    private const float StepSpeed = 75;
    /// <summary>From these speeds a character jogs and runs.</summary>
    private const float JogFrom = 92;
    private const float RunFrom = 125;
    /// <summary>How fast the figure turns to a new direction, and how fast it does with a weapon that is being aimed.</summary>
    private const float TurnSpeed = 14;
    private const float AimTurnSpeed = 45;
    private const float LegsTurnSpeed = 12;
    /// <summary>
    /// While attacking, the legs go forward to this side of where the figure faces, in radians, and as far as a
    /// quarter turn from there. In other directions they step back. A bow is held with the left side in front.
    /// </summary>
    private const float ForwardSide = 0;
    private const float BowForwardSide = -0.9f;
    /// <summary>Keeps someone who walks right on the edge between the two from changing all the time.</summary>
    private const float StepBackMargin = 0.2f;
    /// <summary>Someone who stands still is only posed every so many draws.</summary>
    private const int IdleSteps = 3;

    /// <summary>How long two steps take at the speed of the clip. Indexed by <see cref="Movement"/>.</summary>
    private static readonly float[] cycleSeconds = [1.57f, 0.8f, 0.9f, 0.667f];

    [Export] private Sprite2D sprite = null!;
    /// <summary>Only there together with the figure, which can have to wait for its outfit.</summary>
    [Export] private Sprite2D shadow = null!;

    private CharacterModel? model;
    private CharacterRenderer? renderer;
    private bool dressed;
    private Movement movement;
    /// <summary>Starts at a random moment, so a group doesn't breathe and step in time.</summary>
    private float movementProgress = Utilities.GetRandomFloat(0, 1);
    private float speed;
    private Vector2 heading = Vector2.Down;
    private float legsTurn;
    private bool stepsBack;
    private int idleStep;
    private StringName? action;
    private float actionTime;
    private float actionDuration;
    private bool actionHeld;
    private int lastAttack;
    private float shownAngle;

    /// <summary>The cell in the texture, or -1 while it isn't drawn.</summary>
    public int Cell { get; private set; } = -1;

    public CharacterLook Look
    {
        get;
        set
        {
            dressed &= field == value;
            field = value;
        }
    } = new();

    public Color TeamColor
    {
        get;
        set
        {
            dressed &= field == value;
            field = value;
        }
    } = CharacterChoices.ClothColors["Blue"];

    /// <summary>How clear the edge in the team colour is, from 0 to 1. Only troops have one, to tell the two sides apart in a battle.</summary>
    public float Accent
    {
        get;
        set
        {
            dressed &= field == value;
            field = value;
        }
    }

    /// <summary>What is held, which decides how it stands, walks and attacks.</summary>
    public WeaponStyle Style
    {
        get;
        set
        {
            idleStep = 0;
            field = value;
        }
    }

    /// <summary>A direction on the screen. The figure turns to it smoothly.</summary>
    public Vector2 Facing { get; set; } = Vector2.Down;

    public override void _EnterTree()
    {
        renderer = CharacterRenderer.Current;
        renderer?.Add(this);
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(renderer))
        {
            renderer?.Remove(this);
        }
        renderer = null;
    }

    /// <summary>
    /// Wears something else for good. What it wore is thrown away, and the new outfit is made in peace, before it is seen.
    /// </summary>
    public void ChangeInto(CharacterLook look)
    {
        if (look == Look)
        {
            return;
        }
        renderer?.Meshes.Forget(Look);
        Look = look;
        renderer?.Prepare(this);
    }

    /// <summary>Called by the renderer.</summary>
    public void ShowCell(int cell, CharacterModel model, Texture2D texture, Rect2 region)
    {
        Cell = cell;
        this.model = model;
        dressed = false;
        shownAngle = Facing.Angle();
        sprite.Texture = texture;
        sprite.RegionRect = region;
        sprite.Show();
        shadow.Show();
    }

    /// <summary>Called by the renderer.</summary>
    public void HideCell()
    {
        Cell = -1;
        model = null;
        sprite.Hide();
        shadow.Hide();
    }

    /// <summary>Stands still, walks, jogs or runs, depending on the speed in pixels per second.</summary>
    /// <param name="direction">Where it goes, on the screen. During an attack that can be another way than it faces.</param>
    public void Move(float pixelsPerSecond, Vector2 direction = default)
    {
        speed = pixelsPerSecond;
        heading = direction == Vector2.Zero ? Facing : direction;
        Movement next = speed switch
        {
            < 1 => Movement.IDLE,
            < JogFrom => Movement.WALK,
            < RunFrom => Movement.JOG,
            _ => Movement.RUN,
        };
        if (next != movement)
        {
            movement = next;
            idleStep = 0;
        }
    }

    /// <summary>Does something once, in a number of seconds. When held, it stays in the last pose until something else starts.</summary>
    public void Play(StringName clip, float duration, bool held = false)
    {
        action = clip;
        actionTime = 0;
        actionDuration = duration;
        actionHeld = held;
    }

    /// <summary>Plays one of the attacks of the weapon, never the same one twice in a row.</summary>
    public void PlayAttack(float duration)
    {
        StringName[] attacks = CharacterAnimations.AttacksOf(Style);
        lastAttack = attacks.Length == 1 ? 0 : (lastAttack + Utilities.GetRandomInt(1, attacks.Length)) % attacks.Length;
        Play(attacks[lastAttack], duration, held: Style is WeaponStyle.BOW or WeaponStyle.STAFF);
    }

    public bool IsActing => action is not null;

    public void StopAction()
    {
        action = null;
        idleStep = 0;
    }

    /// <summary>Moves the animation on and poses the figure. Returns true when it looks different than before.</summary>
    public bool Advance(float seconds)
    {
        bool walksInAction = action is not null && movement != Movement.IDLE && action != CharacterAnimations.Death;
        float rate = movement switch
        {
            Movement.WALK => speed / (walksInAction ? StepSpeed : WalkSpeed),
            Movement.JOG => speed / JogSpeed,
            Movement.RUN => speed / RunSpeed,
            _ => 1,
        } * Hurry;
        movementProgress = Mathf.PosMod(movementProgress + seconds * (walksInAction && stepsBack ? -rate : rate) / cycleSeconds[(int)movement], 1);
        if (action is not null)
        {
            actionTime += seconds;
            if (actionTime >= actionDuration && !actionHeld)
            {
                StopAction();
            }
        }
        if (model is null)
        {
            return false;
        }

        float wanted = Facing.Angle();
        bool turning = Mathf.Abs(Mathf.AngleDifference(shownAngle, wanted)) > 0.01f;
        shownAngle = Mathf.LerpAngle(shownAngle, wanted, 1 - Mathf.Exp(-(IsAiming ? AimTurnSpeed : TurnSpeed) * seconds));
        bool dressing = !dressed;
        if (dressing)
        {
            dressed = true;
            model.Dress(renderer!.Meshes.Get(Look), TeamColor, Accent);
        }
        if (action is null && movement == Movement.IDLE && !turning && !dressing && idleStep++ % IdleSteps != 0)
        {
            return false;
        }

        model.Face(Vector2.FromAngle(shownAngle));
        TurnLegs(walksInAction, seconds);
        if (action is null)
        {
            model.Pose(CharacterAnimations.Of(Style, movement), movementProgress);
            return true;
        }
        float progress = Mathf.Min(actionTime / actionDuration, 1);
        if (walksInAction)
        {
            StringName steps = movement == Movement.WALK ? CharacterAnimations.Step : CharacterAnimations.Of(Style, movement);
            model.PoseWalking(steps, movementProgress, legsTurn, action, progress);
        }
        else
        {
            model.Pose(action, progress);
        }
        return true;
    }

    /// <summary>
    /// How much faster the steps are up and down the screen, where the same speed is further on the ground. Only the root
    /// of that: with all of it no foot would slide there either, but the legs would go half as fast again.
    /// </summary>
    private float Hurry => movement == Movement.IDLE ? 1 : Mathf.Sqrt((heading.Normalized() / new Vector2(1, CharacterRenderer.GroundScale)).Length());

    /// <summary>True while a drawn bow or raised staff waits for the shot.</summary>
    private bool IsAiming => action is not null && actionHeld && Style is WeaponStyle.BOW or WeaponStyle.STAFF;

    /// <summary>Turns the legs to where it goes while the rest of the body faces something else.</summary>
    private void TurnLegs(bool walksInAction, float seconds)
    {
        if (!walksInAction)
        {
            legsTurn = 0;
            stepsBack = false;
            return;
        }
        float turn = Mathf.AngleDifference(CharacterModel.GroundAngle(Vector2.FromAngle(shownAngle)), CharacterModel.GroundAngle(heading));
        float side = Style == WeaponStyle.BOW ? BowForwardSide : ForwardSide;
        stepsBack = Mathf.Abs(Mathf.AngleDifference(side, turn)) > Mathf.Pi / 2 + (stepsBack ? -StepBackMargin : StepBackMargin);
        legsTurn = Mathf.LerpAngle(legsTurn, stepsBack ? turn + Mathf.Pi : turn, 1 - Mathf.Exp(-LegsTurnSpeed * seconds));
    }
}
