namespace DuchyOfThorns;

/// <summary>
/// Volumes, keys and credits, each on a tab. The volumes are saved when the screen is closed; the rest is saved at once by
/// <see cref="Controls"/>. It is part of the title and pause screens, which open it by connecting a button to its show method.
/// </summary>
public partial class SettingsScreen : CanvasLayer
{
    public const string SettingsPath = "user://settings.cfg";

    [Export] private VolumeSlider master = null!;
    [Export] private VolumeSlider music = null!;
    [Export] private VolumeSlider ambient = null!;
    [Export] private VolumeSlider effects = null!;
    [Export] private TabContainer tabs = null!;
    [Export] private Control controlsPage = null!;
    [Export] private CheckBox buttonsBox = null!;
    [Export] private CheckBox talkBox = null!;
    [Export] private Label licenseLabel = null!;
    [Export] private AudioStreamPlayer click = null!;

    public override void _Ready()
    {
        LoadData();
        // On a phone everything is on the screen.
        tabs.SetTabHidden(tabs.GetTabIdxFromControl(controlsPage), OS.HasFeature("mobile"));
        buttonsBox.SetPressedNoSignal(Controls.WantsButtons);
        talkBox.SetPressedNoSignal(Controls.WantsTalkButton);
        licenseLabel.Text = Engine.GetLicenseText();
    }

    /// <summary>Handled here, so what is behind it stays open.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && @event.IsActionPressed(InputActions.Pause))
        {
            GetViewport().SetInputAsHandled();
            click.Play();
            Close();
        }
    }

    private void Close()
    {
        SaveData();
        Hide();
    }

    private void ShowButtonsToggled(bool on)
    {
        click.Play();
        Controls.ChooseButtons(on, Controls.WantsTalkButton);
    }

    private void ShowTalkButtonToggled(bool on)
    {
        click.Play();
        Controls.ChooseButtons(Controls.WantsButtons, on);
    }

    private void ResetButtonPressed() => Controls.ResetKeys();

    private void SaveData()
    {
        using var config = new ConfigFile();
        // The file also has the keys. It may not exist yet.
        config.Load(SettingsPath);
        config.SetValue("Audio", "MasterVolume", master.Value);
        config.SetValue("Audio", "MusicVolume", music.Value);
        config.SetValue("Audio", "AmbientVolume", ambient.Value);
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
        // Newer than the others, so an older file doesn't have it.
        ambient.Value = (double)config.GetValue("Audio", "AmbientVolume", ambient.Value);
        effects.Value = (double)config.GetValue("Audio", "EffectsVolume");
    }
}
