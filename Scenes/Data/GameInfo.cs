namespace DuchyOfThorns;

/// <summary>
/// Base of everything the player can choose, buy or meet: items, skills, troops and buildings.
/// Each one is a resource file in the Data folder.
/// </summary>
[GlobalClass]
public abstract partial class GameInfo : Resource
{
    [Export] public string Name { get; set; } = "";
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
    [Export] public Texture2D? Icon { get; set; }

    /// <summary>The file name without extension. Saves refer to it, so renaming a file needs a save upgrade step.</summary>
    public string Id => ResourcePath.GetFile().GetBaseName();
}
