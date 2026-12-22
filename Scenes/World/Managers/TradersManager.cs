namespace DuchyOfThorns;

/// <summary>
/// The traders of the camp are the children of this node.
/// </summary>
public partial class TradersManager : Node2D
{
    /// <summary>How close the player must be to talk, in pixels.</summary>
    [Export] private float talkDistance = 75;

    /// <summary>What can be clicked, around the feet of a trader.</summary>
    [Export] private Rect2 body = new(-24, -74, 48, 82);

    private Trader[] traders = [];

    public override void _Ready() => traders = [.. GetChildren().OfType<Trader>()];

    public Trader? FindNear(Vector2 position)
    {
        Trader? closest = traders.MinBy(trader => position.DistanceSquaredTo(trader.GlobalPosition));
        return closest is not null && position.DistanceTo(closest.GlobalPosition) <= talkDistance ? closest : null;
    }

    public Trader? FindAt(Vector2 position) => traders.FirstOrDefault(trader => body.HasPoint(position - trader.GlobalPosition));

    /// <summary>Only these two show who they are.</summary>
    public void ShowNames(Trader? near, Trader? pointedAt)
    {
        foreach (Trader trader in traders)
        {
            trader.ShowName(trader == near || trader == pointedAt);
        }
    }

    public void SetPresent(bool present)
    {
        foreach (Trader trader in traders)
        {
            trader.SetPresent(present);
        }
    }
}
