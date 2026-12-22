namespace DuchyOfThorns;

/// <summary>
/// Covers the screen while <see cref="SceneChanger"/> loads the next scene. It frees itself after <see cref="Leave"/>.
/// </summary>
public partial class LoadingScreen : CanvasLayer
{
    /// <summary>The bar never jumps: it fills at most this much each second.</summary>
    private const float FillSpeed = 2.5f;

    /// <summary>The screen is covered, and was shown long enough to be seen; the scene can be swapped now.</summary>
    [Signal] public delegate void ScreenCoveredEventHandler();

    [Export] private AnimationPlayer animation = null!;
    [Export] private RandomPainting painting = null!;
    [Export] private LoadingBar bar = null!;
    [Export] private Label label = null!;

    private int shownPercent = -1;

    /// <summary>How much is loaded, from 0 to 1.</summary>
    public double Progress { get; set; }

    public bool IsBarFull => bar.Value >= 1;

    public override void _Ready()
    {
        bar.Dress(painting.Shown);
        // A menu below may have turned this on, and here everything moves.
        OS.LowProcessorUsageMode = false;
    }

    public override void _Process(double delta)
    {
        bar.Value = Mathf.MoveToward(bar.Value, (float)Progress, FillSpeed * (float)delta);
        int percent = Mathf.FloorToInt(bar.Value * 100);
        if (percent != shownPercent)
        {
            shownPercent = percent;
            label.Text = $"Loading {percent}%";
        }
    }

    /// <summary>Nothing behind this screen may react, such as a pause menu to its key.</summary>
    public override void _Input(InputEvent @event) => GetViewport().SetInputAsHandled();

    /// <summary>Called by the animation.</summary>
    private void HoldCovered() => EmitSignalScreenCovered();

    /// <summary>Fades away, and shows what is behind it.</summary>
    public void Leave() => animation.Play(AnimationNames.LoadingLeave);
}
