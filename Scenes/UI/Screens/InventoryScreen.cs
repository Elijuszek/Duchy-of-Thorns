using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// What the player wears and carries, with their stats. The game is paused for as long as it is open.
/// </summary>
public partial class InventoryScreen : CanvasLayer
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
    [Export] private Label statNames = null!;
    [Export] private Label statValues = null!;
    [Export] private InfoPopup popup = null!;
    [Export] private ItemQuestion question = null!;
    [Export] private AudioStreamPlayer click = null!;

    private Player player = null!;

    public void Initialize(Player player)
    {
        this.player = player;
        GetTree().Paused = true;
        foreach (ItemButton slot in slots)
        {
            popup.Attach(slot, () => slot.Item is ItemInfo item ? ItemText.Describe(player, item, ItemPlace.WORN) : null);
            slot.Pressed += () => AskAboutWorn(slot);
        }
        bag.Explain(popup, item => ItemText.Describe(player, item, ItemPlace.BAG));
        bag.ItemPressed += AskAboutBag;
        player.Inventory.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => player.Inventory.Changed -= Refresh;

    /// <summary>The key that opened it also closes it.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !(@event.IsActionPressed(InputActions.Inventory) || @event.IsActionPressed(InputActions.Pause)))
        {
            return;
        }
        GetViewport().SetInputAsHandled();
        click.Play();
        if (question.Visible)
        {
            question.Hide();
        }
        else
        {
            Close();
        }
    }

    private void Refresh()
    {
        Inventory inventory = player.Inventory;
        preview.Dress(player.Picture);
        foreach (ItemButton slot in slots)
        {
            slot.ShowItem(player.Equipped(slot.Slot));
        }
        bag.Fill([.. inventory.Bag.Select(entry => (entry.Item, entry.Count > 1 ? $"{entry.Count}" : "", !inventory.CanWear(entry.Item)))]);
        goldLabel.Text = player.Gold.ToString(CultureInfo.InvariantCulture);
        arrowsLabel.Text = player.Quiver.Count.ToString(CultureInfo.InvariantCulture);
        ShowStats();
    }

    private void ShowStats()
    {
        CharacterStats stats = player.Stats;
        List<(string Name, string Value)> rows = [("Weapon damage", StatText.Number(player.WeaponsManager.CurrentWeapon.AttackDamage))];
        IEnumerable<StatType> changed = Enum.GetValues<StatType>().Where(stat => !mainStats.Contains(stat) && !Mathf.IsEqualApprox(stats[stat], stats.BaseOf(stat)));
        rows.AddRange(mainStats.Concat(changed).Select(stat => (StatText.NameOf(stat), StatText.Total(stat, stats[stat]))));
        statNames.Text = string.Join('\n', rows.Select(row => row.Name));
        statValues.Text = string.Join('\n', rows.Select(row => row.Value));
    }

    private void AskAboutWorn(ItemButton slot)
    {
        popup.Close();
        click.Play();
        question.Ask(ItemText.Describe(player, slot.Item!, ItemPlace.WORN), new ItemAnswer("Take off", () => player.Inventory.TakeOff(slot.Slot)));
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
        if (item.IsPotion)
        {
            yield return new ItemAnswer("Drink", () => inventory.Drink(item), inventory.CanDrink(item));
        }
        else if (item.IsWeapon)
        {
            // Both can be weapons, so the player says which one to replace.
            yield return new ItemAnswer("Primary", () => inventory.Wear(item, ItemSlot.PRIMARY_WEAPON), inventory.CanWear(item));
            yield return new ItemAnswer("Secondary", () => inventory.Wear(item, ItemSlot.SECONDARY_WEAPON), inventory.CanWear(item));
        }
        else
        {
            yield return new ItemAnswer("Wear", () => inventory.Wear(item, item.Slot), inventory.CanWear(item));
        }
    }

    private void Close()
    {
        GetTree().Paused = false;
        Hide();
        click.Finished += QueueFree;
    }
}
