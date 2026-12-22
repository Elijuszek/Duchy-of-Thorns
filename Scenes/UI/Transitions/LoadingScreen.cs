namespace DuchyOfThorns;

/// <summary>
/// Covers the screen while <see cref="SceneChanger"/> loads the next scene. It frees itself after <see cref="Leave"/>.
/// </summary>
public partial class LoadingScreen : CanvasLayer
{
    /// <summary>The bar never jumps: it fills at most this much each second.</summary>
    private const double FillSpeed = 2.5;
    /// <summary>The painting of the last time, so the same one doesn't come twice in a row.</summary>
    private static int lastPainting = -1;

    /// <summary>The screen is covered, and was shown long enough to be seen; the scene can be swapped now.</summary>
    [Signal] public delegate void ScreenCoveredEventHandler();

    [Export] private AnimationPlayer animation = null!;
    /// <summary>Where the painting goes.</summary>
    [Export] private Control place = null!;
    [Export] private ProgressBar bar = null!;
    /// <summary>Paths, not scenes, so only the painting that is shown gets loaded.</summary>
    [Export(PropertyHint.File, "*.tscn")] private string[] paintings = [];

    /// <summary>How much is loaded, from 0 to 1.</summary>
    public double Progress { get; set; }

    public bool IsBarFull => bar.Value >= bar.MaxValue;

    public override void _Ready()
    {
        int next = Random.Shared.Next(paintings.Length);
        if (next == lastPainting)
        {
            next = (next + 1) % paintings.Length;
        }
        lastPainting = next;
        place.AddChild(ResourceLoader.Load<PackedScene>(paintings[next]).Instantiate());
        // A menu below may have turned this on, and here everything moves.
        OS.LowProcessorUsageMode = false;
    }

    public override void _Process(double delta) =>
        bar.Value = Mathf.MoveToward(bar.Value, Progress * bar.MaxValue, FillSpeed * bar.MaxValue * delta);

    /// <summary>Nothing behind this screen may react, such as a pause menu to its key.</summary>
    public override void _Input(InputEvent @event) => GetViewport().SetInputAsHandled();

    /// <summary>Called by the animation.</summary>
    private void HoldCovered() => EmitSignalScreenCovered();

    /// <summary>Fades away, and shows what is behind it.</summary>
    public void Leave() => animation.Play(AnimationNames.LoadingLeave);
}
