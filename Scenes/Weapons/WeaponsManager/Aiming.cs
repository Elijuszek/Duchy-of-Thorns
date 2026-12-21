namespace DuchyOfThorns;

/// <summary>
/// Class for aiming functionality
/// </summary>
public partial class Aiming : Sprite2D
{
    private Tween? tween;
    public override void _Ready() => Visible = false;
    public void StartAiming(bool canAim, float startScale, float endScale, float duration, float delay)
    {
        Scale = new Vector2(Scale.X, startScale);
        Visible = canAim;
        // Physics ticks, so physics interpolation draws the scale change smoothly.
        tween = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        tween.TweenInterval(delay);
        tween.SetTrans(Tween.TransitionType.Linear);
        tween.SetEase(Tween.EaseType.In);
        tween.TweenProperty(this, "scale:y", endScale, duration);
    }
    public float GetDirection()
    {
        tween?.Stop();
        Visible = false;
        float spread = Texture.GetHeight() / 2 * Scale.Y;
        return Utilities.GetRandomFloat(-spread, spread);
    }
    public void Cancel()
    {
        tween?.Stop();
        Visible = false;
    }
}
