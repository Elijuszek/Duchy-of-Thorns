namespace DuchyOfThorns;

/// <summary>
/// Points from the edge of the screen to where enemies are about to arrive, or down at that place when it is
/// on the screen. Its place depends on the camera, so unlike other UI it is set here.
/// </summary>
public partial class AttackArrow : Control
{
    private static readonly StringName WarnAnimation = "Warn";

    [Export] private AnimationPlayer animationPlayer = null!;
    /// <summary>The part that turns.</summary>
    [Export] private Control pointer = null!;
    /// <summary>How far it stays from the edges of the screen.</summary>
    [Export] private float edgeDistance = 56;

    private Vector2 target;

    public override void _Ready() => SetProcess(false);

    /// <summary>Shows it for some seconds. The animation hides it at its end.</summary>
    public void Warn(Vector2 worldPosition, float seconds)
    {
        target = worldPosition;
        animationPlayer.Stop();
        animationPlayer.Play(WarnAnimation, customSpeed: (float)animationPlayer.GetAnimation(WarnAnimation).Length / seconds);
        Show();
        Follow();
    }

    private void FollowWhileVisible() => SetProcess(Visible);

    public override void _Process(double delta) => Follow();

    private void Follow()
    {
        Rect2 area = GetParentControl().GetGlobalRect().Grow(-edgeDistance);
        Vector2 place = GetViewport().GetCanvasTransform() * target;
        if (area.HasPoint(place))
        {
            GlobalPosition = place + Vector2.Up * edgeDistance;
            pointer.Rotation = Mathf.Pi / 2;
            return;
        }
        Vector2 center = area.GetCenter();
        Vector2 way = place - center;
        float reach = Mathf.Min(area.Size.X / 2 / Mathf.Max(Mathf.Abs(way.X), 1), area.Size.Y / 2 / Mathf.Max(Mathf.Abs(way.Y), 1));
        GlobalPosition = center + way * reach;
        pointer.Rotation = way.Angle();
    }
}
