namespace DuchyOfThorns;

/// <summary>
/// The enemies of one wave.
/// </summary>
[GlobalClass]
public partial class WaveInfo : Resource
{
    /// <summary>In the order they arrive. They take turns on the roads the wave uses.</summary>
    [Export] public WaveGroup[] Groups { get; set; } = [];
    /// <summary>How many enemies are on the map at once; the rest of a group comes when others die.</summary>
    [Export] public int MaxUnits { get; set; } = 10;
    /// <summary>Gold for winning the wave.</summary>
    [Export] public int Reward { get; set; } = 100;
    /// <summary>From how many roads they come. Which ones is random.</summary>
    [Export(PropertyHint.Range, "1,4")] public int AttackDirections { get; set; } = 1;
    /// <summary>When the wave starts, in seconds into the day.</summary>
    [Export] public float DayTime { get; set; } = 360;
}
