using System.Text.Json;
using System.Text.Json.Serialization;

namespace DuchyOfThorns;

/// <summary>
/// Root of the save file. Bump <see cref="CurrentVersion"/> whenever a record below changes shape;
/// files with another version are rejected instead of half-loaded.
/// </summary>
public sealed record SaveFile(int Version, WorldSave World)
{
    public const int CurrentVersion = 1;
}

/// <summary>The map scene that was running, and where to put it back.</summary>
public sealed record WorldSave(string ScenePath, string ParentPath, float PosX, float PosY, PlayerSave Player, AssaultSave? Assault = null);

public sealed record PlayerSave(
    float PosX,
    float PosY,
    float Health,
    float MaxHealth,
    float DamageMultiplier,
    float Armour,
    float Speed,
    int Gold,
    WeaponsSave Weapons);

/// <summary>The two weapon slots next to the fists; null when the slot is empty.</summary>
public sealed record WeaponsSave(WeaponSave? Primary = null, WeaponSave? Secondary = null);

/// <summary>A weapon scene. Ammo and MaxAmmo are only set for ranged (Projective) weapons.</summary>
public sealed record WeaponSave(string ScenePath, int? Ammo = null, int? MaxAmmo = null);

public sealed record AssaultSave(int CurrentWave);

/// <summary>
/// Source-generated serializer for the save records (no reflection at runtime).
/// Nulls are left out when writing, so every nullable parameter above needs a "= null" default:
/// parameters without a default are required, and a missing one makes the file invalid.
/// </summary>
[JsonSourceGenerationOptions(
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectRequiredConstructorParameters = true,
    RespectNullableAnnotations = true)]
[JsonSerializable(typeof(SaveFile))]
public sealed partial class SaveJsonContext : JsonSerializerContext
{
    public static SaveFile? Parse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, Default.SaveFile);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string Write(SaveFile save) => JsonSerializer.Serialize(save, Default.SaveFile);
}
