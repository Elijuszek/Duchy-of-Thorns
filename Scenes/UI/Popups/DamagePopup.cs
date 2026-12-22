namespace DuchyOfThorns;

public enum DamagePopupType
{
    Damage,
    Critical,
    Heal,
}

/// <summary>
/// A pooled number that rises from an actor when it is hit or healed.
/// It follows the actor from the effects layer instead of being its child,
/// so it can be reused and is drawn above the actors.
/// </summary>
public partial class DamagePopup : Marker2D, IPoolable
{
    public event RemovedFromSceneEventHandler? RemovedFromScene;

    // Colours of the PopupLabel theme type.
    private static readonly StringName HealColor = "heal_color";
    private static readonly StringName DamageColor = "damage_color";
    private static readonly StringName CriticalColor = "critical_color";
    private static readonly StringName FontColor = "font_color";

    /// <summary>How fast the number drifts away from the actor, in pixels per second.</summary>
    private static readonly Vector2 Drift = new(-10, 0);

    private const float CriticalSize = 1.5f;

    [Export] private Label label = null!;
    private Vector2 startScale;
    private Node2D? target;
    private Vector2 offset;
    private Tween? tween;

    public override void _Ready() => startScale = Scale;

    public void Display(int amount, DamagePopupType type, Node2D target)
    {
        this.target = target;
        offset = Vector2.Up * CharacterSprite.FullHeight;
        GlobalPosition = target.GlobalPosition + offset;
        ResetPhysicsInterpolation();
        label.Text = amount.ToString(CultureInfo.InvariantCulture);
        label.AddThemeColorOverride(FontColor, label.GetThemeColor(type switch
        {
            DamagePopupType.Heal => HealColor,
            DamagePopupType.Critical => CriticalColor,
            _ => DamageColor,
        }));

        Scale = startScale;
        // Animated on physics ticks, like the actor it follows, so physics interpolation keeps them in step.
        tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        tween.SetTrans(Tween.TransitionType.Linear);
        tween.SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "scale", type == DamagePopupType.Critical ? Vector2.One * CriticalSize : Vector2.One, 0.7f);
        tween.Chain().TweenProperty(this, "scale", new Vector2(0.1f, 0.1f), 0.7f).SetDelay(0.3f);
        tween.TweenCallback(Callable.From(RemoveFromScene));
    }

    public override void _PhysicsProcess(double delta)
    {
        if (target is null)
        {
            return;
        }
        // Gone with the actor: a freed player, or a troop returned to its pool.
        if (!IsInstanceValid(target) || !target.IsVisibleInTree())
        {
            RemoveFromScene();
            return;
        }
        offset += Drift * (float)delta;
        GlobalPosition = target.GlobalPosition + offset;
    }

    public void AddToScene() => Show();

    public void RemoveFromScene()
    {
        Hide();
        tween?.Kill();
        target = null;
        RemovedFromScene?.Invoke(this);
    }
}
