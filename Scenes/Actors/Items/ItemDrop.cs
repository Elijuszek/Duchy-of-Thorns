namespace DuchyOfThorns;

/// <summary>
/// An item that an enemy left. It stays until the player walks over it, or until the wave ends.
/// </summary>
public partial class ItemDrop : Area2D, IPoolable
{
    public event RemovedFromSceneEventHandler? RemovedFromScene;

    [Export] private Sprite2D icon = null!;
    /// <summary>How large the icon is, in world pixels.</summary>
    [Export] private float iconSize = 26;

    private ItemInfo? item;

    public void Place(ItemInfo dropped, Vector2 position)
    {
        item = dropped;
        icon.Texture = dropped.Icon;
        icon.Scale = Vector2.One * iconSize / (dropped.Icon?.GetWidth() ?? iconSize);
        GlobalPosition = position;
        ResetPhysicsInterpolation();
    }

    /// <summary>Does nothing when it lies nowhere.</summary>
    public void GiveTo(Player player)
    {
        if (item is not ItemInfo given)
        {
            return;
        }
        RemoveFromScene();
        player.PlayPickUpSound();
        player.Inventory.PickUp(given);
    }

    private void OnBodyEntered(Node body)
    {
        if (body is Player player)
        {
            GiveTo(player);
        }
    }

    public void AddToScene() => Show();

    public void RemoveFromScene()
    {
        item = null;
        Hide();
        GlobalPosition = Vector2.Zero;
        RemovedFromScene?.Invoke(this);
    }
}
