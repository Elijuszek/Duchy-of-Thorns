namespace DuchyOfThorns;

/// <summary>
/// The traders of the camp are the children of this node.
/// </summary>
public partial class TradersManager : Node2D
{
    /// <summary>How close the player must be to talk, in pixels.</summary>
    [Export] private float talkDistance = 75;

    private Trader[] traders = [];

    public override void _Ready() => traders = [.. GetChildren().OfType<Trader>()];

    public Trader? FindNear(Vector2 position)
    {
        Trader? closest = traders.MinBy(trader => position.DistanceSquaredTo(trader.GlobalPosition));
        return closest is not null && position.DistanceTo(closest.GlobalPosition) <= talkDistance ? closest : null;
    }

    public void SetPresent(bool present)
    {
        foreach (Trader trader in traders)
        {
            trader.SetPresent(present);
        }
    }
}
