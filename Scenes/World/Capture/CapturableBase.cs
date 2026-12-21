namespace DuchyOfThorns;

/// <summary>
///
/// TODO: Rework entire capturableBase, introduce new textures and animations
///
///
/// Class for the base which can be captured by the player, ally or enemy
/// </summary>
public partial class CapturableBase : StaticBody2D
{
    [Signal] public delegate void BaseCapturedEventHandler(Team newTeam);

    [Export] Color neutralColor = new Color(1, 1, 1);
    [Export] Color playerColor = new Color(0.431373f, 0.043137f, 0.043137f);
    [Export] Color enemyColor = new Color(0.133333f, 0.345098f, 0.796078f);
    [Export] public Team Team { get; set; } = Team.NEUTRAL;
    [Export] private ProgressBar captureProgressBar = null!;
    [Export] private CollisionShape2D captureArea = null!;
    [Export] private double captureTime = 60d;
    private StyleBoxFlat barStyle = null!;
    private Tween? progressTween;
    private int playerCount;
    private int enemyCount;
    /// <summary>The team the bar is filling for, or the owner when nobody is capturing.</summary>
    private Team capturingTeam = Team.NEUTRAL;

    public override void _Ready()
    {
        barStyle = (StyleBoxFlat)captureProgressBar.Get("theme_override_styles/fill");
        capturingTeam = Team;
        ShowOwner();
    }

    /// <summary>Gives the base to <paramref name="newTeam"/> straight away, cancelling any capture in progress.</summary>
    public void SetTeam(Team newTeam)
    {
        progressTween?.Kill();
        Team = newTeam;
        capturingTeam = newTeam;
        ShowOwner();
        EmitSignalBaseCaptured(newTeam);
    }

    public Vector2 GetDestination() => Utilities.GetRandomPositionInArea(captureArea);

    private Color ColourOf(Team team) => team switch
    {
        Team.PLAYER => playerColor,
        Team.ENEMY => enemyColor,
        _ => neutralColor,
    };

    /// <summary>A full bar in the owner's colour, or an empty one when nobody owns the base.</summary>
    private void ShowOwner()
    {
        barStyle.BgColor = ColourOf(Team);
        captureProgressBar.Value = Team == Team.NEUTRAL ? 0 : 100;
    }

    private void Capture()
    {
        Team majority = GetMajority();
        if (capturingTeam == majority)
        {
            return;
        }
        capturingTeam = majority;
        StopCaptureBar();
    }

    private Team GetMajority()
    {
        return (enemyCount == playerCount) ? Team.NEUTRAL :
               (enemyCount > playerCount) ? Team.ENEMY : Team.PLAYER;
    }

    private void StartCaptureBar()
    {
        barStyle.BgColor = ColourOf(capturingTeam);
        if (capturingTeam == Team.NEUTRAL)
        {
            return;
        }
        progressTween = CreateTween();
        progressTween.TweenProperty(captureProgressBar, "value", 100, captureTime);
        progressTween.SetTrans(Tween.TransitionType.Linear);
        progressTween.SetEase(Tween.EaseType.In);
        progressTween.Finished += CompleteCapture;
    }

    private void StopCaptureBar()
    {
        if (captureProgressBar.Value == 100 && capturingTeam == Team.NEUTRAL)
        {
            return;
        }
        progressTween?.Kill();
        progressTween = CreateTween();
        progressTween.TweenProperty(captureProgressBar, "value", 0, captureTime * (captureProgressBar.Value / 100));
        progressTween.SetTrans(Tween.TransitionType.Linear);
        progressTween.SetEase(Tween.EaseType.In);
        progressTween.Finished += StartCaptureBar;
    }

    /// <summary>The bar filled: the capturing team now owns the base.</summary>
    private void CompleteCapture()
    {
        Team = capturingTeam;
        ShowOwner();
        EmitSignalBaseCaptured(capturingTeam);
    }

    private void CapturableBaseBodyEntered(Node body) => CountActor(body, 1);
    private void CapturableBaseBodyExited(Node body) => CountActor(body, -1);

    private void CountActor(Node body, int change)
    {
        switch (body)
        {
            case Actor { Team: Team.ENEMY }:
                enemyCount += change;
                break;
            case Actor { Team: Team.PLAYER }:
                playerCount += change;
                break;
            default:
                return;
        }
        Capture();
    }
}
