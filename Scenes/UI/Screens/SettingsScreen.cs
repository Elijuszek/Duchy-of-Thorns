namespace DuchyOfThorns;

/// <summary>
/// Volume settings, saved when the screen is closed, and the way to the keys. Those are saved by <see cref="Controls"/>. It is part of the title and pause screens,
/// which open it by connecting a button to its show method.
/// </summary>
public partial class SettingsScreen : CanvasLayer
{
    public const string SettingsPath = "user://settings.cfg";

    [Export] private VolumeSlider master = null!;
    [Export] private VolumeSlider music = null!;
    [Export] private VolumeSlider effects = null!;
    [Export] private Button controlsButton = null!;

    public override void _Ready()
    {
        LoadData();
        // On a phone everything is on the screen.
        controlsButton.Visible = !OS.HasFeature("mobile");
    }

    private void SaveData()
    {
        using var config = new ConfigFile();
        // The file also has the keys. It may not exist yet.
        config.Load(SettingsPath);
        config.SetValue("Audio", "MasterVolume", master.Value);
        config.SetValue("Audio", "MusicVolume", music.Value);
        config.SetValue("Audio", "EffectsVolume", effects.Value);
        config.Save(SettingsPath);
    }

    private void LoadData()
    {
        using var config = new ConfigFile();
        if (config.Load(SettingsPath) != Error.Ok || !config.HasSection("Audio"))
        {
            return;
        }
        master.Value = (double)config.GetValue("Audio", "MasterVolume");
        music.Value = (double)config.GetValue("Audio", "MusicVolume");
        effects.Value = (double)config.GetValue("Audio", "EffectsVolume");
    }
}
