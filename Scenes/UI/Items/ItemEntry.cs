namespace DuchyOfThorns;

/// <summary>An item as an <see cref="ItemButton"/> shows it.</summary>
/// <param name="Text">In the corner, such as a price or how many there are.</param>
/// <param name="Locked">Grey, and it can't be pressed. At most it can be moved in its own grid.</param>
/// <param name="IsPrice">The text is an amount of gold.</param>
public readonly record struct ItemEntry(ItemInfo Item, string Text = "", bool Locked = false, bool IsPrice = false);
