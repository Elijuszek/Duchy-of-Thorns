using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// Buildings and troops as the player reads them, on the building screen and in info popups.
/// </summary>
public static class BuildingText
{
    public static string NameOf(CityStage stage) => stage.ToString().ToLowerInvariant();

    /// <summary>What it is now and what the next level gives. The title is that of the next level, if there is one.</summary>
    public static InfoContent Describe(City city, BuildSite site, Player player)
    {
        BuildingLevel? now = site.CurrentLevel;
        BuildingLevel? next = site.NextLevel;
        return new InfoContent((next ?? now)!.Name)
        {
            Subtitle = next is null ? $"Level {site.Level}, the highest" : $"Level {site.Level + 1} of {site.Info.Levels.Length}",
            Description = site.Info.Description,
            NowTitle = now is null || next is null ? "Gives" : "Now",
            NextTitle = now is null || next is null ? "" : "Then",
            Rows = Compare(now ?? next!, now is null ? null : next),
            Price = next?.Cost ?? 0,
            CanPay = player.Gold >= (next?.Cost ?? 0),
            Missing = [.. city.MissingFor(site)],
        };
    }

    /// <summary>For a building that can be built, or upgraded to <paramref name="level"/>, once the city is bigger.</summary>
    public static InfoContent Describe(BuildingInfo building, int level) => new(building.Levels[level - 1].Name)
    {
        Icon = building.Icon,
        Subtitle = $"Level {level}",
        Description = building.Description,
        NowTitle = level == 1 ? "Gives" : "Before",
        NextTitle = level == 1 ? "" : "Then",
        Rows = level == 1 ? Compare(building.Levels[0], null) : Compare(building.Levels[level - 2], building.Levels[level - 1]),
        Price = building.Levels[level - 1].Cost,
    };

    /// <param name="now">How many of them a building sends out.</param>
    /// <param name="next">The same for its next level; null when there is none.</param>
    /// <param name="wears">What the city gives them now, or null.</param>
    /// <param name="willWear">What it gives them with the next level.</param>
    public static InfoContent Describe(TroopInfo troop, int now, int? next, TroopGear? wears, TroopGear? willWear)
    {
        // How it fights is in its scene.
        Troop example = troop.Scene.Instantiate<Troop>();
        (string Name, string Text)[] TraitsWith(Stats stats) =>
        [
            ("Health", StatText.Number(stats.MaxHealth)),
            (StatText.NameOf(StatType.ARMOUR), StatText.Number(stats.Armour)),
            ("Damage", StatText.Number(example.DamageWith(stats))),
            ("Seconds between attacks", StatText.Number(example.SecondsBetweenAttacks)),
            ("Reach", StatText.Number(example.AttackRange)),
            (StatText.NameOf(StatType.SPEED), StatText.Number(stats.Speed)),
        ];
        bool compares = now > 0 && next is not null;
        (string Name, string Text)[] traits = TraitsWith((now > 0 ? wears : willWear)?.Stats ?? troop.Stats);
        (string Name, string Text)[] later = TraitsWith(willWear?.Stats ?? troop.Stats);
        example.Free();
        string Count(int count) => count.ToString(CultureInfo.InvariantCulture);
        return new InfoContent(troop.Name)
        {
            Icon = troop.Icon,
            Description = troop.Description,
            NowTitle = compares ? "Now" : "Has",
            NextTitle = compares ? "Then" : "",
            Rows =
            [
                new InfoRow("Sent into battle", Count(now > 0 ? now : next!.Value), compares ? Count(next!.Value) : "", next < now),
                .. traits.Zip(later, (trait, then) => new InfoRow(trait.Name, trait.Text, compares ? then.Text : "")),
            ],
        };
    }

    /// <summary>What one level gives, or two of them next to each other.</summary>
    private static InfoRow[] Compare(BuildingLevel level, BuildingLevel? next)
    {
        (string Name, string Text)[] first = [.. GainsOf(level)];
        (string Name, string Text)[] second = next is null ? [] : [.. GainsOf(next)];
        string TextOf((string Name, string Text)[] gains, string name) => gains.FirstOrDefault(gain => gain.Name == name).Text ?? "-";
        return [.. first.Concat(second).Select(gain => gain.Name).Distinct()
            .Select(name => new InfoRow(name, TextOf(first, name), next is null ? "" : TextOf(second, name)))];
    }

    private static IEnumerable<(string Name, string Text)> GainsOf(BuildingLevel level)
    {
        if (level.Garrison.Length > 0)
        {
            yield return ("Troops in every wave", StatText.Number(level.Garrison.Sum(unit => unit.Count)));
        }
        foreach (TroopGear gear in level.Gear)
        {
            yield return ($"{gear.Troop.Plural} wear", $"{gear.Name}, armour {StatText.Number(gear.Stats.Armour)}");
            if (gear.Damage > 1)
            {
                yield return ($"Damage of {gear.Troop.Plural.ToLowerInvariant()}", $"+{StatText.Percent(gear.Damage - 1)}");
            }
        }
        // The alchemist only has common goods.
        if (level.GoodsQuality > 1)
        {
            yield return ("Best goods", ItemText.QualityOf(level.GoodsQuality));
        }
        if (level.Health > 0)
        {
            yield return ("Health of a gate", StatText.Number(level.Health));
        }
        if (level.Income > 0)
        {
            yield return ("Gold after a wave", $"+{StatText.Number(level.Income)}");
        }
        foreach (StatModifier modifier in level.Modifiers)
        {
            yield return (StatText.NameOf(modifier.Stat), StatText.WithSign(modifier));
        }
        if (level.Villagers > 0)
        {
            yield return ("People", $"+{StatText.Number(level.Villagers)}");
        }
    }
}
