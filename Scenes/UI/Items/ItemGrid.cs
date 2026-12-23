using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Rows of items that can be pressed and dragged. It keeps its buttons when what it shows changes.
/// </summary>
public partial class ItemGrid : GridContainer
{
    public event Action<ItemInfo>? ItemPressed;
    /// <summary>Whether something from elsewhere can be dropped on it.</summary>
    public Func<ItemButton, bool>? Accepts { get; set; }
    /// <summary>With the place it was dropped on; null between the places.</summary>
    public event Action<ItemButton, int?>? Dropped;
    /// <summary>Called with two places when the player drags something from the one to the other. Without it, nothing can be moved. Must be set before it is filled.</summary>
    public Action<int, int>? Moves { get; set; }

    [Export] private PackedScene buttonScene = null!;
    /// <summary>Filled up with empty places to this number, and to whole rows.</summary>
    [Export] private int leastPlaces;

    private readonly List<ItemButton> buttons = [];
    private InfoPopup popup = null!;
    private Func<ItemInfo, InfoContent> describe = null!;

    /// <summary>Must be called before it is filled.</summary>
    public void Explain(InfoPopup popup, Func<ItemInfo, InfoContent> describe)
    {
        this.popup = popup;
        this.describe = describe;
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data) => data.AsGodotObject() is ItemButton from && !IsAncestorOf(from) && Accepts?.Invoke(from) == true;

    public override void _DropData(Vector2 atPosition, Variant data) => Dropped?.Invoke((ItemButton)data.AsGodotObject(), null);

    /// <param name="items">Null for an empty place.</param>
    public void Fill(IReadOnlyList<ItemEntry?> items)
    {
        int places = Math.Max(items.Count, leastPlaces);
        if (leastPlaces > 0)
        {
            places = (places + Columns - 1) / Columns * Columns;
        }
        while (buttons.Count < places)
        {
            AddButton();
        }
        for (int i = 0; i < buttons.Count; i++)
        {
            buttons[i].Visible = i < places;
            buttons[i].ShowItem(i < items.Count ? items[i] : null);
        }
    }

    private void AddButton()
    {
        ItemButton button = buttonScene.Instantiate<ItemButton>();
        int place = buttons.Count;
        button.DragsLocked = Moves is not null;
        button.Accepts = from => buttons.Contains(from) ? Moves is not null : Accepts?.Invoke(from) == true;
        button.Dropped += from => Drop(from, place);
        buttons.Add(button);
        AddChild(button);
        popup.Attach(button, () => button.Item is ItemInfo item ? describe(item) : null);
        button.Pressed += () => ItemPressed?.Invoke(button.Item!);
    }

    private void Drop(ItemButton from, int place)
    {
        int before = buttons.IndexOf(from);
        if (before < 0)
        {
            Dropped?.Invoke(from, place);
        }
        else
        {
            Moves?.Invoke(before, place);
        }
    }
}
