namespace DuchyOfThorns;

/// <summary>
/// Class for day/night cycle functionality.
/// The DayNightCycle animation is 24 s long, one second per hour. It plays on its own, sped up or
/// slowed down so a whole day lasts <see cref="dayLength"/> seconds, so nothing runs per frame here.
/// Its method keys call <see cref="UpdateNight"/> at dusk and dawn.
/// </summary>
public partial class DayNightCycle : CanvasModulate
{
    /// <summary>Night fell or ended; see <see cref="IsNight"/>.</summary>
    [Signal] public delegate void NightChangedEventHandler();

    private const float HoursPerDay = 24;
    private const float NightStartHour = 20;
    private const float NightEndHour = 6;
    private static readonly StringName daylightParameter = "daylight";

    [Export] private float startTime = 30;
    [Export] private int dayLength = 720; // 30s = 1h
    [Export] private bool active = true;
    [Export] private AnimationPlayer animationPlayer = null!;
    [Export] private NightSounds? nightSounds;

    /// <summary>That of the map, or null in a menu.</summary>
    public static DayNightCycle? Current { get; private set; }

    public bool IsNight { get; private set; }

    /// <summary>Seconds into the day, from 0 to the day length.</summary>
    public float Time
    {
        get => (float)animationPlayer.CurrentAnimationPosition / HoursPerDay * dayLength;
        set
        {
            animationPlayer.Seek(Mathf.Remap(Mathf.PosMod(value, dayLength), 0, dayLength, 0, HoursPerDay), true);
            // Seeking skips the method keys, so check the new time directly.
            UpdateNight();
            UpdateDaylight();
        }
    }

    public override void _EnterTree() => Current = this;

    public override void _ExitTree()
    {
        if (Current == this)
        {
            Current = null;
        }
    }

    public override void _Ready()
    {
        animationPlayer.Play(AnimationNames.DayNightCycle, customSpeed: active ? HoursPerDay / dayLength : 0);
        Time = startTime;
        // A map that starts at night has everything lit in its first picture.
        LightFires(true);
    }

    /// <summary>Those that enter the map later look at <see cref="IsNight"/> themselves.</summary>
    private void LightFires(bool atOnce) => GetTree().CallGroup(NightLight.Group, nameof(NightLight.SetLit), IsNight, atOnce);

    /// <summary>
    /// Tells the shaders how bright the day is, for the reflections on metal. Called by a timer, as it changes slowly.
    /// </summary>
    public void UpdateDaylight() =>
        RenderingServer.GlobalShaderParameterSet(daylightParameter, Mathf.Clamp(Mathf.Remap(Color.Luminance, 0.3f, 0.9f, 0, 1), 0.06f, 1));

    /// <summary>Checks if it is night, and plays the night sounds then. Called by the animation's method keys.</summary>
    public void UpdateNight()
    {
        double hour = animationPlayer.CurrentAnimationPosition;
        bool night = hour >= NightStartHour || hour < NightEndHour;
        if (night == IsNight)
        {
            return;
        }
        IsNight = night;
        if (night)
        {
            nightSounds?.Begin();
        }
        else
        {
            nightSounds?.End();
        }
        LightFires(false);
        EmitSignalNightChanged();
    }
}
