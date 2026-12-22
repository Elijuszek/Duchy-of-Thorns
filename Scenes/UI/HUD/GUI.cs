namespace DuchyOfThorns;

/// <summary>
/// The in-game GUI: shows the player's health, mana, class level, gold, weapon and skills, and passes input to the player,
/// from the buttons on the screen or from keyboard and mouse (<see cref="Controls"/>).
/// Movement and aiming go through input actions, which the joysticks press themselves.
/// It is hidden while there is no living player.
/// </summary>
public partial class GUI : CanvasLayer
{
    [Signal] public delegate void NewWaveStartedEventHandler();
    /// <summary>The player wants to talk to the trader who was offered.</summary>
    [Signal] public delegate void TalkPressedEventHandler();

    [Export] private AnimationPlayer animationPlayer = null!;
    /// <summary>Apart from the other, so a hit doesn't cut off a message.</summary>
    [Export] private AnimationPlayer flashPlayer = null!;
    [Export] private ProgressBar healthBar = null!;
    [Export] private Label healthLabel = null!;
    [Export] private Label goldLabel = null!;
    [Export] private Sprite2D weaponIcon = null!;
    [Export] private Label ammoLabel = null!;
    [Export] private Button newWaveButton = null!;
    /// <summary>One for each road.</summary>
    [Export] private AttackArrow[] attackArrows = [];
    [Export] private TouchScreenButton cancelButton = null!;
    [Export] private VirtualJoystick moveJoystick = null!;
    [Export] private VirtualJoystick attackJoystick = null!;
    [Export] private ProgressBar manaBar = null!;
    [Export] private Label manaLabel = null!;
    [Export] private TextureRect classIcon = null!;
    [Export] private ProgressBar experienceBar = null!;
    [Export] private Label classLabel = null!;
    [Export] private SkillButton[] skillButtons = [];
    /// <summary>Only there while a shield is held.</summary>
    [Export] private TouchScreenButton blockButton = null!;
    [Export] private PotionButton healthPotionButton = null!;
    [Export] private PotionButton manaPotionButton = null!;
    /// <summary>The button and the name of the trader who is near.</summary>
    [Export] private CanvasItem talk = null!;
    [Export] private Label talkLabel = null!;
    /// <summary>What happened, such as a new level, and what that gives.</summary>
    [Export] private Label noticeLabel = null!;
    [Export] private Label noticeDetailLabel = null!;
    /// <summary>On the button of the skill tree, while there are points to spend.</summary>
    [Export] private Label pointsLabel = null!;

    private Tween? healthTween;
    private Tween? goldTween;
    private Player? player;
    /// <summary>Every button on the screen that the mouse can press too.</summary>
    private TouchScreenButton[] touchButtons = [];
    /// <summary>True while the attack key or mouse button is down.</summary>
    private bool attackKeyHeld;
    private bool blockKeyHeld;
    private int shownMana = -1;
    private float shownHealth;

    public override void _Ready()
    {
        touchButtons = [.. FindChildren("*", nameof(TouchScreenButton), owned: false).Cast<TouchScreenButton>()];
        Controls.Changed += ShowControls;
        ShowControls();
    }

    public override void _ExitTree() => Controls.Changed -= ShowControls;

    /// <summary>The joysticks are only there for touch. The other buttons can be clicked too.</summary>
    private void ShowControls()
    {
        if (moveJoystick.Visible != Controls.UsesTouch)
        {
            ResetControls();
        }
        moveJoystick.Visible = Controls.UsesTouch;
        attackJoystick.Visible = Controls.UsesTouch;
    }

    public override void _Process(double delta)
    {
        if (player is null)
        {
            return;
        }
        // Checked here, because a release over a menu or button doesn't arrive as an event.
        if (attackKeyHeld && !Input.IsActionPressed(InputActions.Attack))
        {
            attackKeyHeld = false;
            player.ReleaseAttack();
        }
        if (blockKeyHeld && !Input.IsActionPressed(InputActions.Block))
        {
            blockKeyHeld = false;
            player.Block(false);
        }
        blockButton.Visible = player.Shield is not null;
        int mana = Mathf.FloorToInt(player.Stats.Mana);
        if (mana != shownMana)
        {
            shownMana = mana;
            ShowMana();
        }
    }

    /// <summary>Keyboard and mouse. Not for touches: Godot also makes a mouse click of each, which even comes before the touch.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (player is null || Controls.UsesTouch || @event.IsEcho() || @event.Device == InputEvent.DeviceIdEmulation)
        {
            return;
        }
        // A click on a button only presses that button.
        if (@event is InputEventMouseButton && touchButtons.Any(button => button.IsPressed()))
        {
            return;
        }
        if (@event.IsActionPressed(InputActions.Attack))
        {
            attackKeyHeld = true;
            player.StartAttack();
        }
        else if (@event.IsActionPressed(InputActions.Cancel))
        {
            CancelButtonPressed();
        }
        else if (@event.IsActionPressed(InputActions.Block))
        {
            blockKeyHeld = true;
            player.Block(true);
        }
        else if (@event.IsActionPressed(InputActions.Potion))
        {
            healthPotionButton.Drink();
        }
        else if (@event.IsActionPressed(InputActions.ManaPotion))
        {
            manaPotionButton.Drink();
        }
        else if (@event.IsActionPressed(InputActions.Talk) && talk.Visible)
        {
            GetViewport().SetInputAsHandled();
            TalkButtonPressed();
        }
        else if (@event.IsActionPressed(InputActions.Inventory))
        {
            GetViewport().SetInputAsHandled();
            InventoryButtonPressed();
        }
        else if (@event.IsActionPressed(InputActions.SwapWeapon))
        {
            WeaponButtonPressed();
        }
        else if (@event.IsActionPressed(InputActions.SkillTree))
        {
            GetViewport().SetInputAsHandled();
            SkillTreeButtonPressed();
        }
        else if (@event.IsActionPressed(InputActions.Pause))
        {
            GetViewport().SetInputAsHandled();
            PauseButtonPressed();
        }
        else
        {
            for (int slot = 0; slot < InputActions.Skills.Length; slot++)
            {
                if (@event.IsActionPressed(InputActions.Skills[slot]))
                {
                    player.SelectSkill(slot);
                }
            }
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationPaused)
        {
            ResetControls();
        }
    }

    public void SetPlayer(Player? player)
    {
        this.player = player;
        Visible = player is not null;
        if (player is null)
        {
            foreach (SkillButton button in skillButtons)
            {
                button.ShowSkill(null);
            }
            return;
        }
        healthTween?.Kill();
        goldTween?.Kill();
        healthBar.MaxValue = player.Stats.MaxHealth;
        healthBar.Value = player.Stats.Health;
        shownHealth = player.Stats.Health;
        ShowHealthText(player.Stats.Health);
        ShowGold(player.Gold);
        shownMana = -1;
        SetWeapon(player.WeaponsManager.GetCurrentWeapon());
        player.ExperienceChanged += ShowExperience;
        player.LeveledUp += ShowLevelUp;
        player.SkillBook.Changed += ShowPoints;
        ShowPoints();
        player.Stats.Changed += ShowMana;
        player.PlayerHealthChanged += SetCurrentHealth;
        player.PlayerGoldChanged += SetCurrentGold;
        player.WeaponsManager.WeaponChanged += SetWeapon;
        player.Quiver.Changed += ShowAmmo;
        player.Inventory.Found += ShowFound;
        healthPotionButton.SetPlayer(player);
        manaPotionButton.SetPlayer(player);
        ShowAmmo();
    }

    /// <summary>Lets the player talk to a trader, by name; null when nobody is near.</summary>
    public void OfferTalk(string? name)
    {
        talk.Visible = name is not null;
        talkLabel.Text = name ?? "";
    }

    /// <summary>Lets the player start a wave, by its number from 1.</summary>
    public void OfferWave(int number)
    {
        newWaveButton.Text = $"Start wave {number}";
        newWaveButton.Show();
    }

    public void HideWaveOffer()
    {
        newWaveButton.Hide();
    }

    /// <summary>Shows for some seconds from where enemies are about to come.</summary>
    public void WarnOfAttack(int road, Vector2 entrance, float seconds) => attackArrows[road].Warn(entrance, seconds);

    public void ClearWarnings()
    {
        foreach (AttackArrow arrow in attackArrows)
        {
            arrow.Hide();
        }
    }

    /// <summary>
    /// Lets go of both joysticks and drops an attack being aimed. A joystick never hears that the finger
    /// was lifted while the game is paused or the GUI is hidden, so it would stay held.
    /// </summary>
    private void ResetControls()
    {
        // VirtualJoystick has no reset method, but it resets itself, and releases its actions, when it is resized.
        moveJoystick.Notification((int)Control.NotificationResized);
        attackJoystick.Notification((int)Control.NotificationResized);
        cancelButton.Hide();
        attackKeyHeld = false;
        blockKeyHeld = false;
        player?.Block(false);
        player?.CancelAttack();
    }

    private void SetWeapon(Weapon weapon)
    {
        weaponIcon.Texture = weapon.Icon;
        ammoLabel.Visible = weapon is Projective { Quiver: not null };
        // The weapon decides the class.
        foreach (SkillButton button in skillButtons)
        {
            button.ShowSkill(player);
        }
        ShowExperience();
    }

    private void ShowMana()
    {
        manaBar.MaxValue = player!.Stats.MaxMana;
        manaBar.Value = shownMana;
        manaLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{Math.Max(shownMana, 0)}/{manaBar.MaxValue:0}");
    }

    private void ShowExperience()
    {
        ClassInfo info = player!.ActiveClass;
        int level = player.LevelOf(info);
        int start = Levels.ExperienceFor(level);
        classIcon.Texture = info.Icon;
        classLabel.Text = $"{info.Name} {level}";
        experienceBar.MaxValue = Levels.ExperienceFor(level + 1) - start;
        experienceBar.Value = player.ExperienceOf(info) - start;
    }

    private void ShowPoints()
    {
        int points = player!.SkillBook.PointsLeft;
        pointsLabel.Visible = points > 0;
        pointsLabel.Text = points.ToString(CultureInfo.InvariantCulture);
        foreach (SkillButton button in skillButtons)
        {
            button.ShowLock();
        }
    }

    private void ShowLevelUp(string name, int level)
    {
        ShowPoints();
        Notify($"{name} level {level}", "New skill points");
    }

    private void ShowFound(ItemInfo item) => Notify(item.Name, "Found, and put in your bag");

    private void Notify(string text, string detail)
    {
        noticeLabel.Text = text;
        noticeDetailLabel.Text = detail;
        animationPlayer.Stop();
        animationPlayer.Play(AnimationNames.Notice);
    }

    private void SetCurrentHealth(float newHealth)
    {
        // Resetting skills can lower both. That doesn't hurt.
        bool lowerMaximum = player!.Stats.MaxHealth < healthBar.MaxValue;
        healthBar.MaxValue = player.Stats.MaxHealth;
        if (newHealth < shownHealth && !lowerMaximum)
        {
            // Restart the flash when the player is hit again while it plays.
            flashPlayer.Stop();
            flashPlayer.Play(AnimationNames.HealthFlash);
        }
        shownHealth = newHealth;
        healthTween?.Kill();
        healthTween = CreateTween();
        healthTween.TweenProperty(healthBar, "value", newHealth, 0.4f);
        ShowHealthText(newHealth);
    }

    private void SetCurrentGold(int newGold, int oldGold)
    {
        goldTween?.Kill();
        goldTween = CreateTween();
        goldTween.SetTrans(Tween.TransitionType.Expo);
        goldTween.SetEase(Tween.EaseType.Out);
        goldTween.TweenMethod(Callable.From<int>(ShowGold), oldGold, newGold, 0.6f);
    }

    private void ShowHealthText(float health) =>
        healthLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{Mathf.CeilToInt(Mathf.Max(health, 0))}/{healthBar.MaxValue:0}");
    private void ShowGold(int gold) => goldLabel.Text = gold.ToString(CultureInfo.InvariantCulture);
    private void ShowAmmo() => ammoLabel.Text = player!.Quiver.Count.ToString(CultureInfo.InvariantCulture);

    private void AttackJoystickPressed() => player?.StartAttack();
    private void AttackJoystickReleased() => player?.ReleaseAttack();
    private void CancelButtonPressed() => player?.CancelAttack();
    private void WeaponButtonPressed() => player?.ChangeWeapon();
    private void SkillButtonPressed(int slot) => player?.SelectSkill(slot);
    private void BlockButtonPressed() => player?.Block(true);
    private void BlockButtonReleased() => player?.Block(false);
    private void PauseButtonPressed() => (GetParent() as World)?.Pause();
    private void SkillTreeButtonPressed() => (GetParent() as World)?.OpenSkillTree();
    private void InventoryButtonPressed() => (GetParent() as World)?.OpenInventory();
    private void TalkButtonPressed() => EmitSignalTalkPressed();
    private void NewWaveButtonPressed() => EmitSignalNewWaveStarted();
}
