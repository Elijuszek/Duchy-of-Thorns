namespace DuchyOfThorns;

/// <summary>
/// Shows one of the living paintings. The title screen and the loading screen share it, so neither shows the painting
/// that was just on the other one.
/// </summary>
public partial class RandomPainting : Control
{
    private static int last = -1;

    /// <summary>Paths, not scenes, so only the painting that is shown gets loaded.</summary>
    [Export(PropertyHint.File, "*.tscn")] private string[] paintings = [];

    public Painting Shown { get; private set; } = null!;

    public override void _Ready()
    {
        int next = Random.Shared.Next(paintings.Length);
        if (next == last)
        {
            next = (next + 1) % paintings.Length;
        }
        last = next;
        Shown = ResourceLoader.Load<PackedScene>(paintings[next]).Instantiate<Painting>();
        AddChild(Shown);
    }
}
