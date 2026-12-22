namespace DuchyOfThorns;

/// <summary>
/// Finds items and skills by the id that is written in a save file.
/// </summary>
public static class GameData
{
    public static ItemInfo? FindItem(string id) => Find<ItemInfo>("Items", id);
    public static SkillInfo? FindSkill(string id) => Find<SkillInfo>("Skills", id);

    /// <summary>Null when it no longer exists, so an old save loses that one thing instead of failing to load.</summary>
    private static T? Find<T>(string folder, string id) where T : GameInfo
    {
        string path = $"res://Data/{folder}/{id}.tres";
        if (ResourceLoader.Exists(path) && ResourceLoader.Load(path) is T info)
        {
            return info;
        }
        GD.PushWarning($"{path} doesn't exist; it is left out.");
        return null;
    }
}
