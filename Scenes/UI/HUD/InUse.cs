using System.Collections.Generic;

namespace DuchyOfThorns;

/// <summary>
/// The skill, weapon and potions in use, without buttons. It takes the place of those for who plays with keyboard and mouse
/// and has turned them off.
/// </summary>
public partial class InUse : HBoxContainer
{
    [Export] private TextureRect skillIcon = null!;
    /// <summary>Goes round while the skill cools down.</summary>
    [Export] private TextureProgressBar cooldown = null!;
    [Export] private Label cooldownLabel = null!;
    /// <summary>Over the skill while there is too little mana for it.</summary>
    [Export] private CanvasItem noMana = null!;
    [Export] private TextureRect weaponIcon = null!;
    [Export] private Label ammoLabel = null!;
    [Export] private ItemInfo healthPotion = null!;
    [Export] private ItemInfo manaPotion = null!;
    /// <summary>Each is only there while the player has such a potion.</summary>
    [Export] private CanvasItem healthPotions = null!;
    [Export] private CanvasItem manaPotions = null!;
    [Export] private Label healthCount = null!;
    [Export] private Label manaCount = null!;

    private readonly Dictionary<Label, int> shown = [];
    private Player? player;

    public void SetPlayer(Player? player)
    {
        this.player = player;
        SetProcess(player is not null);
    }

    public override void _Ready() => SetProcess(player is not null);

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }
        PlayerSkills skills = player!.Skills;
        ActiveSkill? skill = skills.Selected;
        skillIcon.Visible = skill is not null;
        if (skill is not null)
        {
            SkillState state = skills.StateOf(skill);
            skillIcon.Texture = skill.Icon;
            noMana.Visible = state == SkillState.NO_MANA;
            cooldown.Visible = state == SkillState.COOLING_DOWN;
            cooldownLabel.Visible = cooldown.Visible;
            if (cooldown.Visible)
            {
                float left = skills.CooldownLeft(skill);
                cooldown.Value = left / skills.CooldownOf(skill);
                SetNumber(cooldownLabel, Mathf.CeilToInt(left));
            }
        }
        Weapon weapon = player.WeaponsManager.CurrentWeapon;
        weaponIcon.Texture = weapon.Icon;
        ammoLabel.Visible = weapon is Projective { Quiver: not null };
        SetNumber(ammoLabel, player.Quiver.Count);
        ShowPotions(healthPotions, healthCount, healthPotion);
        ShowPotions(manaPotions, manaCount, manaPotion);
    }

    private void ShowPotions(CanvasItem place, Label label, ItemInfo potion)
    {
        int count = player!.Inventory.CountOf(potion);
        place.Visible = count > 0;
        SetNumber(label, count);
    }

    /// <summary>Makes no text when the number is the same.</summary>
    private void SetNumber(Label label, int number)
    {
        if (!shown.TryGetValue(label, out int before) || before != number)
        {
            shown[label] = number;
            label.Text = number.ToString(CultureInfo.InvariantCulture);
        }
    }
}
