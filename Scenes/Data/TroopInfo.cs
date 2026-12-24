namespace DuchyOfThorns;

/// <summary>
/// A kind of troop, on either side.
/// </summary>
[GlobalClass]
public partial class TroopInfo : GameInfo
{
    /// <summary>Several of them, such as Footmen.</summary>
    [Export] public string Plural { get; set; } = "";
    /// <summary>The same team as in its scene.</summary>
    [Export] public Team Team { get; set; }
    [Export] public PackedScene Scene { get; set; } = null!;
    [Export] public TroopLook Look { get; set; } = null!;
    [Export] public Stats Stats { get; set; } = null!;
    /// <summary>Gold dropped when it dies.</summary>
    [Export] public int Gold { get; set; }
    /// <summary>The chance that it leaves one of <see cref="Drops"/> when it dies, from 0 to 1.</summary>
    [Export(PropertyHint.Range, "0,1")] public float DropChance { get; set; }
    [Export] public ItemInfo[] Drops { get; set; } = [];
    /// <summary>For the player, by the share of its health they take off themselves.</summary>
    [Export] public int Experience { get; set; }

    /// <summary>What it leaves this time, or null. An item that is worth twice as much is half as likely.</summary>
    public ItemInfo? RollDrop()
    {
        if (Drops.Length == 0 || Random.Shared.NextSingle() >= DropChance)
        {
            return null;
        }
        static float WeightOf(ItemInfo item) => 1f / Math.Max(item.Price, 1);
        float left = Random.Shared.NextSingle() * Drops.Sum(WeightOf);
        foreach (ItemInfo item in Drops)
        {
            left -= WeightOf(item);
            if (left <= 0)
            {
                return item;
            }
        }
        return Drops[^1];
    }
}
