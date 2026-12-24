namespace DuchyOfThorns;

/// <summary>
/// What a trader sells, next to what the player can sell. Dragging something across buys or sells one of it. The game is paused for as long as it is open.
/// </summary>
public partial class ShopScreen : CanvasLayer
{
    [Export] private TextureRect shopIcon = null!;
    [Export] private Label nameLabel = null!;
    [Export] private Label goldLabel = null!;
    /// <summary>The arrows the player has, at a trader who sells them.</summary>
    [Export] private CanvasItem quiver = null!;
    [Export] private Label arrowsLabel = null!;
    [Export] private ItemGrid supplies = null!;
    [Export] private ItemGrid stock = null!;
    [Export] private ItemGrid bag = null!;
    [Export] private InfoPopup popup = null!;
    [Export] private ItemQuestion question = null!;
    [Export] private AudioStreamPlayer click = null!;
    [Export] private AudioStreamPlayer coins = null!;

    private Player player = null!;
    private BuildSite building = null!;
    private ShopInfo shop = null!;

    /// <param name="building">Where the trader lives. The better it is, the better are the goods.</param>
    public void Initialize(Player player, BuildSite building)
    {
        this.player = player;
        this.building = building;
        shop = building.Info.Shop!;
        GetTree().Paused = true;
        shopIcon.Texture = shop.Icon;
        nameLabel.Text = shop.Name;
        quiver.Visible = shop.Supplies.Any(item => item.Arrows > 0);
        foreach (ItemGrid grid in new[] { supplies, stock })
        {
            grid.Explain(popup, Describe);
            grid.ItemPressed += AskToBuy;
            grid.Accepts = from => bag.IsAncestorOf(from);
            grid.Dropped += (from, _) => Sell(from.Item!, 1);
        }
        supplies.Visible = shop.Supplies.Length > 0;
        stock.Visible = shop.Items.Length > 0;
        bag.Explain(popup, item => ItemText.Describe(player, item, ItemPlace.BAG_IN_SHOP));
        bag.ItemPressed += AskToSell;
        bag.Accepts = from => supplies.IsAncestorOf(from) || stock.IsAncestorOf(from);
        bag.Dropped += (from, _) => Buy(from.Item!, 1);
        bag.Moves = player.Inventory.MoveInBag;
        player.Inventory.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => player.Inventory.Changed -= Refresh;

    /// <summary>The key that opened it also closes it.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !(@event.IsActionPressed(InputActions.Talk) || InputActions.GoesBack(@event)))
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

    private bool IsSold(ItemInfo item) => item.Quality <= building.CurrentLevel!.GoodsQuality;

    /// <summary>Something for sale, and which building it needs when this one is too small.</summary>
    private InfoContent Describe(ItemInfo item)
    {
        InfoContent content = ItemText.Describe(player, item, ItemPlace.SHOP);
        return IsSold(item) ? content : content with
        {
            Missing = [.. content.Missing, NeededFor(item)],
        };
    }

    /// <summary>The building as it has to be before this is for sale.</summary>
    private string NeededFor(ItemInfo item)
    {
        int level = building.Info.LevelFor(item.Quality);
        return $"{building.Info.Levels[level - 1].Name.ToLowerInvariant()} (level {level})";
    }

    private void Refresh()
    {
        Inventory inventory = player.Inventory;
        goldLabel.Text = player.Gold.ToString(CultureInfo.InvariantCulture);
        arrowsLabel.Text = player.Quiver.Count.ToString(CultureInfo.InvariantCulture);
        ItemEntry?[] ForSale(ItemInfo[] items) => [.. items.Select(item => (ItemEntry?)new ItemEntry(item, $"{item.Price}", !IsSold(item) || !inventory.CanBuy(item), true))];
        supplies.Fill(ForSale(shop.Supplies));
        stock.Fill(ForSale(shop.Items));
        bag.Fill([.. inventory.Bag.Select(entry => entry is var (item, count) ? new ItemEntry(item, count > 1 ? $"{count}" : "") : (ItemEntry?)null)]);
    }

    private void AskToBuy(ItemInfo item)
    {
        popup.Close();
        click.Play();
        Inventory inventory = player.Inventory;
        InfoContent content = Describe(item);
        // Only what can be worn can be bought.
        bool canBuy = IsSold(item) && inventory.CanBuy(item);
        if (item.Slot == ItemSlot.NONE)
        {
            question.Ask(content, inventory.MostToBuy(item), Math.Max(item.Arrows, 1), new ItemAnswer("Buy", count => Buy(item, count), canBuy));
            return;
        }
        // Nobody needs two of the same sword.
        question.Ask(content, new ItemAnswer("Buy", _ => Buy(item, 1), canBuy), new ItemAnswer("Buy and wear", _ =>
        {
            ItemSlot slot = inventory.SlotFor(item);
            Buy(item, 1);
            inventory.Wear(item, slot);
        }, canBuy));
    }

    private void Buy(ItemInfo item, int count)
    {
        if (player.Inventory.Buy(item, count))
        {
            coins.Play();
        }
    }

    private void AskToSell(ItemInfo item)
    {
        popup.Close();
        click.Play();
        question.Ask(ItemText.Describe(player, item, ItemPlace.BAG_IN_SHOP), player.Inventory.CountOf(item), 1, new ItemAnswer("Sell", count => Sell(item, count)));
    }

    private void Sell(ItemInfo item, int count)
    {
        if (player.Inventory.Sell(item, count))
        {
            coins.Play();
        }
    }

    private void Close()
    {
        GetTree().Paused = false;
        Hide();
        click.Finished += QueueFree;
    }
}
