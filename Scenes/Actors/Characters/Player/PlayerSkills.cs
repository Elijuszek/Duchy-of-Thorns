using System.Collections.Generic;

namespace DuchyOfThorns;

public enum SkillState
{
    /// <summary>Not learned yet.</summary>
    LOCKED,
    COOLING_DOWN,
    NO_MANA,
    AVAILABLE
}

/// <summary>
/// The skills of the living player: which are in the panel and which one is selected, their levels, mana and cooldowns, and the
/// effects that last for a while.
/// </summary>
public sealed class PlayerSkills(Player player)
{
    /// <summary>Seconds left for each skill that was used.</summary>
    private readonly Dictionary<ActiveSkill, float> cooldowns = [];
    private readonly Dictionary<BuffSkill, float> buffs = [];
    /// <summary>What is selected in the panel of each class. It stays that way when the weapon is swapped.</summary>
    private readonly Dictionary<ClassInfo, ActiveSkill> selected = [];

    /// <summary>Seconds between the bits of health of a heal.</summary>
    private const float MendInterval = 0.2f;
    private HealSkill? healing;
    private int healingLevel;
    private int mendsLeft;
    private float mendShare;
    private float untilMend;
    private float mended;
    public bool IsHealing => healing is not null;

    public ActiveSkill[] Bar => player.ActiveClass.Skills;
    /// <summary>What attacks use while it is available; null for only normal attacks.</summary>
    public ActiveSkill? Selected => selected.GetValueOrDefault(player.ActiveClass);
    /// <summary>True while a skill changes the stats.</summary>
    public bool HasStatBuff => buffs.Keys.Any(buff => buff.TemporaryModifiers.Length > 0);

    private int LevelOf(ActiveSkill skill) => player.SkillBook.LevelOf(skill);

    public float CooldownLeft(ActiveSkill skill) => cooldowns.GetValueOrDefault(skill);
    /// <summary>The seconds before a skill can be used again.</summary>
    public float CooldownOf(ActiveSkill skill) => skill.Cooldown * player.Stats[StatType.COOLDOWN];

    public SkillState StateOf(ActiveSkill skill)
    {
        if (LevelOf(skill) == 0)
        {
            return SkillState.LOCKED;
        }
        if (cooldowns.ContainsKey(skill))
        {
            return SkillState.COOLING_DOWN;
        }
        return player.Stats.Mana < skill.ManaCost ? SkillState.NO_MANA : SkillState.AVAILABLE;
    }

    /// <summary>Selects the skill in a place of the panel. Selecting it again goes back to normal attacks.</summary>
    public void Select(int slot)
    {
        ActiveSkill skill = Bar[slot];
        if (skill == Selected)
        {
            selected.Remove(player.ActiveClass);
        }
        else if (LevelOf(skill) > 0)
        {
            selected[player.ActiveClass] = skill;
        }
    }

    /// <summary>Takes skills that are no longer learned out of the selection.</summary>
    public void ForgetUnlearned()
    {
        foreach ((ClassInfo info, ActiveSkill skill) in selected)
        {
            if (LevelOf(skill) == 0)
            {
                selected.Remove(info);
            }
        }
    }

    /// <summary>
    /// Uses the selected skill in place of an attack. Returns false when a normal attack should follow: nothing is
    /// selected, it can't be used now, or it is a shot, which comes with <see cref="TakeShot"/>.
    /// </summary>
    public bool TryUseSelected()
    {
        if (Selected is not ActiveSkill skill || skill is ShotSkill || StateOf(skill) != SkillState.AVAILABLE || !skill.IsUseful(player, LevelOf(skill)))
        {
            return false;
        }
        Pay(skill);
        skill.Use(player, LevelOf(skill));
        return true;
    }

    /// <summary>Called when a shot leaves: what the selected skill makes of it, or null for a normal shot.</summary>
    public SpecialShot? TakeShot()
    {
        if (Selected is not ShotSkill skill || StateOf(skill) != SkillState.AVAILABLE)
        {
            return null;
        }
        Pay(skill);
        return skill.GetShot(LevelOf(skill));
    }

    private void Pay(ActiveSkill skill)
    {
        if (player.Stats.Roll(StatType.FREE_SKILL))
        {
            return;
        }
        player.Stats.SetMana(player.Stats.Mana - skill.ManaCost);
        cooldowns[skill] = CooldownOf(skill);
    }

    public void StartBuff(BuffSkill buff, int level)
    {
        buffs[buff] = buff.Duration;
        if (buff.TemporaryModifiers.Length > 0)
        {
            player.Stats.SetModifiers(buff, buff.TemporaryModifiers, level);
        }
        player.Stats.Shield = Mathf.Max(player.Stats.Shield, buff.GetShield(level));
    }

    public void StartHealing(HealSkill skill, int level)
    {
        healing = skill;
        healingLevel = level;
        mendsLeft = Math.Max(Mathf.RoundToInt(skill.SecondsAt(level) / MendInterval), 1);
        mendShare = 1f / mendsLeft;
        untilMend = 0;
        mended = 0;
    }

    private void UpdateHealing(float seconds)
    {
        untilMend -= seconds;
        if (healing is null || untilMend > 0)
        {
            return;
        }
        untilMend += MendInterval;
        mended += healing.Mend(player, healingLevel, mendShare);
        if (--mendsLeft == 0 || !healing.IsUseful(player, healingLevel))
        {
            healing = null;
            player.ShowHealed(mended);
        }
    }

    /// <summary>Called on every physics tick.</summary>
    public void Update(float seconds)
    {
        UpdateHealing(seconds);
        CountDown(cooldowns, seconds, null);
        CountDown(buffs, seconds, EndBuff);
    }

    private void EndBuff(BuffSkill buff)
    {
        if (buff.TemporaryModifiers.Length > 0)
        {
            player.Stats.SetModifiers(buff, []);
        }
        if (buff.Shield > 0)
        {
            player.Stats.Shield = 0;
        }
    }

    private static void CountDown<T>(Dictionary<T, float> timers, float seconds, Action<T>? ended) where T : notnull
    {
        // Changing or removing an entry is allowed while going through a dictionary; adding isn't.
        foreach ((T key, float left) in timers)
        {
            if (left > seconds)
            {
                timers[key] = left - seconds;
            }
            else
            {
                timers.Remove(key);
                ended?.Invoke(key);
            }
        }
    }
}
