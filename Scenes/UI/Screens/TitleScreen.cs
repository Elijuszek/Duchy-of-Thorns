namespace DuchyOfThorns;

/// <summary>
/// The main menu, in front of a random living painting.
/// </summary>
public partial class TitleScreen : Control
{
    [Export] private Button loadGameButton = null!;

    public override void _Ready() => loadGameButton.Disabled = !SaveSystem.HasSave;

    /// <summary>Called by the class screen, which the new game button opens.</summary>
    private void ClassChosen(int type) => SceneChanger.Instance.ChangeScene(
        ScenePaths.DefendWorld, new WorldStart.NewGame((DamageType)type));
    private void LoadGameButtonPressed() => SceneChanger.Instance.LoadSavedGame();
    private void QuitGameButtonPressed() => GetTree().Quit();
}
