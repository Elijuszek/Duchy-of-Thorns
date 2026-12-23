namespace DuchyOfThorns;

/// <summary>
/// A piece of music for <see cref="AmbientMusic"/>, and when it may play.
/// </summary>
[GlobalClass]
public partial class AmbientTrack : Resource
{
    /// <summary>Import it with Loop off, so it ends.</summary>
    [Export] public AudioStream Stream { get; set; } = null!;
    [Export] public AmbientMoods Moods { get; set; } = AmbientMoods.PEACEFUL_DAY;
}
