using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// What a trader sells, next to what the player can sell. The game is paused for as long as it is open.
/// </summary>
public partial class ShopScreen : CanvasLayer
{
    [Export] private TextureRect shopIcon = null!;
    [Export] private Label nameLabel = null!;
    [Export] private Label descriptionLabel = null!;
    [Export] private Label goldLabel = null!;
    [Export] private ItemGrid supplies = null!;
    [Export] private ItemGrid stock = null!;
    [Export] private ItemGrid bag = null!;
    [Export] private InfoPopup popup = null!;
    [Export] private ItemQuestion question = null!;
    [Export] private AudioStreamPlayer click = null!;
    [Export] private AudioStreamPlayer coins = null!;

    private Player player = null!;
    private ShopInfo shop = null!;

    public void Initialize(Player player, ShopInfo shop)
    {
        this.player = player;
        this.shop = shop;
        GetTree().Paused = true;
        shopIcon.Texture = shop.Icon;
        nameLabel.Text = shop.Name;
        descriptionLabel.Text = shop.Description;
        foreach (ItemGrid grid in new[] { supplies, stock })
        {
            grid.Explain(popup, item => ItemText.Describe(player, item, ItemPlace.SHOP));
            grid.ItemPressed += AskToBuy;
        }
        supplies.Visible = shop.Supplies.Length > 0;
        stock.Visible = shop.Items.Length > 0;
        bag.Explain(popup, item => ItemText.Describe(player, item, ItemPlace.BAG_IN_SHOP));
        bag.ItemPressed += AskToSell;
        player.Inventory.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => player.Inventory.Changed -= Refresh;

    /// <summary>The key that opened it also closes it.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !(@event.IsActionPressed(InputActions.Talk) || @event.IsActionPressed(InputActions.Pause)))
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
        goldLabel.Text = player.Gold.ToString(CultureInfo.InvariantCulture);
        (ItemInfo, string, bool)[] ForSale(ItemInfo[] items) => [.. items.Select(item => (item, $"{item.Price}", inventory.MissingToBuy(item).Any()))];
        supplies.Fill(ForSale(shop.Supplies));
        stock.Fill(ForSale(shop.Items));
        bag.Fill([.. inventory.Bag.Select(entry => (entry.Item, entry.Count > 1 ? $"{entry.Count}" : "", false))]);
    }

    private void AskToBuy(ItemInfo item)
    {
        popup.Close();
        click.Play();
        Inventory inventory = player.Inventory;
        bool canBuy = !inventory.MissingToBuy(item).Any();
        List<ItemAnswer> answers = [new ItemAnswer("Buy", () => Buy(item), canBuy)];
        if (item.Slot != ItemSlot.NONE)
        {
            answers.Add(new ItemAnswer("Buy and wear", () =>
            {
                ItemSlot slot = inventory.SlotFor(item);
                Buy(item);
                inventory.Wear(item, slot);
            }, canBuy));
        }
        question.Ask(ItemText.Describe(player, item, ItemPlace.SHOP), [.. answers]);
    }

    private void Buy(ItemInfo item)
    {
        if (!player.Inventory.Buy(item))
        {
            return;
        }
        coins.Play();
        // Nobody buys just one arrow or potion.
        if (item.Slot == ItemSlot.NONE)
        {
            AskToBuy(item);
        }
    }

    private void AskToSell(ItemInfo item)
    {
        popup.Close();
        click.Play();
        question.Ask(ItemText.Describe(player, item, ItemPlace.BAG_IN_SHOP), new ItemAnswer("Sell", () =>
        {
            if (player.Inventory.Sell(item))
            {
                coins.Play();
            }
        }));
    }

    private void Close()
    {
        GetTree().Paused = false;
        Hide();
        click.Finished += QueueFree;
    }
}
