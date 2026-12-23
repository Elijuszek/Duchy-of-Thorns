namespace DuchyOfThorns;

/// <summary>
/// The sound of the night. It comes and goes slowly, and in between it is sometimes louder and sometimes softer, like wind.
/// A tween does that, so nothing runs per frame here.
/// </summary>
public partial class NightSounds : AudioStreamPlayer
{
    /// <summary>Its volume moves between these; 1 is that of the file.</summary>
    [Export] private float softest = 0.4f;
    [Export] private float loudest = 1.1f;
    /// <summary>How long one change of the volume takes, in seconds.</summary>
    [Export] private float shortestChange = 6;
    [Export] private float longestChange = 16;
    [Export] private float fadeSeconds = 4;

    private Tween? change;

    /// <summary>Night falls.</summary>
    public void Begin()
    {
        if (!Playing)
        {
            VolumeLinear = 0;
            Play();
        }
        ChangeTo((softest + loudest) / 2, fadeSeconds).TweenCallback(Callable.From(Drift));
    }

    /// <summary>The day breaks.</summary>
    public void End() => ChangeTo(0, fadeSeconds).TweenCallback(Callable.From(Stop));

    /// <summary>Goes to the other half of its range each time, so that every change can be heard.</summary>
    private void Drift()
    {
        float middle = (softest + loudest) / 2;
        float next = VolumeLinear < middle ? Utilities.GetRandomFloat(middle, loudest) : Utilities.GetRandomFloat(softest, middle);
        ChangeTo(next, Utilities.GetRandomFloat(shortestChange, longestChange)).TweenCallback(Callable.From(Drift));
    }

    private Tween ChangeTo(float volume, float seconds)
    {
        change?.Kill();
        change = CreateTween();
        change.TweenProperty(this, "volume_linear", volume, seconds).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        return change;
    }
}
