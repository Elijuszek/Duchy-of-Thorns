namespace DuchyOfThorns;

/// <summary>In the order of the bookmarks.</summary>
public enum BookPageType
{
    INVENTORY,
    SKILLS,
    MAP,
    QUESTS,
}

/// <summary>
/// One page of the <see cref="BookScreen"/>. It is made when it is opened for the first time, and is only hidden while another one is open.
/// This class itself is a page with nothing on it.
/// </summary>
public partial class BookPage : Control
{
    protected Player player = null!;
    /// <summary>Of the whole book, so it can go over the edge of a page.</summary>
    protected InfoPopup popup = null!;
    protected AudioStreamPlayer click = null!;

    public void Initialize(Player player, InfoPopup popup, AudioStreamPlayer click)
    {
        this.player = player;
        this.popup = popup;
        this.click = click;
        Prepare();
    }

    protected virtual void Prepare() { }

    /// <summary>Called every time it is opened: something may have changed on another page.</summary>
    public virtual void Refresh() { }

    /// <summary>True when it was asking something. It isn't any more.</summary>
    public virtual bool CloseQuestion() => false;
}
