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

    /// <summary>A save with a higher place was changed by hand.</summary>
    private const int MostPlaces = 1000;

    /// <summary>What lies in each place, up to the last item. Null for an empty place, which there only is once the player has moved something.</summary>
    public (ItemInfo Item, int Count)?[] Bag
    {
        get
        {
            if (Places is null)
            {
                return [.. Sorted.Select(item => ((ItemInfo, int)?)(item, bag[item]))];
            }
            var all = new (ItemInfo, int)?[bag.Keys.Select(item => Places[item.Id] + 1).DefaultIfEmpty().Max()];
            foreach ((ItemInfo item, int count) in bag)
            {
                all[Places[item.Id]] = (item, count);
            }
            return all;
        }
    }

    /// <summary>By kind, then by slot, and the best first.</summary>
    private IEnumerable<ItemInfo> Sorted => bag.Keys
        .OrderBy(item => item.Kind).ThenBy(item => item.Slot).ThenByDescending(item => item.Quality).ThenBy(item => item.Name, StringComparer.Ordinal);

    private Dictionary<string, int>? Places => player.Progress.BagPlaces;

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

    /// <summary>Lets two places of the bag change what is in them. One of them can be empty.</summary>
    public void MoveInBag(int from, int to)
    {
        if (from == to || ItemAt(from) is not ItemInfo item)
        {
            return;
        }
        ItemInfo? other = ItemAt(to);
        KeepPlaces();
        Places![item.Id] = to;
        if (other is not null)
        {
            Places[other.Id] = from;
        }
        Changed?.Invoke();
    }

    /// <summary>Wears something from the bag. What was in the slot goes to its place in the bag.</summary>
    public bool Wear(ItemInfo item, ItemSlot slot)
    {
        if (CountOf(item) == 0 || !item.Fits(slot) || !CanWear(item))
        {
            return false;
        }
        int? place = Places?[item.Id];
        Change(item, -1);
        if (player.Equipped(slot) is ItemInfo old)
        {
            Change(old, 1, place);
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

    /// <summary>Puts what is worn in a place of the bag. If what lies there can be worn instead, it is; if not, the item goes to a free place.</summary>
    public void TakeOff(ItemSlot slot, int place)
    {
        if (player.Equipped(slot) is not ItemInfo item)
        {
            return;
        }
        ItemInfo? other = ItemAt(place);
        KeepPlaces();
        if (other is not null && Wear(other, slot))
        {
            return;
        }
        player.Unequip(slot);
        Change(item, 1, place);
        Changed?.Invoke();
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
        if (Places is null)
        {
            return;
        }
        // Every item needs a place of its own, also when the save was changed by hand.
        HashSet<int> taken = [];
        foreach (ItemInfo item in Sorted.ToArray())
        {
            if (!Places.TryGetValue(item.Id, out int place) || place is < 0 or >= MostPlaces || !taken.Add(place))
            {
                Places.Remove(item.Id);
            }
        }
        foreach (ItemInfo item in Sorted.Where(item => !Places.ContainsKey(item.Id)).ToArray())
        {
            Places[item.Id] = FreePlace(null);
        }
    }

    private ItemInfo? ItemAt(int place) => Bag.ElementAtOrDefault(place)?.Item;

    /// <summary>From now on everything stays where it is, instead of being sorted.</summary>
    private void KeepPlaces() => player.Progress.BagPlaces ??= Sorted.Select((item, place) => (item.Id, place)).ToDictionary(entry => entry.Id, entry => entry.place);

    /// <summary>The one that is wanted if nothing lies there, or else the first.</summary>
    private int FreePlace(int? wanted)
    {
        HashSet<int> taken = [.. bag.Keys.Where(item => Places!.ContainsKey(item.Id)).Select(item => Places![item.Id])];
        return wanted is int place && !taken.Contains(place) ? place : Enumerable.Range(0, taken.Count + 1).First(free => !taken.Contains(free));
    }

    /// <param name="place">Where to put it when there is none of it in the bag yet. Without one it goes where it was before.</param>
    private void Change(ItemInfo item, int by, int? place = null)
    {
        int count = CountOf(item) + by;
        if (Places is not null && count > 0 && !bag.ContainsKey(item))
        {
            Places[item.Id] = FreePlace(place ?? (Places.TryGetValue(item.Id, out int before) && before is >= 0 and < MostPlaces ? before : null));
        }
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
