namespace DuchyOfThorns;

/// <summary>
/// Shows that the game is being saved: a quill writes on a scroll, which is closed with a seal.
/// Writing takes only a moment, so the animation always plays to its end. A message appears when it failed.
/// </summary>
public partial class SaveIndicator : CanvasLayer
{
    private static readonly StringName WriteAnimation = "Write";
    private static readonly StringName FailAnimation = "Fail";

    [Export] private AnimationPlayer animationPlayer = null!;

    public override void _EnterTree()
    {
        SaveSystem.Started += ShowSaving;
        SaveSystem.Failed += ShowFailure;
    }

    /// <summary>The save system outlives this scene.</summary>
    public override void _ExitTree()
    {
        SaveSystem.Started -= ShowSaving;
        SaveSystem.Failed -= ShowFailure;
    }

    private void ShowSaving() => animationPlayer.Play(WriteAnimation);
    private void ShowFailure() => animationPlayer.Play(FailAnimation);
}
