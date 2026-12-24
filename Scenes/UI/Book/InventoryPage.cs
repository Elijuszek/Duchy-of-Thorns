using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// What the player wears and carries, with their stats. Items can be dragged between the bag and the character, and to another place in the bag.
/// </summary>
public partial class InventoryPage : BookPage
{
    /// <summary>Always listed. The others only when something changes them.</summary>
    private static readonly StatType[] mainStats =
    [
        StatType.MAX_HEALTH, StatType.MAX_MANA, StatType.ARMOUR, StatType.MAGIC_RESISTANCE, StatType.SPEED,
        StatType.PHYSICAL_DAMAGE, StatType.RANGED_DAMAGE, StatType.MAGIC_DAMAGE,
    ];

    [Export] private CharacterPreview preview = null!;
    /// <summary>Around the character, one for each slot.</summary>
    [Export] private ItemButton[] slots = [];
    [Export] private ItemGrid bag = null!;
    [Export] private Label goldLabel = null!;
    [Export] private Label arrowsLabel = null!;
    [Export] private RichTextLabel statTable = null!;
    [Export] private ItemQuestion question = null!;

    protected override void Prepare()
    {
        foreach (ItemButton slot in slots)
        {
            popup.Attach(slot, () => slot.Item is ItemInfo item ? ItemText.Describe(player, item, ItemPlace.WORN) : null);
            slot.Pressed += () => AskAboutWorn(slot);
            slot.Accepts = from => !from.Locked && from.Item!.Fits(slot.Slot);
            slot.Dropped += from => PutOn(from, slot.Slot);
        }
        bag.Explain(popup, item => ItemText.Describe(player, item, ItemPlace.BAG));
        bag.ItemPressed += AskAboutBag;
        bag.Accepts = slots.Contains;
        bag.Dropped += PutInBag;
        bag.Moves = player.Inventory.MoveInBag;
        player.Inventory.Changed += Refresh;
    }

    public override void _ExitTree() => player.Inventory.Changed -= Refresh;

    public override bool CloseQuestion()
    {
        bool asked = question.Visible;
        question.Hide();
        return asked;
    }

    private void PutOn(ItemButton from, ItemSlot slot)
    {
        if (slots.Contains(from))
        {
            player.Inventory.Move(from.Slot, slot);
        }
        else
        {
            player.Inventory.Wear(from.Item!, slot);
        }
    }

    private void PutInBag(ItemButton from, int? place)
    {
        if (place is int chosen)
        {
            player.Inventory.TakeOff(from.Slot, chosen);
        }
        else
        {
            player.Inventory.TakeOff(from.Slot);
        }
    }

    public override void Refresh()
    {
        Inventory inventory = player.Inventory;
        preview.Dress(player.Picture);
        foreach (ItemButton slot in slots)
        {
            slot.ShowItem(player.Equipped(slot.Slot) is ItemInfo item ? new ItemEntry(item) : null);
        }
        bag.Fill([.. inventory.Bag.Select(entry => entry is var (item, count) ? new ItemEntry(item, count > 1 ? $"{count}" : "", !inventory.CanWear(item)) : (ItemEntry?)null)]);
        goldLabel.Text = player.Gold.ToString(CultureInfo.InvariantCulture);
        arrowsLabel.Text = player.Quiver.Count.ToString(CultureInfo.InvariantCulture);
        ShowStats();
    }

    private void ShowStats()
    {
        CharacterStats stats = player.Stats;
        List<(string Name, string Value)> rows = [("Attack damage", StatText.Number(player.WeaponsManager.CurrentWeapon.AttackDamage))];
        IEnumerable<StatType> changed = Enum.GetValues<StatType>().Where(stat => !mainStats.Contains(stat) && !Mathf.IsEqualApprox(stats[stat], stats.BaseOf(stat)));
        rows.AddRange(mainStats.Concat(changed).Select(stat => (StatText.NameOf(stat), StatText.Total(stat, stats[stat]))));
        // A table, so that a long name goes on in the next line and stays on the page.
        statTable.Text = $"[table=2]{string.Concat(rows.Select(row => $"[cell expand=1 shrink=false]{row.Name}[/cell][cell][right]{row.Value}[/right][/cell]"))}[/table]";
    }

    private void AskAboutWorn(ItemButton slot)
    {
        popup.Close();
        click.Play();
        question.Ask(ItemText.Describe(player, slot.Item!, ItemPlace.WORN), new ItemAnswer("Take off", _ => player.Inventory.TakeOff(slot.Slot)));
    }

    private void AskAboutBag(ItemInfo item)
    {
        popup.Close();
        click.Play();
        question.Ask(ItemText.Describe(player, item, ItemPlace.BAG), [.. AnswersFor(item)]);
    }

    private IEnumerable<ItemAnswer> AnswersFor(ItemInfo item)
    {
        Inventory inventory = player.Inventory;
        bool canWear = inventory.CanWear(item);
        if (item.IsPotion)
        {
            yield return new ItemAnswer("Drink", _ => inventory.Drink(item), inventory.CanDrink(item));
        }
        else if (item.IsWeapon)
        {
            // Both can be weapons, so the player says which one to replace.
            yield return new ItemAnswer("Primary", _ => inventory.Wear(item, ItemSlot.PRIMARY_WEAPON), canWear);
            yield return new ItemAnswer("Secondary", _ => inventory.Wear(item, ItemSlot.SECONDARY_WEAPON), canWear);
        }
        else
        {
            yield return new ItemAnswer("Wear", _ => inventory.Wear(item, item.Slot), canWear);
        }
    }
}
