namespace DuchyOfThorns;

/// <summary>
/// Stars that circle above the head of someone who is stunned, or around a shot that stuns. The children of this node are the stars.
/// </summary>
public partial class StunStars : Node2D
{
    /// <summary>Half the width and height of the circle, which is seen at an angle.</summary>
    private static readonly Vector2 Radius = new(14, 5);
    private const float TurnsPerSecond = 0.9f;

    /// <summary>For a shot: they always circle, and stay level however it is turned.</summary>
    [Export] private bool onShot;
    /// <summary>Only for a shot; otherwise the scale of the node counts.</summary>
    [Export] private float shotScale = 0.6f;

    private float turn;

    public override void _Ready()
    {
        if (!onShot)
        {
            Stop();
        }
    }

    public void Start()
    {
        Show();
        SetProcess(true);
    }

    public void Stop()
    {
        Hide();
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        if (onShot)
        {
            if (!IsVisibleInTree())
            {
                return;
            }
            Transform2D shot = GetParent<Node2D>().GlobalTransform with { Origin = Vector2.Zero };
            Transform = shot.AffineInverse() * Transform2D.Identity.Scaled(Vector2.One * shotScale);
        }
        turn = (turn + (float)delta * TurnsPerSecond) % 1;
        int count = GetChildCount();
        for (int i = 0; i < count; i++)
        {
            GetChild<Node2D>(i).Position = Vector2.FromAngle((turn + (float)i / count) * Mathf.Tau) * Radius;
        }
    }
}
