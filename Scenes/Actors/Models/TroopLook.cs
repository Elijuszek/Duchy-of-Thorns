namespace DuchyOfThorns;

/// <summary>
/// What a kind of troop wears, by the names of the meshes in Parts.glb and Weapons.glb. Its weapon comes from
/// its scene. Each troop gets its own hair, beard, skin and build, so a group doesn't look like copies.
/// </summary>
[GlobalClass]
public partial class TroopLook : Resource
{
    [Export] public Color TeamColor { get; set; } = new(0.16f, 0.27f, 0.55f);
    [Export] public string Head { get; set; } = "";
    [Export] public string Shoulders { get; set; } = "";
    [Export] public string Chest { get; set; } = "PlainChest";
    [Export] public string Gloves { get; set; } = "PlainGloves";
    [Export] public string Legs { get; set; } = "PlainLegs";
    [Export] public string Boots { get; set; } = "PlainBoots";
    [Export] public string Shield { get; set; } = "";

    public CharacterLook Create() => new()
    {
        Hair = CharacterChoices.Hair[CharacterChoices.Hair.Random()],
        Beard = CharacterChoices.Beards[CharacterChoices.Beards.Random()],
        HairColor = CharacterChoices.HairColors[CharacterChoices.HairColors.Random()],
        SkinColor = CharacterChoices.SkinColors[CharacterChoices.SkinColors.Random()],
        Width = CharacterChoices.Bodies[CharacterChoices.Bodies.Random()],
        Head = Head,
        Shoulders = Shoulders,
        Chest = Chest,
        Gloves = Gloves,
        Legs = Legs,
        Boots = Boots,
        LeftHand = Shield,
    };
}
