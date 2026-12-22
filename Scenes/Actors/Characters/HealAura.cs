namespace DuchyOfThorns;

/// <summary>
/// A green glow around someone who gets health back, with small crosses that rise from the ground.
/// </summary>
public partial class HealAura : Node2D
{
    /// <summary>The children of this node are the crosses.</summary>
    [Export] private Node2D crosses = null!;
    [Export] private Node2D ring = null!;

    /// <summary>Longer than the time between two bits of health, so it glows on while healing goes on.</summary>
    private const float GlowSeconds = 0.35f;
    private const float FadeSeconds = 0.35f;
    private const float RisesPerSecond = 0.9f;
    private const float RiseHeight = 62;
    private const float Width = 17;
    private const float PulsesPerSecond = 1.6f;

    private float left;
    private float time;
    private Vector2 ringScale;

    public override void _Ready()
    {
        ringScale = ring.Scale;
        Stop();
    }

    public void Glow()
    {
        left = GlowSeconds + FadeSeconds;
        Show();
        SetProcess(true);
    }

    private void Stop()
    {
        left = 0;
        Hide();
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        left -= (float)delta;
        if (left <= 0)
        {
            Stop();
            return;
        }
        time += (float)delta;
        float alpha = Mathf.MoveToward(Modulate.A, left < FadeSeconds ? 0 : 1, (float)delta / FadeSeconds);
        Modulate = Modulate with { A = alpha };
        ring.Scale = ringScale * (1 + 0.08f * Mathf.Sin(time * PulsesPerSecond * Mathf.Tau));
        int count = crosses.GetChildCount();
        for (int i = 0; i < count; i++)
        {
            Node2D cross = crosses.GetChild<Node2D>(i);
            float rise = (time * RisesPerSecond + (float)i / count) % 1;
            cross.Position = new Vector2(Mathf.Sin(i * 2.4f) * Width, -rise * RiseHeight);
            // Appears at the ground and is gone at the top.
            cross.Modulate = cross.Modulate with { A = Mathf.Sin(rise * Mathf.Pi) };
        }
    }
}
