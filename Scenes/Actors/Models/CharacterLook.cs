namespace DuchyOfThorns;

/// <summary>
/// Everything that decides how a character looks: its body, what it wears and what it holds.
/// The names are those of the meshes in Parts.glb and Weapons.glb; an empty name is nothing.
/// Characters with an equal look share one mesh.
/// </summary>
public sealed record CharacterLook
{
    public string Hair { get; init; } = "HairShort";
    public string Beard { get; init; } = "";
    public Color SkinColor { get; init; } = CharacterChoices.SkinColors["Fair"];
    public Color HairColor { get; init; } = CharacterChoices.HairColors["Brown"];
    /// <summary>How broad the body is; 1 is average.</summary>
    public float Width { get; init; } = 1;

    /// <summary>Covers the hair.</summary>
    public string Head { get; init; } = "";
    public string Shoulders { get; init; } = "";
    public string Chest { get; init; } = "PlainChest";
    /// <summary>In the colour of the side, over whatever is worn on the chest.</summary>
    public string Coat { get; init; } = "";
    public string Gloves { get; init; } = "PlainGloves";
    public string Legs { get; init; } = "PlainLegs";
    public string Boots { get; init; } = "PlainBoots";

    public string RightHand { get; init; } = "";
    public string LeftHand { get; init; } = "";
}
