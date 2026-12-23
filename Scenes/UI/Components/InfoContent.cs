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
    /// <summary>In something else than gold, such as a skill point.</summary>
    public string Cost { get; init; } = "";
    /// <summary>In gold: what a trader asks or pays for it. 0 for none.</summary>
    public int Price { get; init; }
    /// <summary>False when the player has too little gold.</summary>
    public bool CanPay { get; init; } = true;
    /// <summary>What the player still needs before they can have it.</summary>
    public IReadOnlyList<string> Missing { get; init; } = [];
}

/// <summary>One number: what it is now and what it becomes. Leave out the one that isn't there.</summary>
/// <param name="Worse">True when the player loses by it.</param>
public readonly record struct InfoRow(string Name, string Now, string Next, bool Worse = false)
{
    public bool IsSame => Now == Next;
}
