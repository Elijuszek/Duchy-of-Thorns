using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// A building or the walls: what is there now, what the next level gives, and the buttons to build, upgrade and
/// repair it. The game is paused for as long as it is open.
/// </summary>
public partial class BuildingScreen : CanvasLayer
{
    [Export] private TextureRect icon = null!;
    [Export] private Label nameLabel = null!;
    [Export] private Label goldLabel = null!;
    /// <summary>What stands there now. Hidden for an empty plot.</summary>
    [Export] private CanvasItem now = null!;
    [Export] private TextureRect nowPicture = null!;
    [Export] private Label nowLabel = null!;
    /// <summary>Hidden at the highest level.</summary>
    [Export] private CanvasItem next = null!;
    [Export] private TextureRect nextPicture = null!;
    [Export] private Label nextLabel = null!;
    [Export] private CanvasItem arrow = null!;
    [Export] private InfoView view = null!;
    [Export] private GainRow troops = null!;
    [Export] private GainRow goods = null!;
    [Export] private GainRow unlocks = null!;
    [Export] private Button upgradeButton = null!;
    [Export] private Button repairButton = null!;
    [Export] private InfoPopup popup = null!;
    [Export] private AudioStreamPlayer click = null!;

    /// <summary>Raised after something was built or upgraded, when the screen is closed.</summary>
    public event Action? Built;

    private Player player = null!;
    private City city = null!;
    private BuildSite site = null!;

    public void Initialize(Player player, City city, BuildSite site)
    {
        this.player = player;
        this.city = city;
        this.site = site;
        GetTree().Paused = true;
        Refresh();
    }

    /// <summary>The key that opened it also closes it.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !(@event.IsActionPressed(InputActions.Talk) || InputActions.GoesBack(@event)))
        {
            return;
        }
        GetViewport().SetInputAsHandled();
        click.Play();
        Close();
    }

    private void Refresh()
    {
        icon.Texture = site.Info.Icon;
        nameLabel.Text = site.DisplayName;
        goldLabel.Text = player.Gold.ToString(CultureInfo.InvariantCulture);
        ShowLevel(site.CurrentLevel, now, nowPicture, nowLabel);
        ShowLevel(site.NextLevel, next, nextPicture, nextLabel);
        arrow.Visible = now.Visible && next.Visible;
        view.Fill(BuildingText.Describe(city, site, player));
        ShowGains();
        upgradeButton.Visible = next.Visible;
        upgradeButton.Text = site.Level == 0 ? "Build" : "Upgrade";
        upgradeButton.Disabled = !city.CanUpgrade(site, player);
        repairButton.Visible = site.Damage > 0;
        repairButton.Text = $"Repair for {site.RepairCost} gold";
        repairButton.Disabled = player.Gold < site.RepairCost;
    }

    private static void ShowLevel(BuildingLevel? level, CanvasItem column, TextureRect picture, Label name)
    {
        column.Visible = level is not null;
        if (level is not null)
        {
            picture.Texture = ResourceLoader.Load<Texture2D>(level.Picture);
            name.Text = level.Name;
        }
    }

    /// <summary>The troops, what is new in the shop, and what else can be built.</summary>
    private void ShowGains()
    {
        troops.Clear();
        goods.Clear();
        unlocks.Clear();
        BuildingLevel? level = site.CurrentLevel;
        BuildingLevel? nextLevel = site.NextLevel;

        Dictionary<TroopInfo, int> before = CountTroops(level);
        Dictionary<TroopInfo, int> after = CountTroops(nextLevel);
        foreach (TroopInfo troop in after.Keys.Union(before.Keys))
        {
            int count = before.GetValueOrDefault(troop);
            int? nextCount = nextLevel is null ? null : after.GetValueOrDefault(troop);
            TroopGear? wears = city.GearOf(troop);
            TroopGear? willWear = nextLevel?.Gear.FirstOrDefault(gear => gear.Troop == troop) ?? wears;
            troops.Add(popup, troop.Icon, $"{nextCount ?? count}", () => BuildingText.Describe(troop, count, nextCount, wears, willWear));
        }

        if (nextLevel is null)
        {
            return;
        }
        ShopInfo? shop = site.Info.Shop;
        foreach (ItemInfo item in shop is null ? [] : shop.Supplies.Concat(shop.Items))
        {
            if (item.Quality > (level?.GoodsQuality ?? 0) && item.Quality <= nextLevel.GoodsQuality)
            {
                goods.Add(popup, item.Icon, "", () => ItemText.Describe(player, item, ItemPlace.SHOP));
            }
        }
        if (site == city.MainBuilding)
        {
            foreach ((BuildingInfo building, int unlocked) in city.FindUnlocked((CityStage)(site.Level + 1)))
            {
                unlocks.Add(popup, building.Icon, $"{unlocked}", () => BuildingText.Describe(building, unlocked));
            }
        }
    }

    private static Dictionary<TroopInfo, int> CountTroops(BuildingLevel? level) =>
        (level?.Garrison ?? []).GroupBy(unit => unit.Troop).ToDictionary(group => group.Key, group => group.Sum(unit => unit.Count));

    private void UpgradePressed()
    {
        city.Upgrade(site, player);
        Close();
        Built?.Invoke();
    }

    private void RepairPressed()
    {
        city.Repair(site, player);
        popup.Close();
        Refresh();
    }

    private void Close()
    {
        GetTree().Paused = false;
        Hide();
        click.Finished += QueueFree;
    }
}
