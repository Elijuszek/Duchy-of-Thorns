namespace DuchyOfThorns;

/// <summary>One 3D character: the body, its armour and the weapon in its hand.</summary>
public partial class HumanModel : Node3D
{
    private static readonly StringName teamColorParameter = "team_color";

    [Export] private AnimationPlayer animationPlayer = null!;
    [Export] private GeometryInstance3D body = null!;
    [Export] private GeometryInstance3D armour = null!;

    public bool Armoured
    {
        get => armour.Visible;
        set => armour.Visible = value;
    }

    public void SetTeamColor(Color color) => body.SetInstanceShaderParameter(teamColorParameter, color);

    /// <summary>Turns the character to a direction on the screen.</summary>
    public void Face(Vector2 direction) => Rotation = new Vector3(0, Mathf.Atan2(direction.X, direction.Y), 0);

    public double LengthOf(StringName animation) => animationPlayer.GetAnimation(animation).Length;

    /// <summary>Shows one moment of an animation. The caller keeps the time, so nothing runs on its own.</summary>
    public void Pose(StringName animation, double time)
    {
        if (animationPlayer.CurrentAnimation != animation)
        {
            animationPlayer.Play(animation);
        }
        animationPlayer.Seek(time, true);
    }
}
