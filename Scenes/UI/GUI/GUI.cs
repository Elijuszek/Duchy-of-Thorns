namespace DuchyOfThorns;

/// <summary>
/// Class for waiting layer stats changes and updating GUI accordingly
/// Showing stats and ammo, receiving movement and attack input
/// </summary>
public partial class GUI : CanvasLayer
{
    [Signal] public delegate void NewWaveStartedEventHandler();

    [Export] private AnimationPlayer animationPlayer = null!;
    [Export] private ProgressBar healthBar = null!;
    [Export] private Label currentAmmo = null!;
    [Export] private Label currentHealth = null!;
    [Export] private Label maxHealth = null!;
    [Export] private Button newWaveButton = null!;
    [Export] private Label currentGold = null!;
    [Export] public Joystick MovementJoystick { get; private set; } = null!;
    [Export] public Joystick AttackJoystick { get; private set; } = null!;

    private Tween healthTween = null!;
    private Tween goldTween = null!;
    private Player? player;
    private Projective? ammoSource;
    private Color originalColor = new Color("#7c1616");
    private Color hightlightColor = new Color("#b44343");
    private StyleBox barStyle = null!;
    public override void _Ready()
    {
        barStyle = (StyleBoxFlat)healthBar.Get("theme_override_styles/fill");
    }
    public void SetPlayer(Player? player)
    {
        this.player = player;
        if (player != null)
        {
            SetCurrentHealth(player.Stats.Health);
            SetMaxHealth(player.Stats.MaxHealth);
            ChangeGoldText(player.Stats.Gold);
            player.PlayerHealthChanged += SetCurrentHealth;
            player.PlayerGoldChanged += SetCurrentGold;
            SetWeapon(player.WeaponsManager.GetCurrentWeapon());
            animationPlayer.Play(AnimationNames.Idle);
            player.WeaponsManager.WeaponChanged += SetWeapon;
        }
    }
    public void SetWeapon(Weapon weapon)
    {
        if (IsInstanceValid(ammoSource))
        {
            ammoSource.WeaponAmmoChanged -= SetCurrentAmmo;
        }
        ammoSource = null;
        if (weapon is Projective projective)
        {
            SetCurrentAmmo(projective.CurrentAmmo);
            projective.WeaponAmmoChanged += SetCurrentAmmo;
            ammoSource = projective;
        }
        if (weapon is Melee)
        {
            SetCurrentAmmo(0);
        }
    }
    private void SetCurrentHealth(float newHealth)
    {
        healthTween = CreateTween();
        healthTween.SetEase(Tween.EaseType.In);
        healthTween.SetTrans(Tween.TransitionType.Linear);
        healthTween.SetParallel(true);
        healthTween.TweenProperty(healthBar, "value", newHealth, 0.4f);
        healthTween.TweenProperty(barStyle, "bg_color", hightlightColor, 0.2f);
        healthTween.TweenProperty(barStyle, "bg_color", originalColor, 0.2f).SetDelay(0.2f);
        currentHealth.Text = newHealth.ToString(CultureInfo.InvariantCulture);
    }
    private void SetMaxHealth(float newMaxHealth) => maxHealth.Text = newMaxHealth.ToString(CultureInfo.InvariantCulture);
    private void SetCurrentAmmo(int newAmmo) => currentAmmo.Text = newAmmo.ToString(CultureInfo.InvariantCulture);
    private void SetCurrentGold(int newGold, int oldGold)
    {
        Tween goldTween = CreateTween();
        goldTween.SetTrans(Tween.TransitionType.Expo);
        goldTween.SetEase(Tween.EaseType.Out);
        goldTween.TweenMethod(Callable.From<int>(ChangeGoldText), oldGold, newGold, 0.6f);
    }
    private void ChangeGoldText(int value)
    {
        currentGold.Text = value.ToString(CultureInfo.InvariantCulture);
    }
    private void CancelAttackButtonPressed()
    {
        if (player != null)
        {
            player.CancelAttack();
            animationPlayer.Play(AnimationNames.Idle);
        }
    }
    private void SwitchWeaponPressed()
    {
        if (player != null)
        {
            player.ChangeWeapon();
        }
    }
    private void PauseButtonPressed()
    {
        var parent = GetParent();
        if (parent is World map)
        {
            map.Pause();
        }
    }
    private void StartNewWaveButton()
    {
        EmitSignalNewWaveStarted();
        newWaveButton.Hide();
    }
    public void ToggleNewWaveButton(bool enabled)
    {
        if (enabled)
        {
            newWaveButton.Show();
        }
        else
        {
            newWaveButton.Hide();
        }
    }
}
