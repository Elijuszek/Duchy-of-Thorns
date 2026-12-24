using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Something the player builds and upgrades level by level: a building on its plot, or all the walls together.
/// </summary>
[Tool]
public abstract partial class BuildSite : Node2D
{
    /// <summary>What repairing everything costs, as a share of the price of the level.</summary>
    private const float RepairShare = 0.5f;
    private const float LabelDistance = 10;

    /// <summary>A <see cref="BuildingInfo"/>. The editor runs plots too, and there it only is a resource.</summary>
    [Export(PropertyHint.ResourceType, nameof(BuildingInfo))] private Resource info = null!;
    /// <summary>The level in a new game. 0 when nothing is built yet.</summary>
    [Export] public int StartLevel { get; private set; }

    /// <summary>Raised after it is built or upgraded.</summary>
    public event Action? Changed;

    public BuildingInfo Info => (BuildingInfo)info;
    /// <summary>0 when nothing is built.</summary>
    public int Level { get; private set; }
    public BuildingLevel? CurrentLevel => Level > 0 ? Info.Levels[Level - 1] : null;
    public BuildingLevel? NextLevel => Level < Info.Levels.Length ? Info.Levels[Level] : null;

    /// <summary>What it is now. An empty plot has the name of what can be built there.</summary>
    public string DisplayName => CurrentLevel?.Name ?? Info.Name;

    /// <summary>The share of its health that is gone, from 0 to 1.</summary>
    public virtual float Damage => 0;
    public int RepairCost => Mathf.CeilToInt((CurrentLevel?.Cost ?? 0) * Damage * RepairShare);

    public override void _Ready() => Level = StartLevel;

    /// <summary>For a saved game, before <see cref="Build"/>.</summary>
    public void Restore(int level) => Level = Math.Clamp(level, 0, Info.Levels.Length);

    public void Upgrade()
    {
        Restore(Level + 1);
        Build();
    }

    /// <summary>Everything that stands there now.</summary>
    public abstract IEnumerable<Building> Buildings { get; }

    /// <summary>Puts what belongs to the level in its place.</summary>
    public void Build()
    {
        PlaceLevel();
        Changed?.Invoke();
    }

    protected abstract void PlaceLevel();

    public virtual void Repair() { }

    /// <summary>In pixels from its edge; 0 on it.</summary>
    public abstract float DistanceTo(Vector2 position);

    /// <summary>True when the mouse at this place points at it.</summary>
    public abstract bool Covers(Vector2 position);

    /// <summary>Where its name is shown to somebody at <paramref name="position"/>.</summary>
    public abstract Vector2 LabelPosition(Vector2 position);

    /// <summary>Below a place at its front, or below the feet of who stands closer to the camera, so that they don't cover the name.</summary>
    protected static Vector2 LabelBelow(Vector2 place, Vector2 feet) => place with { Y = Mathf.Max(place.Y, feet.Y) + LabelDistance };

    protected static float DistanceTo(Rect2 area, Vector2 position) => position.DistanceTo(position.Clamp(area.Position, area.End));
}
