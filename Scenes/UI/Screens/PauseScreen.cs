namespace DuchyOfThorns;

/// <summary>
/// Pauses the game for as long as it is open.
/// </summary>
public partial class PauseScreen : CanvasLayer
{
    [Export] private Button loadGameButton = null!;
    [Export] private AudioStreamPlayer click = null!;
    [Export] private CanvasLayer settings = null!;

    public override void _Ready()
    {
        GetTree().Paused = true;
        // The game is paused behind the menu, so frames only need drawing when the menu changes.
        OS.LowProcessorUsageMode = true;
        loadGameButton.Disabled = !SaveSystem.HasSave;
    }

    public override void _ExitTree()
    {
        // Once resumed this screen only waits for its click sound, and another pause screen may be open.
        if (Visible)
        {
            OS.LowProcessorUsageMode = false;
        }
    }

    /// <summary>The key that opened it also closes it.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && !settings.Visible && @event.IsActionPressed(InputActions.Pause))
        {
            GetViewport().SetInputAsHandled();
            click.Play();
            ResumeButtonPressed();
        }
    }

    private void ResumeButtonPressed()
    {
        GetTree().Paused = false;
        OS.LowProcessorUsageMode = false;
        Hide();
        click.Finished += QueueFree;
    }

    private void LoadGameButtonPressed() => SceneChanger.Instance.LoadSavedGame();
    private void MainMenuButtonPressed()
    {
        (GetParent() as World)?.SaveProgress();
        SceneChanger.Instance.ChangeScene(ScenePaths.TitleScreen, transitionSpeed: SceneChanger.MenuTransitionSpeed);
    }
}
