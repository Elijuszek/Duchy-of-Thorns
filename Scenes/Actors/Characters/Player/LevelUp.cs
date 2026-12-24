namespace DuchyOfThorns;

/// <summary>A class or the common level went up, or both.</summary>
/// <param name="Class">The name of the class that learned something.</param>
/// <param name="Points">New points for its skills; 0 when only the common level went up.</param>
/// <param name="CommonPoints">New points for the skills that everyone can learn; 0 when only the class went up.</param>
public record LevelUp(string Class, int Level, int Points, int CommonLevel, int CommonPoints)
{
    /// <summary>What there is to spend now, for the player.</summary>
    public string Describe()
    {
        int last = CommonPoints > 0 ? CommonPoints : Points;
        string kinds = string.Join(" and ", new[] { (Points, Class.ToLowerInvariant()), (CommonPoints, "common") }
            .Where(kind => kind.Item1 > 0)
            .Select(kind => $"{kind.Item1} {kind.Item2}"));
        return $"{kinds} point{(last == 1 ? "" : "s")}";
    }
}
