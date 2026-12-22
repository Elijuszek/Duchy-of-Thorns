using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// What an <see cref="InfoPopup"/> shows about a skill, item, building or troop. Everything but the title is optional.
/// </summary>
public sealed record InfoContent(string Title)
{
    public Texture2D? Icon { get; init; }
    /// <summary>Below the title, such as the level.</summary>
    public string Subtitle { get; init; } = "";
    public string Description { get; init; } = "";
    /// <summary>Above the columns of numbers, such as Now and Next level.</summary>
    public string NowTitle { get; init; } = "";
    public string NextTitle { get; init; } = "";
    public IReadOnlyList<InfoRow> Rows { get; init; } = [];
    public string Cost { get; init; } = "";
    /// <summary>What a trader pays for it.</summary>
    public string Worth { get; init; } = "";
    /// <summary>What the player still needs before they can have it.</summary>
    public IReadOnlyList<string> Missing { get; init; } = [];
}

/// <summary>One number: what it is now and what it becomes. Leave out the one that isn't there.</summary>
/// <param name="Worse">True when the player loses by it.</param>
public readonly record struct InfoRow(string Name, string Now, string Next, bool Worse = false);
