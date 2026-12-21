namespace DuchyOfThorns;

/// <summary>
/// Class for handling various calculations
/// </summary>
public static partial class Utilities
{
    /// <summary>Random int in [min, max).</summary>
    public static int GetRandomInt(int min, int max) => Random.Shared.Next(min, max);

    /// <summary>Random float in [min, max).</summary>
    public static float GetRandomFloat(float min, float max) => min + Random.Shared.NextSingle() * (max - min);

    public static Vector2 GetRandomPositionInArea(CollisionShape2D collisionShape)
    {
        Vector2 extents = collisionShape.Shape.GetRect().Size;
        Vector2 topLeft = collisionShape.GlobalPosition - (extents / 2);
        float x = GetRandomFloat(topLeft.X, topLeft.X + extents.X);
        float y = GetRandomFloat(topLeft.Y, topLeft.Y + extents.Y);
        return new Vector2(x, y);
    }

    public static Vector2 GetRandomPositionInArea(Vector2 topLeft, Vector2 extents)
    {
        float x = GetRandomFloat(topLeft.X, topLeft.X + extents.X);
        float y = GetRandomFloat(topLeft.Y, topLeft.Y + extents.Y);
        return new Vector2(x, y);
    }
}
