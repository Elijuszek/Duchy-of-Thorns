using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace DuchyOfThorns;

/// <summary>
/// Root of the save file. It is complete on its own and holds nothing that belongs to one device, so it
/// can be copied to another one. <see cref="SavedAt"/> and <see cref="PlayTime"/> are there to tell the
/// player which of two saves is further.
///
/// When a record below changes shape, bump <see cref="CurrentVersion"/> and add a step to
/// <see cref="SaveJsonContext.Upgrades"/>. A new parameter with a default value doesn't need that.
/// </summary>
/// <param name="SavedAt">In UTC.</param>
/// <param name="PlayTime">Seconds played, without pauses.</param>
public sealed record SaveFile(int Version, DateTimeOffset SavedAt, double PlayTime, WorldSave World, PlayerSave Player)
{
    public const int CurrentVersion = 4;
}

/// <summary>The map that was running.</summary>
/// <param name="Map">The uid of the map scene, which stays the same when the file is moved.</param>
/// <param name="Wave">Index of the next wave.</param>
/// <param name="Buildings">The level of everything that can be built, by the name of its place on the map.</param>
/// <param name="WallDamage">The share of the health that is gone, for the places in the wall that are damaged.</param>
public sealed record WorldSave(string Map, int Wave, Dictionary<string, int> Buildings, Dictionary<string, float>? WallDamage = null);

/// <summary>Only base facts: stats are calculated again from the class, skills and items.</summary>
/// <param name="Mana">Null for full.</param>
public sealed record PlayerSave(
    float PosX,
    float PosY,
    float Health,
    int Gold,
    EquippedItemSave[] Equipment,
    PlayerProgress Progress,
    float? Mana = null);

/// <summary>An equipped item, by <see cref="GameInfo.Id"/>.</summary>
/// <param name="Slot">Null in older saves, for the slot of the item itself.</param>
public sealed record EquippedItemSave(string Item, ItemSlot? Slot = null);

/// <summary>
/// What the player has earned and chosen. The living player uses this object directly, and it is saved as it is.
/// </summary>
public sealed class PlayerProgress
{
    /// <summary>The class chosen at the start, which gives the base stats. Null in saves from before there were classes.</summary>
    public DamageType? StartingClass { get; set; }
    /// <summary>Experience for each kind of damage, which is also the class it belongs to: warrior, ranger or mage.</summary>
    public Dictionary<DamageType, int> Experience { get; init; } = [];
    /// <summary>The level of each learned skill, by <see cref="GameInfo.Id"/>.</summary>
    public Dictionary<string, int> Skills { get; init; } = [];
    /// <summary>How many of each item is carried but not worn, by <see cref="GameInfo.Id"/>.</summary>
    public Dictionary<string, int> Bag { get; init; } = [];
    /// <summary>
    /// Where each item lies in the bag, by <see cref="GameInfo.Id"/>. It also remembers items that are gone, for when they come back.
    /// Null until the player moves something: until then the bag is sorted.
    /// </summary>
    public Dictionary<string, int>? BagPlaces { get; set; }
    /// <summary>In the quiver, for any bow.</summary>
    public int Arrows { get; set; }
    /// <summary>The choice for each part of the appearance, such as hair or skin.</summary>
    public Dictionary<string, string> Appearance { get; init; } = [];

    /// <summary>A copy that stays the same while the player plays on, for a save.</summary>
    public PlayerProgress Copy() => new()
    {
        StartingClass = StartingClass,
        Experience = new(Experience),
        Skills = new(Skills),
        Bag = new(Bag),
        BagPlaces = BagPlaces is null ? null : new(BagPlaces),
        Arrows = Arrows,
        Appearance = new(Appearance),
    };

    public void AddExperience(DamageType type, int amount) => Experience[type] = Experience.GetValueOrDefault(type) + amount;
}

/// <summary>
/// Source-generated serializer for the save records (no reflection at runtime).
/// Nulls are left out when writing, so every nullable parameter above needs a "= null" default:
/// parameters without a default are required, and a missing one makes the file invalid.
/// </summary>
[JsonSourceGenerationOptions(
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    UseStringEnumConverter = true,
    RespectRequiredConstructorParameters = true,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(SaveFile))]
public sealed partial class SaveJsonContext : JsonSerializerContext
{
    /// <summary>
    /// Turns a save of the version in the key into one of the next version, by editing its JSON.
    /// They run one after another, so each only has to know its own two versions.
    /// Version 1 has no step: those saves, from before the 20-wave demo, can't be loaded.
    /// </summary>
    private static readonly Dictionary<int, Action<JsonObject>> Upgrades = new()
    {
        // The map was replaced by a larger one, so the old position could be inside a cliff or the river.
        [2] = save =>
        {
            JsonObject player = save["Player"]!.AsObject();
            player["PosX"] = 1728;
            player["PosY"] = 1500;
        },
        // Arrows belonged to a bow, and three potions came with every start of the game.
        [3] = save =>
        {
            JsonObject player = save["Player"]!.AsObject();
            JsonObject progress = player["Progress"]!.AsObject();
            int arrows = 0;
            foreach (JsonNode? item in player["Equipment"]!.AsArray())
            {
                arrows = Math.Max(arrows, item!["Ammo"]?.GetValue<int>() ?? 0);
                item.AsObject().Remove("Ammo");
            }
            progress["Arrows"] = arrows;
            if (progress["Bag"] is not JsonObject bag)
            {
                progress["Bag"] = bag = [];
            }
            bag["HealthPotion"] = 3;
        },
    };

    private const string VersionKey = "Version";

    /// <summary>Reads a save, upgrading an older version. Null when it is damaged, too old, or from a newer game.</summary>
    public static SaveFile? Parse(string json)
    {
        try
        {
            if (JsonNode.Parse(json) is not JsonObject save)
            {
                return null;
            }
            int version = save[VersionKey]?.GetValue<int>() ?? 0;
            while (version < DuchyOfThorns.SaveFile.CurrentVersion)
            {
                if (!Upgrades.TryGetValue(version, out Action<JsonObject>? upgrade))
                {
                    return null;
                }
                upgrade(save);
                save[VersionKey] = ++version;
            }
            return version == DuchyOfThorns.SaveFile.CurrentVersion ? save.Deserialize(Default.SaveFile) : null;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    public static string Write(SaveFile save) => JsonSerializer.Serialize(save, Default.SaveFile);
}
