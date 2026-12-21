namespace DuchyOfThorns;

/// <summary>
/// Pixelates the screen to black and back, covering a scene change made by <see cref="SceneChanger"/>.
/// It holds on the black screen until <see cref="Reveal"/> is called, so a scene that takes
/// longer to load never shows half-way through the transition. It frees itself when done.
/// </summary>
public partial class PixelationTransition : CanvasLayer
{
    /// <summary>The screen is fully covered; the scene can be swapped now.</summary>
    [Signal] public delegate void ScreenCoveredEventHandler();

    [Export] private AnimationPlayer transition = null!;
    /// <summary>Fires when the PixelateInOut animation reaches its black frame (1 s in at speed 1).</summary>
    [Export] private Timer timer = null!;
    private float speed = 1;

    public void PlayInOut(float speed)
    {
        this.speed = speed;
        transition.SpeedScale = speed;
        timer.WaitTime /= speed;
        timer.Start();
        transition.Play(AnimationNames.PixelateInOut);
    }

    /// <summary>Plays the rest of the transition, revealing the new scene.</summary>
    public void Reveal() => transition.SpeedScale = speed;

    private void TimerTimeout()
    {
        transition.SpeedScale = 0;
        EmitSignalScreenCovered();
    }
}
