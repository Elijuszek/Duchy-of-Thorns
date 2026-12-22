namespace DuchyOfThorns;

/// <summary>
/// What a trader sells.
/// </summary>
[GlobalClass]
public partial class ShopInfo : GameInfo
{
    /// <summary>What is used up and bought again, such as arrows and potions. Shown first.</summary>
    [Export] public ItemInfo[] Supplies { get; set; } = [];
    /// <summary>Shown in rows of five, so list the five qualities of each kind together.</summary>
    [Export] public ItemInfo[] Items { get; set; } = [];
}
