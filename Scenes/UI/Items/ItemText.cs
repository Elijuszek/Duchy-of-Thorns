using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>Where the player looks at an item, which decides what they want to know about it.</summary>
public enum ItemPlace
{
    WORN,
    BAG,
    /// <summary>In the bag, while a trader is there to sell it to.</summary>
    BAG_IN_SHOP,
    SHOP
}

/// <summary>
/// Items as the player reads them, in info popups and questions.
/// </summary>
public static class ItemText
{
    private static readonly string[] qualities = ["Common", "Fine", "Superior", "Master", "Legendary"];

    /// <summary>One number of an item. Two items are compared by those with the same name.</summary>
    private readonly record struct Trait(string Name, string Text, float Value, bool IsBetterLow = false);

    /// <param name="quality">From 1 to 5.</param>
    public static string QualityOf(int quality) => qualities[quality - 1];

    /// <summary>Compared with what the player wears instead, unless this is worn itself.</summary>
    public static InfoContent Describe(Player player, ItemInfo item, ItemPlace place)
    {
        Inventory inventory = player.Inventory;
        ItemInfo? worn = place == ItemPlace.WORN || item.Slot == ItemSlot.NONE ? null : player.Equipped(inventory.SlotFor(item));
        Trait[] traits = [.. TraitsOf(item)];
        return new InfoContent(item.Name)
        {
            Icon = item.Icon,
            Subtitle = SubtitleOf(player, item),
            Description = item.Description,
            NowTitle = worn is null ? "Gives" : "Worn",
            NextTitle = worn is null ? "" : "This",
            Rows = worn is null ? [.. traits.Select(trait => new InfoRow(trait.Name, trait.Text, ""))] : Compare([.. TraitsOf(worn)], traits),
            Price = place switch
            {
                ItemPlace.SHOP => item.Price,
                ItemPlace.BAG_IN_SHOP => item.SellPrice,
                _ => 0,
            },
            CanPay = place != ItemPlace.SHOP || player.Gold >= item.Price,
            Missing = place == ItemPlace.WORN ? [] : [.. inventory.MissingFor(item)],
        };
    }

    /// <summary>The level is only told here when the player has it. Otherwise it is what they miss.</summary>
    private static string SubtitleOf(Player player, ItemInfo item)
    {
        if (item.Arrows > 0 || item.MaxCount > 0)
        {
            return "";
        }
        string quality = QualityOf(item.Quality);
        return item.RequiredLevel > 1 && player.Inventory.CanWear(item) ? $"{quality}, {player.SkillBook.NameOf(item.Branch).ToLowerInvariant()} level {item.RequiredLevel}" : quality;
    }

    /// <summary>What either of them gives.</summary>
    private static InfoRow[] Compare(Trait[] worn, Trait[] other)
    {
        IEnumerable<string> names = other.Concat(worn).Select(trait => trait.Name).Distinct();
        return [.. names.Select(name =>
        {
            Trait now = worn.FirstOrDefault(trait => trait.Name == name);
            Trait next = other.FirstOrDefault(trait => trait.Name == name);
            bool worse = now.IsBetterLow || next.IsBetterLow ? next.Value > now.Value : next.Value < now.Value;
            return new InfoRow(name, now.Text ?? "-", next.Text ?? "-", worse);
        })];
    }

    private static IEnumerable<Trait> TraitsOf(ItemInfo item)
    {
        if (item.IsWeapon)
        {
            yield return new Trait("Damage", StatText.Number(item.Damage), item.Damage);
        }
        if (item.ManaCost > 0)
        {
            yield return new Trait("Mana per shot", StatText.Number(item.ManaCost), item.ManaCost, IsBetterLow: true);
        }
        if (item.Block > 0)
        {
            yield return new Trait("Stopped by blocking", StatText.Percent(item.Block), item.Block);
        }
        if (item.Health > 0)
        {
            yield return new Trait("Health back", StatText.Number(item.Health), item.Health);
        }
        if (item.Mana > 0)
        {
            yield return new Trait("Mana back", StatText.Number(item.Mana), item.Mana);
        }
        foreach (StatModifier modifier in item.Modifiers)
        {
            yield return new Trait(StatText.NameOf(modifier.Stat), StatText.WithSign(modifier), modifier.Amount, StatText.IsBetterLow(modifier.Stat));
        }
    }
}
