namespace DuchyOfThorns;

/// <summary>
/// A button that is the sheath of a sword. The handle comes out while the button is pointed at, held or chosen with
/// the keyboard, and a click draws the sword a bit. Connect what the button does to <see cref="Drawn"/> instead of
/// pressed, so the sword is seen before another screen covers it.
/// </summary>
public partial class SheathButton : Button
{
    private static readonly StringName reveal = "Reveal";
    private static readonly StringName draw = "Draw";

    /// <summary>The sword is out, a moment after the click.</summary>
    [Signal] public delegate void DrawnEventHandler();

    [Export] private AnimationPlayer animationPlayer = null!;
    /// <summary>How long the sword takes to join the drawing from where it is, when a quick tap leaves no time for the handle.</summary>
    [Export] private float blendSeconds = 0.08f;

    private bool revealed;
    private bool drawing;

    /// <summary>A finger that is lifted no longer points at anything.</summary>
    private bool WantsHandle => !Disabled && (ButtonPressed || (IsHovered() && !Controls.UsesTouch) || HasFocus(true));

    /// <summary>Connected deferred, because the button learns that it is hovered or held after the signal.</summary>
    private void Refresh()
    {
        if (drawing || revealed == WantsHandle)
        {
            return;
        }
        revealed = !revealed;
        // Both go on from where the sword is.
        if (revealed)
        {
            animationPlayer.Play(reveal);
        }
        else
        {
            animationPlayer.PlayBackwards(reveal);
        }
    }

    private void OnPressed()
    {
        if (!drawing)
        {
            drawing = true;
            animationPlayer.Play(draw, blendSeconds);
        }
    }

    /// <summary>Called by the animation when the sword is out.</summary>
    private void FinishDrawing() => EmitSignalDrawn();

    private void OnAnimationFinished(StringName animation)
    {
        if (animation == draw)
        {
            drawing = false;
            revealed = true;
            Refresh();
        }
    }
}
