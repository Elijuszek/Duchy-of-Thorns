namespace DuchyOfThorns;

/// <summary>
/// Shortcuts for testing, added by <see cref="World"/> in debug builds only.
/// </summary>
public partial class DebugMenu : CanvasLayer
{
    private const int GoldStep = 1000;
    private const int ExperienceStep = 500;
    private const int BattleSize = 30;

    [Export] private Label performanceLabel = null!;
    [Export] private Label experienceLabel = null!;
    [Export] private SpinBox wave = null!;

    private DefendWorld? world;

    public override void _Ready()
    {
        world = GetParent() as DefendWorld;
        if (world is not null)
        {
            wave.MaxValue = world.WaveCount;
            wave.Value = world.CurrentWaveIndex + 1;
        }
    }

    /// <summary>Called by a timer, so showing the numbers doesn't cost frames itself.</summary>
    private void UpdatePerformance()
    {
        double fps = Performance.GetMonitor(Performance.Monitor.TimeFps);
        double physics = Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000;
        double textures = Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / 1_000_000;
        performanceLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{fps:0} FPS   physics {physics:0.0} ms   textures {textures:0} MB");
    }

    private void JumpToWavePressed() => world?.JumpToWave((int)wave.Value - 1);

    private void AddGoldPressed() => world?.CurrentPlayer?.GetGold(GoldStep);

    /// <summary>Connected once for each class, with the damage type as extra argument.</summary>
    private void AddExperiencePressed(int type)
    {
        if (world?.CurrentPlayer is not Player player)
        {
            return;
        }
        player.GainExperience((DamageType)type, ExperienceStep);
        experienceLabel.Text = string.Join("   ", player.Progress.Experience.Select(entry => $"{entry.Key}: {entry.Value}"));
    }

    private void SpawnAlliesPressed() => world?.SpawnTestTroops(Team.PLAYER, 5);
    private void SpawnEnemiesPressed() => world?.SpawnTestTroops(Team.ENEMY, 5);

    /// <summary>The battle size the speed target is measured with.</summary>
    private void SpawnBattlePressed()
    {
        world?.SpawnTestTroops(Team.PLAYER, BattleSize / 2);
        world?.SpawnTestTroops(Team.ENEMY, BattleSize / 2);
    }

    private static readonly string[] armourSets = ["", "Rusty", "Iron", "Mail", "Steel", "Plate", "Leather", "Studded", "Scout", "Hunter", "Shadow", "Novice", "Adept", "Mystic", "Sorcerer", "Archmage"];
    private static readonly string[] weapons = ["LevySpear", "ShortSword", "HandAxe", "WoodenStaff"];
    private static readonly string[] secondary = ["TrainingBow", "RoundShield", "KiteShield"];
    private int armourSet;
    private int weapon;
    private int second;

    private void NextArmourPressed()
    {
        if (world?.CurrentPlayer is not Player player)
        {
            return;
        }
        armourSet = (armourSet + 1) % armourSets.Length;
        foreach (ItemSlot slot in new[] { ItemSlot.HEAD, ItemSlot.SHOULDERS, ItemSlot.CHEST, ItemSlot.GLOVES, ItemSlot.LEGS, ItemSlot.BOOTS })
        {
            // The file names end in the slot, such as LeatherHead.
            string id = armourSets[armourSet] + slot.ToString()[0] + slot.ToString()[1..].ToLowerInvariant();
            if (armourSet == 0)
            {
                player.Unequip(slot);
            }
            else if (GameData.FindItem(id) is ItemInfo item)
            {
                player.Equip(item);
            }
        }
    }

    private void NextWeaponPressed() => EquipNext(weapons, ref weapon, ItemSlot.PRIMARY_WEAPON);
    private void NextSecondaryPressed() => EquipNext(secondary, ref second, ItemSlot.SECONDARY_WEAPON);

    private void EquipNext(string[] items, ref int index, ItemSlot slot)
    {
        index = (index + 1) % items.Length;
        if (world?.CurrentPlayer is Player player && GameData.FindItem(items[index]) is ItemInfo item)
        {
            player.Equip(item, slot);
        }
    }

    private void RandomLookPressed()
    {
        if (world?.CurrentPlayer is not Player player)
        {
            return;
        }
        player.SetAppearance(CharacterChoices.HairKey, CharacterChoices.Hair.Random());
        player.SetAppearance(CharacterChoices.BeardKey, CharacterChoices.Beards.Random());
        player.SetAppearance(CharacterChoices.BodyKey, CharacterChoices.Bodies.Random());
        player.SetAppearance(CharacterChoices.SkinColorKey, CharacterChoices.SkinColors.Random());
        player.SetAppearance(CharacterChoices.HairColorKey, CharacterChoices.HairColors.Random());
        player.SetAppearance(CharacterChoices.ClothColorKey, CharacterChoices.ClothColors.Random());
    }

    private void ClearTroopsPressed() => world?.ClearTestTroops();
}
