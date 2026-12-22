namespace DuchyOfThorns;

/// <summary>
/// An item in the bag, in a shop or on the character. The frame shows its quality. It can be dragged to where
/// <see cref="Accepts"/> says yes, or an <see cref="ItemGrid"/> does.
/// </summary>
public partial class ItemButton : Button
{
    private static readonly StringName emptyFrame = "ItemEmpty";
    /// <summary>In the theme, for each quality.</summary>
    private static readonly StringName[] frames = ["ItemCommon", "ItemFine", "ItemSuperior", "ItemMaster", "ItemLegendary"];

    [Export] private TextureRect icon = null!;
    /// <summary>In place of the whole button when the slot is empty: a plate with the shape of what belongs there.</summary>
    [Export] private TextureRect ghost = null!;
    [Export] private Texture2D? ghostIcon;
    [Export] private Label corner = null!;
    /// <summary>Before the number in the corner when that is a price.</summary>
    [Export] private CanvasItem coin = null!;
    /// <summary>Takes the colour out of something the player can't have yet.</summary>
    [Export] private Material lockedMaterial = null!;
    /// <summary>What hangs on the mouse or finger. Its first child is the picture.</summary>
    [Export] private PackedScene dragScene = null!;
    /// <summary>For a button on the character.</summary>
    [Export] public ItemSlot Slot { get; private set; }

    public ItemInfo? Item { get; private set; }

    /// <summary>Whether another button can be dropped on this one. What it can't take goes to the grid it is in.</summary>
    public Func<ItemButton, bool>? Accepts { get; set; }
    public event Action<ItemButton>? Dropped;

    public override void _Ready() => ghost.Texture = ghostIcon;

    /// <summary>Shows an empty place without an item.</summary>
    public void ShowItem(ItemEntry? entry)
    {
        Item = entry?.Item;
        bool locked = entry is { Locked: true };
        icon.Texture = Item?.Icon;
        icon.Material = locked ? lockedMaterial : null;
        ghost.Visible = Item is null;
        corner.Text = entry?.Text ?? "";
        coin.Visible = entry is { IsPrice: true };
        ThemeTypeVariation = Item is null ? emptyFrame : frames[Item.Quality - 1];
        Disabled = Item is null || locked;
        FocusMode = Disabled ? FocusModeEnum.None : FocusModeEnum.All;
    }

    /// <param name="atPosition">Where the button was pressed.</param>
    public override Variant _GetDragData(Vector2 atPosition)
    {
        Vector2 way = GetLocalMousePosition() - atPosition;
        // A finger that goes up or down scrolls the list.
        if (Disabled || (Controls.UsesTouch && Mathf.Abs(way.Y) > Mathf.Abs(way.X)))
        {
            return default;
        }
        Control picture = dragScene.Instantiate<Control>();
        picture.GetChild<TextureRect>(0).Texture = Item!.Icon;
        SetDragPreview(picture);
        return this;
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) => data.AsGodotObject() is ItemButton from && from != this && Accepts?.Invoke(from) == true;

    public override void _DropData(Vector2 atPosition, Variant data) => Dropped?.Invoke((ItemButton)data.AsGodotObject());
}
