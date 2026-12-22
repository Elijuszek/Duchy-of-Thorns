namespace DuchyOfThorns;

/// <summary>
/// The main menu, in front of a random painting.
/// </summary>
public partial class TitleScreen : Control
{
    [Export] private Button loadGameButton = null!;
    [Export] private TextureRect painting = null!;
    /// <summary>Paths, not textures, so only the painting that is shown gets loaded.</summary>
    [Export(PropertyHint.File, "*.png,*.jpg")] private string[] paintings = [];

    public override void _Ready()
    {
        loadGameButton.Disabled = !SaveSystem.HasSave;
        painting.Texture = ResourceLoader.Load<Texture2D>(paintings[Random.Shared.Next(paintings.Length)]);
        // A menu only needs a new frame when something on it changes.
        OS.LowProcessorUsageMode = true;
    }

    public override void _ExitTree() => OS.LowProcessorUsageMode = false;

    /// <summary>Called by the class screen, which the new game button opens.</summary>
    private void ClassChosen(int type) => SceneChanger.Instance.ChangeScene(
        ScenePaths.DefendWorld, new WorldStart.NewGame((DamageType)type), SceneChanger.MenuTransitionSpeed);
    private void LoadGameButtonPressed() => SceneChanger.Instance.LoadSavedGame(SceneChanger.MenuTransitionSpeed);
    private void QuitGameButtonPressed() => GetTree().Quit();
}
