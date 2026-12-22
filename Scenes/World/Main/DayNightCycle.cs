namespace DuchyOfThorns;

/// <summary>
/// TODO: Background sounds should change according to the time of day
/// Class for day/night cycle functionality.
/// The DayNightCycle animation is 24 s long, one second per hour. It plays on its own, sped up or
/// slowed down so a whole day lasts <see cref="dayLength"/> seconds, so nothing runs per frame here.
/// Its method keys call <see cref="UpdateNightSounds"/> at dusk and dawn.
/// </summary>
public partial class DayNightCycle : CanvasModulate
{
    private const float HoursPerDay = 24;
    private const float NightStartHour = 20;
    private const float NightEndHour = 6;
    private static readonly StringName daylightParameter = "daylight";

    [Export] private float startTime = 30;
    [Export] private int dayLength = 720; // 30s = 1h
    [Export] private bool active = true;
    [Export] private AnimationPlayer animationPlayer = null!;
    [Export] private AudioStreamPlayer? nightSounds;

    /// <summary>Seconds into the day, from 0 to the day length.</summary>
    public float Time
    {
        get => (float)animationPlayer.CurrentAnimationPosition / HoursPerDay * dayLength;
        set
        {
            animationPlayer.Seek(Mathf.Remap(Mathf.PosMod(value, dayLength), 0, dayLength, 0, HoursPerDay), true);
            // Seeking skips the method keys, so set the sounds for the new time directly.
            UpdateNightSounds();
            UpdateDaylight();
        }
    }

    public override void _Ready()
    {
        animationPlayer.Play(AnimationNames.DayNightCycle, customSpeed: active ? HoursPerDay / dayLength : 0);
        Time = startTime;
    }

    /// <summary>
    /// Tells the shaders how bright the day is, for the reflections on metal. Called by a timer, as it changes slowly.
    /// </summary>
    public void UpdateDaylight() =>
        RenderingServer.GlobalShaderParameterSet(daylightParameter, Mathf.Clamp(Mathf.Remap(Color.Luminance, 0.3f, 0.9f, 0, 1), 0.06f, 1));

    /// <summary>Plays the night sounds between dusk and dawn. Called by the animation's method keys.</summary>
    public void UpdateNightSounds()
    {
        if (nightSounds is null)
        {
            return;
        }
        double hour = animationPlayer.CurrentAnimationPosition;
        bool night = hour >= NightStartHour || hour <= NightEndHour;
        if (night && !nightSounds.Playing)
        {
            nightSounds.Play();
        }
        else if (!night)
        {
            nightSounds.Stop();
        }
    }
}
