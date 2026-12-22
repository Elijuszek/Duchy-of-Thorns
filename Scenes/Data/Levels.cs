namespace DuchyOfThorns;

/// <summary>
/// How much experience a level takes. The same for each class.
/// </summary>
public static class Levels
{
    /// <summary>What level 2 takes; each next level takes this much more than the one before.</summary>
    private const int Step = 30;

    /// <summary>All the experience needed to be at a level, from 1.</summary>
    public static int ExperienceFor(int level) => Step * level * (level - 1) / 2;

    public static int Of(int experience)
    {
        int level = 1;
        while (experience >= ExperienceFor(level + 1))
        {
            level++;
        }
        return level;
    }
}
