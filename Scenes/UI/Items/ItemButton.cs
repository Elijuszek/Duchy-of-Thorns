namespace DuchyOfThorns;

/// <summary>
/// An item in the bag, in a shop or on the character. The frame shows its quality.
/// </summary>
public partial class ItemButton : Button
{
    private static readonly StringName emptyFrame = "ItemEmpty";
    /// <summary>In the theme, for each quality.</summary>
    private static readonly StringName[] frames = ["ItemCommon", "ItemFine", "ItemSuperior", "ItemMaster", "ItemLegendary"];

    [Export] private TextureRect icon = null!;
    /// <summary>What belongs in an empty slot.</summary>
    [Export] private TextureRect ghost = null!;
    [Export] private Texture2D? ghostIcon;
    [Export] private Label corner = null!;
    /// <summary>Over something the player can't have yet.</summary>
    [Export] private CanvasItem shade = null!;
    /// <summary>For a button on the character.</summary>
    [Export] public ItemSlot Slot { get; private set; }

    public ItemInfo? Item { get; private set; }

    public override void _Ready() => ghost.Texture = ghostIcon;

    /// <param name="text">In the corner, such as a price or how many there are.</param>
    public void ShowItem(ItemInfo? item, string text = "", bool locked = false)
    {
        Item = item;
        icon.Texture = item?.Icon;
        ghost.Visible = item is null;
        corner.Text = text;
        shade.Visible = locked;
        ThemeTypeVariation = item is null ? emptyFrame : frames[item.Quality - 1];
        Disabled = item is null;
        FocusMode = item is null ? FocusModeEnum.None : FocusModeEnum.All;
    }
}
