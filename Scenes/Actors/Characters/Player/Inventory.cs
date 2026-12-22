using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// What the player carries, and everything that can be done with it: wear, take off, drink, buy and sell.
/// What is worn is kept by <see cref="Player.Equipped"/>.
/// </summary>
public sealed class Inventory(Player player)
{
    /// <summary>Raised when something was added, used or worn.</summary>
    public event Action? Changed;
    /// <summary>Raised when an enemy left something and the player has it now.</summary>
    public event Action<ItemInfo>? Found;

    /// <summary>The same as in <see cref="PlayerProgress.Bag"/>, with the items themselves.</summary>
    private readonly Dictionary<ItemInfo, int> bag = [];

    /// <summary>In the order they are shown: potions first, then by slot, and the best first.</summary>
    public IEnumerable<(ItemInfo Item, int Count)> Bag => bag
        .OrderBy(entry => entry.Key.Slot).ThenByDescending(entry => entry.Key.Quality).ThenBy(entry => entry.Key.Name, StringComparer.Ordinal)
        .Select(entry => (entry.Key, entry.Value));

    public int CountOf(ItemInfo item) => bag.GetValueOrDefault(item);

    /// <summary>What the player still needs before they can wear an item, as text.</summary>
    public IEnumerable<string> MissingFor(ItemInfo item)
    {
        if (player.SkillBook.LevelIn(item.Branch) < item.RequiredLevel)
        {
            yield return $"{player.SkillBook.NameOf(item.Branch).ToLowerInvariant()} level {item.RequiredLevel}";
        }
    }

    public bool CanWear(ItemInfo item) => !MissingFor(item).Any();

    /// <summary>How many the player can buy with their level, gold and room. A bundle of arrows that only fits in part still counts.</summary>
    public int MostToBuy(ItemInfo item)
    {
        if (!CanWear(item))
        {
            return 0;
        }
        int room = item.Arrows > 0 ? Mathf.CeilToInt((Quiver.Capacity - player.Quiver.Count) / (float)item.Arrows)
            : item.MaxCount > 0 ? item.MaxCount - CountOf(item)
            : int.MaxValue;
        return Math.Clamp(player.Gold / item.Price, 0, Math.Max(room, 0));
    }

    public bool CanBuy(ItemInfo item) => MostToBuy(item) > 0;

    /// <summary>The slot an item goes to by itself. For a weapon: in place of one of its own class, or else an empty slot.</summary>
    public ItemSlot SlotFor(ItemInfo item)
    {
        if (!item.IsWeapon)
        {
            return item.Slot;
        }
        ItemSlot[] slots = [ItemSlot.PRIMARY_WEAPON, ItemSlot.SECONDARY_WEAPON];
        return slots.Cast<ItemSlot?>().FirstOrDefault(slot => player.Equipped(slot!.Value) is { IsWeapon: true } worn && worn.Branch == item.Branch)
            ?? slots.Cast<ItemSlot?>().FirstOrDefault(slot => player.Equipped(slot!.Value) is null)
            ?? item.Slot;
    }

    public void Add(ItemInfo item, int count = 1)
    {
        Change(item, count);
        Changed?.Invoke();
    }

    /// <summary>Takes something that an enemy left.</summary>
    public void PickUp(ItemInfo item)
    {
        Add(item);
        Found?.Invoke(item);
    }

    /// <summary>Wears something from the bag. What was in the slot goes into the bag.</summary>
    public bool Wear(ItemInfo item, ItemSlot slot)
    {
        if (CountOf(item) == 0 || !item.Fits(slot) || !CanWear(item))
        {
            return false;
        }
        Change(item, -1);
        if (player.Equipped(slot) is ItemInfo old)
        {
            Change(old, 1);
        }
        player.Equip(item, slot);
        Changed?.Invoke();
        return true;
    }

    public void TakeOff(ItemSlot slot)
    {
        if (player.Equipped(slot) is ItemInfo item)
        {
            player.Unequip(slot);
            Add(item);
        }
    }

    /// <summary>Puts what is in one slot in another, and the other way around when that fits. For weapons.</summary>
    public void Move(ItemSlot from, ItemSlot to)
    {
        if (from == to || player.Equipped(from) is not ItemInfo item || !item.Fits(to))
        {
            return;
        }
        ItemInfo? other = player.Equipped(to);
        TakeOff(from);
        Wear(item, to);
        if (other is not null)
        {
            Wear(other, from);
        }
    }

    /// <summary>False when there is none, or when it would do nothing.</summary>
    public bool CanDrink(ItemInfo potion) => CountOf(potion) > 0 && !player.IsDying
        && ((potion.Health > 0 && player.Stats.Health < player.Stats.MaxHealth) || (potion.Mana > 0 && player.Stats.Mana < player.Stats.MaxMana));

    public bool Drink(ItemInfo potion)
    {
        if (!CanDrink(potion))
        {
            return false;
        }
        Change(potion, -1);
        player.Stats.SetMana(player.Stats.Mana + potion.Mana);
        if (potion.Health > 0)
        {
            player.Heal(potion.Health * player.Stats[StatType.POTION_STRENGTH]);
        }
        Changed?.Invoke();
        return true;
    }

    public bool Buy(ItemInfo item, int count = 1)
    {
        if (count < 1 || count > MostToBuy(item))
        {
            return false;
        }
        player.SetGold(player.Gold - item.Price * count);
        if (item.Arrows > 0)
        {
            player.Quiver.Count += item.Arrows * count;
        }
        else
        {
            Change(item, count);
        }
        Changed?.Invoke();
        return true;
    }

    /// <summary>Sells from the bag. What is worn has to be taken off first.</summary>
    public bool Sell(ItemInfo item, int count = 1)
    {
        if (count < 1 || count > CountOf(item))
        {
            return false;
        }
        Change(item, -count);
        player.SetGold(player.Gold + item.SellPrice * count);
        Changed?.Invoke();
        return true;
    }

    /// <summary>Takes the bag from the progress of a player who was just loaded.</summary>
    public void Load()
    {
        bag.Clear();
        foreach ((string id, int count) in player.Progress.Bag)
        {
            if (count > 0 && GameData.FindItem(id) is ItemInfo item)
            {
                bag[item] = count;
            }
        }
    }

    private void Change(ItemInfo item, int by)
    {
        int count = CountOf(item) + by;
        if (count > 0)
        {
            bag[item] = player.Progress.Bag[item.Id] = count;
        }
        else
        {
            bag.Remove(item);
            player.Progress.Bag.Remove(item.Id);
        }
    }
}
