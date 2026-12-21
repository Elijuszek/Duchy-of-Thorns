using Godot.Collections;
namespace DuchyOfThorns;

public partial class EnterableBuilding : StaticBody2D
{
    /// <summary>Parent node of the building's TileMapLayer nodes.</summary>
    [Export] private Node2D tilemap = null!;
    private static readonly string[] HiddenWhenInside = ["Walls", "Roof", "Decorations"];

    private Color visibleColor = new Color(1, 1, 1, 1f);
    private Color invisibleColor = new Color(1, 1, 1, 0f);

    private void EnteredBuilding(Node2D body)
    {
        if (body is Player)
        {
            FadeLayers(invisibleColor);
        }
    }

    private void ExitedBuilding(Node2D body)
    {
        if (body is Player)
        {
            FadeLayers(visibleColor);
        }
    }

    private void FadeLayers(Color color)
    {
        Tween tween = CreateTween().SetParallel();
        foreach (string layer in HiddenWhenInside)
        {
            tween.TweenProperty(tilemap.GetNode<TileMapLayer>(layer), "modulate", color, 0.5d);
        }
    }
}
