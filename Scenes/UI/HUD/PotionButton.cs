namespace DuchyOfThorns;

/// <summary>
/// Drinks one kind of potion from the bag, and shows how many are left.
/// </summary>
public partial class PotionButton : TouchScreenButton
{
    [Export] private ItemInfo potion = null!;
    [Export] private Sprite2D icon = null!;
    [Export] private Label countLabel = null!;
    /// <summary>Shown when there are none. Without it, the button is only there while the player has some.</summary>
    [Export] private Texture2D? emptyIcon;

    private Player? player;

    public void SetPlayer(Player player)
    {
        this.player = player;
        player.Inventory.Changed += ShowCount;
        ShowCount();
    }

    public void Drink() => player?.Inventory.Drink(potion);

    private void ShowCount()
    {
        int count = player!.Inventory.CountOf(potion);
        icon.Texture = count > 0 ? potion.Icon : emptyIcon;
        countLabel.Text = count.ToString(CultureInfo.InvariantCulture);
        Visible = count > 0 || emptyIcon is not null;
    }
}
