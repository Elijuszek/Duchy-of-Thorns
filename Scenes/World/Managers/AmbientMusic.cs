namespace DuchyOfThorns;

/// <summary>
/// Now and then plays a random track that suits the moment, with silence in between. A track fades in and out,
/// and fades away early when the moment it was for is over. Everything waits on a timer or a tween, so nothing
/// runs per frame here. It goes on while the game is paused, so opening a shop doesn't cut the music off.
/// </summary>
public partial class AmbientMusic : Node
{
    [Export] private AmbientTrack[] tracks = [];
    /// <summary>The silence before each chance of music lasts a random time between these, in seconds.</summary>
    [Export] private float minSilence = 15;
    [Export] private float maxSilence = 60;
    /// <summary>The chance that a track plays after a silence. If not, another silence follows.</summary>
    [Export(PropertyHint.Range, "0,1")] private float playChance = 0.65f;
    [Export] private float fadeInSeconds = 5;
    [Export] private float fadeOutSeconds = 6;
    /// <summary>How long a track takes to fade away when it no longer suits the moment.</summary>
    [Export] private float interruptSeconds = 3;
    [Export] private AudioStreamPlayer player = null!;
    [Export] private Timer silence = null!;
    [Export] private DayNightCycle dayNightCycle = null!;

    private bool peaceful = true;
    /// <summary>Null in silence, and while a track is fading away early.</summary>
    private AmbientTrack? current;
    private AmbientTrack? last;
    private Tween? fade;

    private AmbientMoods Mood => (peaceful, dayNightCycle.IsNight) switch
    {
        (true, false) => AmbientMoods.PEACEFUL_DAY,
        (true, true) => AmbientMoods.PEACEFUL_NIGHT,
        (false, false) => AmbientMoods.WAVE_DAY,
        (false, true) => AmbientMoods.WAVE_NIGHT,
    };

    public override void _Ready()
    {
        dayNightCycle.NightChanged += HandleMoodChanged;
        StartSilence();
    }

    public void SetPeaceful(bool value)
    {
        if (peaceful != value)
        {
            peaceful = value;
            HandleMoodChanged();
        }
    }

    private void HandleMoodChanged()
    {
        if (current is null)
        {
            StartSilence();
        }
        else if (!current.Moods.HasFlag(Mood))
        {
            current = null;
            fade?.Kill();
            fade = CreateTween();
            fade.TweenProperty(player, "volume_linear", 0.0f, interruptSeconds);
            fade.TweenCallback(Callable.From(player.Stop));
            StartSilence();
        }
    }

    private void StartSilence() => silence.Start(Utilities.GetRandomFloat(minSilence, maxSilence));

    /// <summary>Called by the timer.</summary>
    private void HandleSilenceOver()
    {
        AmbientTrack[] suitable = [.. tracks.Where(track => track.Moods.HasFlag(Mood))];
        if (suitable.Length > 1)
        {
            suitable = [.. suitable.Where(track => track != last)];
        }
        if (suitable.Length == 0 || Random.Shared.NextSingle() >= playChance)
        {
            StartSilence();
            return;
        }
        Play(suitable[Random.Shared.Next(suitable.Length)]);
    }

    private void Play(AmbientTrack track)
    {
        current = last = track;
        player.Stream = track.Stream;
        player.VolumeLinear = 0;
        player.Play();

        double fullSeconds = track.Stream.GetLength() - fadeInSeconds - fadeOutSeconds;
        fade?.Kill();
        fade = CreateTween();
        fade.TweenProperty(player, "volume_linear", 1.0f, fadeInSeconds);
        fade.TweenInterval(Math.Max(fullSeconds, 0));
        fade.TweenProperty(player, "volume_linear", 0.0f, fadeOutSeconds);
        fade.TweenCallback(Callable.From(HandleTrackOver));
    }

    private void HandleTrackOver()
    {
        player.Stop();
        current = null;
        StartSilence();
    }
}
