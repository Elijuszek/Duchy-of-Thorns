namespace DuchyOfThorns;

/// <summary>
/// The ground around the main building. Whoever has the most people here for long enough takes it.
/// </summary>
public partial class CapturableBase : Node2D
{
    [Signal] public delegate void BaseCapturedEventHandler(Team newTeam);

    [Export] Color neutralColor = new Color(1, 1, 1);
    [Export] Color playerColor = new Color(0.431373f, 0.043137f, 0.043137f);
    [Export] Color enemyColor = new Color(0.133333f, 0.345098f, 0.796078f);
    [Export] public Team Team { get; set; } = Team.NEUTRAL;
    [Export] private TextureProgressBar captureProgressBar = null!;
    [Export] private CollisionShape2D captureArea = null!;
    [Export] private double captureTime = 60d;
    private Tween? progressTween;
    private int playerCount;
    private int enemyCount;
    /// <summary>The team with the most people here; neutral when there are as many of both.</summary>
    private Team capturingTeam = Team.NEUTRAL;
    /// <summary>The team whose colour the bar has.</summary>
    private Team barTeam = Team.NEUTRAL;

    public override void _Ready()
    {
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
        barTeam = Team;
        captureProgressBar.TintProgress = ColourOf(Team);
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
        MoveCaptureBar();
    }

    private Team GetMajority()
    {
        return (enemyCount == playerCount) ? Team.NEUTRAL :
               (enemyCount > playerCount) ? Team.ENEMY : Team.PLAYER;
    }

    /// <summary>
    /// Fills the bar for whoever has the upper hand, or for the owner when nobody has. A bar of the other
    /// team has to empty first.
    /// </summary>
    private void MoveCaptureBar()
    {
        progressTween?.Kill();
        Team winning = capturingTeam == Team.NEUTRAL ? Team : capturingTeam;
        double value = captureProgressBar.Value;
        if (barTeam != winning && value > 0)
        {
            progressTween = CreateTween();
            progressTween.TweenProperty(captureProgressBar, "value", 0, captureTime * value / 100);
            progressTween.Finished += MoveCaptureBar;
            return;
        }
        barTeam = winning;
        captureProgressBar.TintProgress = ColourOf(barTeam);
        if (barTeam == Team.NEUTRAL || (barTeam == Team && value >= 100))
        {
            return;
        }
        progressTween = CreateTween();
        progressTween.TweenProperty(captureProgressBar, "value", 100, captureTime * (1 - value / 100));
        progressTween.Finished += CompleteCapture;
    }

    /// <summary>The bar filled: that team owns the base, or keeps it.</summary>
    private void CompleteCapture()
    {
        if (barTeam != Team)
        {
            SetTeam(barTeam);
        }
    }

    /// <summary>Only there while somebody is taking the base.</summary>
    private void CaptureBarValueChanged(double value) => captureProgressBar.Visible = value < 100;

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
