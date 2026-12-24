using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// The walls around the city with their gates. They are built and upgraded together, but every piece is damaged on its own.
/// The places are the children of this node.
/// </summary>
public partial class CityWalls : BuildSite
{
    /// <summary>How far inside a gate its guards stand.</summary>
    private const float GuardDistance = 120;
    /// <summary>How far the towers of a gate reach from the middle of the wall: to the sides, and up and down on the map.</summary>
    private static readonly Vector2 halfThickness = new(40, 25);

    /// <summary>In the order of the roads.</summary>
    [Export] private WallSite[] gates = [];
    /// <summary>What the gates protect.</summary>
    [Export] private Node2D center = null!;

    private WallSite[] sites = [];
    /// <summary>From a saved game, until the walls are there.</summary>
    private Dictionary<string, float> savedDamage = [];

    /// <summary>The pieces, and the corners between them.</summary>
    public override IEnumerable<Building> Buildings => sites.Select(site => site.Placed).OfType<Building>();
    private IEnumerable<WallPiece> Pieces => Buildings.OfType<WallPiece>();
    public override float Damage => Pieces.Any() ? Pieces.Average(piece => piece.Damage) : 0;

    public override void _Ready()
    {
        base._Ready();
        sites = [.. GetChildren().OfType<WallSite>()];
    }

    protected override void PlaceLevel()
    {
        foreach (WallSite site in sites)
        {
            site.Place(CurrentLevel, savedDamage.GetValueOrDefault(site.Name));
        }
        savedDamage = [];
    }

    public override void Repair()
    {
        foreach (WallPiece piece in Pieces)
        {
            piece.Repair();
        }
    }

    public void SetPeaceful(bool peaceful)
    {
        foreach (Gate gate in Pieces.OfType<Gate>())
        {
            gate.SetPeaceful(peaceful);
        }
    }

    /// <summary>
    /// True when no wall is between who stands at <paramref name="from"/> and another place. Somebody on the line of the walls
    /// belongs inside.
    /// </summary>
    public bool IsSameSide(Vector2 from, Vector2 place)
    {
        Vector2[] middles = [.. gates.Select(gate => gate.Piece).OfType<WallPiece>().Select(gate => gate.Ground.GetCenter())];
        if (middles.Length == 0)
        {
            return true;
        }
        Rect2 city = middles.Aggregate(new Rect2(center.GlobalPosition, Vector2.Zero), (area, middle) => area.Expand(middle));
        Rect2 withWalls = city.GrowIndividual(halfThickness.X, halfThickness.Y, halfThickness.X, halfThickness.Y);
        return withWalls.HasPoint(from) ? city.HasPoint(place) : !withWalls.HasPoint(place);
    }

    /// <summary>Where the troops wait for who comes over a road: inside its gate, or null when there is none.</summary>
    public Vector2? GuardPoint(int road) => gates[road].Piece is null ? null
        : gates[road].GlobalPosition.MoveToward(center.GlobalPosition, GuardDistance);

    /// <summary>The share of the health that is gone, of the places that are damaged.</summary>
    public Dictionary<string, float> SaveDamage() => sites.Where(site => site.Piece is { Damage: > 0 })
        .ToDictionary(site => site.Name.ToString(), site => site.Piece!.Damage);

    /// <summary>Before <see cref="BuildSite.Build"/>.</summary>
    public void RestoreDamage(Dictionary<string, float>? damage) => savedDamage = damage ?? [];

    /// <summary>Only the gates show where walls can come.</summary>
    private IEnumerable<WallSite> Reachable => Level == 0 ? gates : sites.Where(site => site.Piece is not null);

    public override float DistanceTo(Vector2 position) => Reachable.Min(site => site.DistanceTo(position));

    public override bool Covers(Vector2 position) => Reachable.Any(site => site.Covers(position));

    public override Vector2 LabelPosition(Vector2 position) =>
        LabelBelow(Reachable.MinBy(site => site.DistanceTo(position))!.ClosestPoint(position), position);
}
