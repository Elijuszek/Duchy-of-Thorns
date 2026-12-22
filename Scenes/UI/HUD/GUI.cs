namespace DuchyOfThorns;

/// <summary>
/// The in-game GUI: shows the player's health, gold, weapon and ammo, and passes attack input to the player.
/// Movement and aiming go through input actions, which the joysticks press themselves.
/// It is hidden while there is no living player.
/// </summary>
public partial class GUI : CanvasLayer
{
    [Signal] public delegate void NewWaveStartedEventHandler();

    [Export] private AnimationPlayer animationPlayer = null!;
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

    private Tween? healthTween;
    private Tween? goldTween;
    private Player? player;
    private Projective? ammoSource;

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
            return;
        }
        healthTween?.Kill();
        goldTween?.Kill();
        healthBar.MaxValue = player.Stats.MaxHealth;
        healthBar.Value = player.Stats.Health;
        ShowHealthText(player.Stats.Health);
        ShowGold(player.Gold);
        SetWeapon(player.WeaponsManager.GetCurrentWeapon());
        player.PlayerHealthChanged += SetCurrentHealth;
        player.PlayerGoldChanged += SetCurrentGold;
        player.WeaponsManager.WeaponChanged += SetWeapon;
    }

    /// <summary>Lets the player start a wave, by its number from 1.</summary>
    public void OfferWave(int number)
    {
        newWaveButton.Text = $"Start wave {number}";
        newWaveButton.Show();
    }

    public void HideWaveOffer() => newWaveButton.Hide();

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
        player?.CancelAttack();
    }

    private void SetWeapon(Weapon weapon)
    {
        if (IsInstanceValid(ammoSource))
        {
            ammoSource.WeaponAmmoChanged -= ShowAmmo;
        }
        ammoSource = weapon as Projective;
        weaponIcon.Texture = weapon.Icon;
        ammoLabel.Visible = ammoSource is not null;
        if (ammoSource is not null)
        {
            ShowAmmo(ammoSource.CurrentAmmo);
            ammoSource.WeaponAmmoChanged += ShowAmmo;
        }
    }

    private void SetCurrentHealth(float newHealth)
    {
        healthBar.MaxValue = player!.Stats.MaxHealth;
        if (newHealth < healthBar.Value)
        {
            // Restart the flash when the player is hit again while it plays.
            animationPlayer.Stop();
            animationPlayer.Play(AnimationNames.HealthFlash);
        }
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
    private void ShowAmmo(int ammo) => ammoLabel.Text = ammo.ToString(CultureInfo.InvariantCulture);

    private void AttackJoystickPressed() => player?.StartAttack();
    private void AttackJoystickReleased() => player?.ReleaseAttack();
    private void CancelButtonPressed() => player?.CancelAttack();
    private void WeaponButtonPressed() => player?.ChangeWeapon();
    private void PauseButtonPressed() => (GetParent() as World)?.Pause();
    private void NewWaveButtonPressed() => EmitSignalNewWaveStarted();
}
