namespace DuchyOfThorns;

/// <summary>
/// The book of the player, with a bookmark for every page. The game is paused for as long as it is open.
/// </summary>
public partial class BookScreen : CanvasLayer
{
    /// <summary>In the order of <see cref="BookPageType"/>, as are the bookmarks.</summary>
    [Export] private PackedScene[] pageScenes = [];
    [Export] private Button[] bookmarks = [];
    [Export] private Control content = null!;
    [Export] private InfoPopup popup = null!;
    [Export] private AudioStreamPlayer click = null!;

    private Player player = null!;
    /// <summary>Null for a page that hasn't been opened yet.</summary>
    private BookPage?[] pages = [];
    private BookPageType open;

    public void Initialize(Player player, BookPageType page)
    {
        this.player = player;
        pages = new BookPage?[pageScenes.Length];
        GetTree().Paused = true;
        Open(page);
    }

    /// <summary>The key of a page turns to it, or closes the book when it is already open. A question goes first.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        BookPageType? page = @event.IsActionPressed(InputActions.Inventory) ? BookPageType.INVENTORY
            : @event.IsActionPressed(InputActions.SkillTree) ? BookPageType.SKILLS
            : null;
        if (!Visible || (page is null && !@event.IsActionPressed(InputActions.Pause)))
        {
            return;
        }
        GetViewport().SetInputAsHandled();
        click.Play();
        if (pages[(int)open]!.CloseQuestion())
        {
            return;
        }
        if (page is BookPageType other && other != open)
        {
            Open(other);
        }
        else
        {
            Close();
        }
    }

    private void Open(BookPageType type)
    {
        popup.Close();
        // An item that is being dragged stays where it was.
        GetViewport().GuiCancelDrag();
        pages[(int)open]?.Hide();
        open = type;
        int index = (int)type;
        if (pages[index] is not BookPage page)
        {
            page = pageScenes[index].Instantiate<BookPage>();
            content.AddChild(page);
            page.Initialize(player, popup, click);
            pages[index] = page;
        }
        page.Refresh();
        page.Show();
        bookmarks[index].ButtonPressed = true;
    }

    private void BookmarkPressed(int index)
    {
        click.Play();
        Open((BookPageType)index);
    }

    private void Close()
    {
        GetTree().Paused = false;
        Hide();
        click.Finished += QueueFree;
    }
}
