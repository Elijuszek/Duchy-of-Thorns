using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// What can be chosen for a character's appearance. The keys are written in save files
/// (<see cref="PlayerProgress.Appearance"/>), so renaming one needs a save upgrade step.
/// </summary>
public static class CharacterChoices
{
    public const string HairKey = "Hair";
    public const string BeardKey = "Beard";
    public const string BodyKey = "Body";
    public const string SkinColorKey = "SkinColor";
    public const string HairColorKey = "HairColor";
    public const string ClothColorKey = "ClothColor";

    /// <summary>Choices to the name of their mesh.</summary>
    public static readonly IReadOnlyDictionary<string, string> Hair = new Dictionary<string, string>
    {
        ["Short"] = "HairShort", ["Cropped"] = "HairCropped", ["Long"] = "HairLong", ["Tied"] = "HairTied", ["Bald"] = "",
    };

    public static readonly IReadOnlyDictionary<string, string> Beards = new Dictionary<string, string>
    {
        ["None"] = "", ["Short"] = "BeardShort", ["Full"] = "BeardFull", ["Moustache"] = "BeardMoustache",
    };

    public static readonly IReadOnlyDictionary<string, float> Bodies = new Dictionary<string, float>
    {
        ["Average"] = 1, ["Slim"] = 0.9f, ["Broad"] = 1.12f,
    };

    public static readonly IReadOnlyDictionary<string, Color> SkinColors = new Dictionary<string, Color>
    {
        ["Fair"] = new(0.80f, 0.56f, 0.42f), ["Pale"] = new(0.90f, 0.70f, 0.58f), ["Tan"] = new(0.66f, 0.43f, 0.29f),
        ["Brown"] = new(0.47f, 0.29f, 0.19f), ["Dark"] = new(0.31f, 0.19f, 0.13f),
    };

    public static readonly IReadOnlyDictionary<string, Color> HairColors = new Dictionary<string, Color>
    {
        ["Brown"] = new(0.30f, 0.17f, 0.09f), ["Black"] = new(0.12f, 0.10f, 0.11f), ["Blond"] = new(0.76f, 0.57f, 0.27f),
        ["Red"] = new(0.58f, 0.24f, 0.10f), ["Grey"] = new(0.56f, 0.55f, 0.54f),
    };

    /// <summary>The cloth on armour and clothes. Blue is left out, because enemies wear it. Who chose it in an older save gets the first one.</summary>
    public static readonly IReadOnlyDictionary<string, Color> ClothColors = new Dictionary<string, Color>
    {
        ["Red"] = new(0.55f, 0.13f, 0.12f), ["Green"] = new(0.15f, 0.38f, 0.18f), ["Purple"] = new(0.36f, 0.18f, 0.48f),
        ["Yellow"] = new(0.66f, 0.48f, 0.12f), ["White"] = new(0.68f, 0.68f, 0.66f),
    };

    /// <summary>The chosen option, or the first one when nothing valid was chosen.</summary>
    public static T Pick<T>(this IReadOnlyDictionary<string, T> options, PlayerProgress progress, string key) =>
        progress.Appearance.TryGetValue(key, out string? choice) && options.TryGetValue(choice, out T? value) ? value : options.Values.First();

    public static string Random<T>(this IReadOnlyDictionary<string, T> options) => options.Keys.ElementAt(Utilities.GetRandomInt(0, options.Count));
}
