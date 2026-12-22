using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Rows of items that can be pressed. It keeps its buttons when what it shows changes.
/// </summary>
public partial class ItemGrid : GridContainer
{
    public event Action<ItemInfo>? ItemPressed;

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

    public void Fill(IReadOnlyList<(ItemInfo Item, string Text, bool Locked)> items)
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
            if (i < items.Count)
            {
                buttons[i].ShowItem(items[i].Item, items[i].Text, items[i].Locked);
            }
            else
            {
                buttons[i].ShowItem(null);
            }
        }
    }

    private void AddButton()
    {
        ItemButton button = buttonScene.Instantiate<ItemButton>();
        buttons.Add(button);
        AddChild(button);
        popup.Attach(button, () => button.Item is ItemInfo item ? describe(item) : null);
        button.Pressed += () => ItemPressed?.Invoke(button.Item!);
    }
}
