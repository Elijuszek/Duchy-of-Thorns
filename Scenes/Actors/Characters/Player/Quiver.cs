namespace DuchyOfThorns;

/// <summary>
/// The arrows of the player. Every bow takes them from here, so they stay when the bow is changed.
/// </summary>
public sealed class Quiver(Player player)
{
    public const int Capacity = 100;

    public event Action? Changed;

    public int Count
    {
        get => player.Progress.Arrows;
        set
        {
            player.Progress.Arrows = Math.Clamp(value, 0, Capacity);
            Changed?.Invoke();
        }
    }

    /// <summary>Fills it up to a number of arrows, when it has fewer.</summary>
    public void FillTo(int count)
    {
        if (Count < count)
        {
            Count = count;
        }
    }
}
