using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// The city that the player builds: everything on the plots, and the walls. It knows what can be built and what that
/// earns, and keeps the paths around it right.
/// </summary>
public partial class City : Node2D
{
    /// <summary>How close the player must be to something to build there, in pixels.</summary>
    private const float ReachDistance = 48;
    /// <summary>
    /// The walls count as this much further away than they are. Two watchtowers have their plot right next to a gate, and
    /// somebody in front of that wants the tower.
    /// </summary>
    private const float WallHandicap = 16;
    /// <summary>Around a new piece of wall, where nobody can stand.</summary>
    private const float WallMargin = 14;
    private const float StepAside = 70;
    /// <summary>In the tile set, the kinds of road lie next to each other and are this wide, with the same tiles at the same place.</summary>
    private const int RoadColumns = 13;

    /// <summary>Its level is the stage of the city.</summary>
    [Export] private BuildingPlot mainBuilding = null!;
    /// <summary>Holds every plot.</summary>
    [Export] private Node2D plots = null!;
    [Export] public CityWalls Walls { get; private set; } = null!;
    /// <summary>Things that disappear when the city grows: the first is only there in a camp, the second also in a village.</summary>
    [Export] private Node2D[] earlyScenery = [];
    [Export] private TileMapLayer roads = null!;
    /// <summary>For each stage, the number of the kind of road in the tile set.</summary>
    [Export] private int[] roadKinds = [];
    /// <summary>In tiles. The roads outside the walls stay as they are.</summary>
    [Export] private Rect2I insideWalls;
    /// <summary>Carries the name of what the player is near or points at.</summary>
    [Export] private Node2D namePlate = null!;
    [Export] private Label nameLabel = null!;
    [Export] private AudioStreamPlayer2D buildSound = null!;
    [Export] private NavigationRegion2D paths = null!;

    private BuildSite[] sites = [];
    /// <summary>Whose name is shown.</summary>
    private BuildSite? named;
    /// <summary>True while new paths are being calculated.</summary>
    private bool isFindingPaths;
    /// <summary>True when something was built in the meantime.</summary>
    private bool pathsChanged;

    /// <summary>Raised after something is built, upgraded or repaired, and at the start.</summary>
    public event Action? Changed;
    /// <summary>Raised when the paths around what was built are ready.</summary>
    public event Action? PathsFound;

    public BuildingPlot[] Plots { get; private set; } = [];
    public BuildingPlot MainBuilding => mainBuilding;
    public CityStage Stage => (CityStage)mainBuilding.Level;
    /// <summary>Gold after every wave.</summary>
    public int Income => sites.Sum(site => site.CurrentLevel?.Income ?? 0);
    /// <summary>How many people live here.</summary>
    public int Villagers => sites.Sum(site => site.CurrentLevel?.Villagers ?? 0);
    /// <summary>In front of every door.</summary>
    public IEnumerable<Vector2> Doorsteps => Plots.Select(plot => plot.Building).OfType<Building>().Select(building => building.Doorstep);

    public override void _Ready()
    {
        Plots = [.. plots.GetChildren().OfType<BuildingPlot>()];
        sites = [.. Plots, Walls];
    }

    /// <summary>For a saved game, before <see cref="Build"/>. What isn't in it has the level of a new game.</summary>
    public void Restore(WorldSave save)
    {
        foreach (BuildSite site in sites)
        {
            site.Restore(save.Buildings.GetValueOrDefault(site.Name, site.StartLevel));
        }
        Walls.RestoreDamage(save.WallDamage);
    }

    public Dictionary<string, int> SaveLevels() => sites.ToDictionary(site => site.Name.ToString(), site => site.Level);

    /// <summary>Puts everything up at the start.</summary>
    public void Build()
    {
        foreach (BuildSite site in sites)
        {
            site.Build();
        }
        FinishBuilding();
    }

    /// <summary>What is needed for the next level of something, besides gold.</summary>
    public IEnumerable<string> MissingFor(BuildSite site)
    {
        if (site.NextLevel is BuildingLevel next && next.Stage > Stage)
        {
            yield return $"a {BuildingText.NameOf(next.Stage)} ({mainBuilding.Info.Levels[(int)next.Stage - 1].Name.ToLowerInvariant()})";
        }
    }

    /// <summary>Everything that can be built or upgraded once the city has this stage, with the first level of that.</summary>
    public IEnumerable<(BuildingInfo Building, int Level)> FindUnlocked(CityStage stage) => sites
        .Where(site => site != mainBuilding)
        .Select(site => site.Info)
        .Distinct()
        .Select(info => (info, Array.FindIndex(info.Levels, level => level.Stage == stage) + 1))
        .Where(unlock => unlock.Item2 > 0);

    public bool CanUpgrade(BuildSite site, Player player) =>
        site.NextLevel is BuildingLevel next && player.Gold >= next.Cost && !MissingFor(site).Any();

    public void Upgrade(BuildSite site, Player player)
    {
        if (!CanUpgrade(site, player))
        {
            return;
        }
        player.SetGold(player.Gold - site.NextLevel!.Cost);
        site.Upgrade();
        MakeRoom(site, player);
        FinishBuilding();
        buildSound.GlobalPosition = player.GlobalPosition;
        buildSound.Play();
    }

    public void Repair(BuildSite site, Player player)
    {
        if (site.Damage <= 0 || player.Gold < site.RepairCost)
        {
            return;
        }
        player.SetGold(player.Gold - site.RepairCost);
        site.Repair();
        // Deferred, because what was broken only stands in the way again after this frame.
        Callable.From(FindPaths).CallDeferred();
        buildSound.GlobalPosition = player.GlobalPosition;
        buildSound.Play();
        Changed?.Invoke();
    }

    /// <summary>What the player can build or upgrade from here, or null.</summary>
    public BuildSite? FindNear(Vector2 position) => sites
        .Where(site => site.DistanceTo(position) <= ReachDistance)
        .MinBy(site => site.DistanceTo(position) + (site == Walls ? WallHandicap : 0));

    /// <summary>What the mouse points at, or null. A building in front of another one comes first.</summary>
    public BuildSite? FindAt(Vector2 position) =>
        Plots.Where(plot => plot.Covers(position)).MaxBy(plot => plot.GlobalPosition.Y) ?? (Walls.Covers(position) ? Walls : (BuildSite?)null);

    /// <param name="position">Of who looks at it.</param>
    public void ShowName(BuildSite? site, Vector2 position)
    {
        namePlate.Visible = site is not null;
        if (site is not null)
        {
            nameLabel.Text = site.DisplayName;
            namePlate.GlobalPosition = site.LabelPosition(position).Round();
            if (site != named)
            {
                // It jumps to another place instead of sliding there.
                namePlate.ResetPhysicsInterpolation();
            }
        }
        named = site;
    }

    /// <summary>Opens the doors and gates, or moves everyone out and closes them.</summary>
    public void SetPeaceful(bool peaceful)
    {
        foreach (EnterableBuilding building in Plots.Select(plot => plot.Building).OfType<EnterableBuilding>())
        {
            building.SetDoorOpen(peaceful);
        }
        Walls.SetPeaceful(peaceful);
    }

    /// <summary>Gives the player what the buildings add to their stats.</summary>
    public void ApplyModifiers(Player player)
    {
        foreach (BuildSite site in sites)
        {
            player.Stats.SetModifiers(site, site.CurrentLevel?.Modifiers ?? []);
        }
    }

    /// <summary>Moves the player away from where something was just built.</summary>
    private void MakeRoom(BuildSite site, Player player)
    {
        Vector2 feet = player.GlobalPosition;
        if (site is BuildingPlot { Building: Building building } plot && plot.Area.HasPoint(feet))
        {
            feet = building.Doorstep;
        }
        else if (site == Walls && Walls.IsInTheWay(feet, WallMargin))
        {
            feet = feet.MoveToward(mainBuilding.GlobalPosition, StepAside);
        }
        if (feet != player.GlobalPosition)
        {
            player.GlobalPosition = feet;
            player.ResetPhysicsInterpolation();
        }
    }

    /// <summary>Moves the player out of something solid, such as a building that wasn't there when an older game was saved.</summary>
    public void Free(Player? player)
    {
        if (player is { IsHighUp: false } && player.TestMove(player.GlobalTransform, Vector2.Zero, recoveryAsCollision: true))
        {
            player.GlobalPosition = NavigationServer2D.MapGetClosestPoint(paths.GetNavigationMap(), player.GlobalPosition);
            player.ResetPhysicsInterpolation();
        }
    }

    private void FinishBuilding()
    {
        for (int i = 0; i < earlyScenery.Length; i++)
        {
            if ((int)Stage > i + 1 && IsInstanceValid(earlyScenery[i]) && earlyScenery[i].GetParent() is Node parent)
            {
                // At once, so that the new paths can go where it was.
                parent.RemoveChild(earlyScenery[i]);
                earlyScenery[i].QueueFree();
            }
        }
        PaveRoads();
        FindPaths();
        Changed?.Invoke();
    }

    /// <summary>Gives the roads of the city the tiles of its stage.</summary>
    private void PaveRoads()
    {
        int firstColumn = roadKinds[(int)Stage - 1] * RoadColumns;
        foreach (Vector2I cell in roads.GetUsedCells().Where(insideWalls.HasPoint))
        {
            Vector2I tile = roads.GetCellAtlasCoords(cell);
            Vector2I paved = tile with { X = firstColumn + tile.X % RoadColumns };
            if (paved != tile)
            {
                roads.SetCell(cell, roads.GetCellSourceId(cell), paved);
            }
        }
    }

    /// <summary>Calculates the paths around the buildings and walls on another thread. The old ones are used until that is done.</summary>
    private void FindPaths()
    {
        if (isFindingPaths)
        {
            pathsChanged = true;
            return;
        }
        isFindingPaths = true;
        pathsChanged = false;
        var polygon = (NavigationPolygon)paths.NavigationPolygon.Duplicate();
        var source = new NavigationMeshSourceGeometryData2D();
        NavigationServer2D.ParseSourceGeometryData(polygon, source, paths);
        NavigationServer2D.BakeFromSourceGeometryDataAsync(polygon, source, Callable.From(() =>
        {
            isFindingPaths = false;
            if (!IsInstanceValid(this) || !IsInsideTree())
            {
                return;
            }
            paths.NavigationPolygon = polygon;
            if (pathsChanged)
            {
                FindPaths();
            }
            PathsFound?.Invoke();
        }));
    }
}
