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
    /// <summary>How far away the player can be put when they stand where something was built, and how close together the tries are.</summary>
    private const float RoomDistance = 240;
    private const float RoomStep = 8;
    private const int RoomDirections = 16;
    /// <summary>How much space there has to be around a new place.</summary>
    private const float RoomMargin = 1;
    /// <summary>Who is less deep in something only leans on it, and the next step brings them out.</summary>
    private const float LeaningDepth = 1;
    /// <summary>A path that ends this close to the main building leads to it.</summary>
    private const float ArrivalDistance = 48;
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
    /// <summary>
    /// Raised for every building, gate and piece of wall that the player builds, upgrades or repairs, with the ground it
    /// stands on. Not while a game loads.
    /// </summary>
    public event Action<Rect2>? Built;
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
        // Before the new walls are there: they can be thicker, and then who leaned on the old ones stands in them.
        bool wasOutside = Walls.IsOutside(player.GlobalPosition);
        site.Upgrade();
        MakeRoom(site, player);
        FinishBuilding();
        Free(player, wasOutside);
        foreach (Building building in site.Buildings)
        {
            building.RiseUp();
            Built?.Invoke(building.Footprint);
        }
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
        Rect2[] damaged = [.. site.Buildings.OfType<WallPiece>().Where(piece => piece.Damage > 0).Select(piece => piece.Footprint)];
        site.Repair();
        foreach (Rect2 ground in damaged)
        {
            Built?.Invoke(ground);
        }
        // Deferred, because what was broken only stands in the way again after this frame.
        Callable.From(() => Free(player)).CallDeferred();
        Callable.From(FindPaths).CallDeferred();
        buildSound.GlobalPosition = player.GlobalPosition;
        buildSound.Play();
        Changed?.Invoke();
    }

    /// <summary>What the buildings give everyone of a kind now, or null.</summary>
    public TroopGear? GearOf(TroopInfo troop) => sites
        .SelectMany(site => site.CurrentLevel?.Gear ?? [])
        .FirstOrDefault(gear => gear.Troop == troop);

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

    /// <summary>Opens the doors and gates, or moves everyone out and closes them. The paths go through open doors only.</summary>
    public void SetPeaceful(bool peaceful)
    {
        foreach (EnterableBuilding building in Plots.Select(plot => plot.Building).OfType<EnterableBuilding>())
        {
            building.SetDoorOpen(peaceful);
        }
        Walls.SetPeaceful(peaceful);
        // Deferred, as the doorways are closed after this frame.
        Callable.From(FindPaths).CallDeferred();
    }

    /// <summary>Gives the player what the buildings add to their stats.</summary>
    public void ApplyModifiers(Player player)
    {
        foreach (BuildSite site in sites)
        {
            player.Stats.SetModifiers(site, site.CurrentLevel?.Modifiers ?? []);
        }
    }

    /// <summary>Moves the player out of the building that was just put up around them, to its door.</summary>
    private static void MakeRoom(BuildSite site, Player player)
    {
        if (site is BuildingPlot { Building: Building building } plot && plot.Area.HasPoint(player.GlobalPosition))
        {
            player.GlobalPosition = building.Doorstep;
            player.ResetPhysicsInterpolation();
        }
    }

    /// <summary>
    /// Moves the player out of something solid, such as a new wall, or a building that wasn't there when an older game was saved.
    /// Who only leans on it stays where they are.
    /// </summary>
    /// <param name="wasOutside">Whether they stood outside the walls before something changed. Without it, where they are now counts.</param>
    public void Free(Player? player, bool? wasOutside = null)
    {
        if (IsInstanceValid(player) && player is { IsHighUp: false }
            && FindRoom(player, wasOutside ?? Walls.IsOutside(player.GlobalPosition)) is Vector2 room && room != player.GlobalPosition)
        {
            player.GlobalPosition = room;
            player.ResetPhysicsInterpolation();
        }
    }

    /// <summary>The nearest place where the player touches nothing, or null. It is on their side of the walls.</summary>
    private Vector2? FindRoom(Player player, bool isOutside)
    {
        Vector2 from = player.GlobalPosition;
        if (!IsInSomething(player))
        {
            return from;
        }
        for (float distance = RoomStep; distance <= RoomDistance; distance += RoomStep)
        {
            for (int direction = 0; direction < RoomDirections; direction++)
            {
                Vector2 place = from + Vector2.FromAngle(direction * Mathf.Tau / RoomDirections) * distance;
                if ((isOutside ? Walls.IsOutside(place) : Walls.IsInside(place)) && HasRoom(player, place))
                {
                    return place;
                }
            }
        }
        return null;
    }

    private static bool HasRoom(Player player, Vector2 place) => !player.TestMove(new Transform2D(0, place), Vector2.Zero, null, RoomMargin, true);

    private static bool IsInSomething(Player player)
    {
        // The way they would be pushed out.
        KinematicCollision2D push = new();
        return player.TestMove(player.GlobalTransform, Vector2.Zero, push, recoveryAsCollision: true) && push.GetTravel().Length() > LeaningDepth;
    }

    /// <summary>The number of the paths in use. It changes when new ones are.</summary>
    public uint PathsVersion => NavigationServer2D.MapGetIterationId(paths.GetNavigationMap());

    /// <summary>
    /// Whether somebody can walk from there to the main building. Only right for paths that are in use: in a map that just
    /// started there are none, and then nobody can.
    /// </summary>
    public bool CanReachCentre(Vector2 from)
    {
        Vector2 door = mainBuilding.Building!.Doorstep;
        Vector2[] way = NavigationServer2D.MapGetPath(paths.GetNavigationMap(), from, door, true);
        return way.Length > 0 && way[^1].DistanceTo(door) < ArrivalDistance;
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
