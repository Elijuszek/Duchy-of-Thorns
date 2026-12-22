namespace DuchyOfThorns;

/// <summary>
/// The character from close by, in a picture of its own. Dragging turns it around.
/// </summary>
public partial class CharacterPreview : TextureRect
{
    private const float IdleSeconds = 1.57f;

    [Export] private CharacterModel model = null!;
    [Export] private SubViewport viewport = null!;
    /// <summary>Radians for each pixel that is dragged.</summary>
    [Export] private float turnSpeed = 0.012f;

    private StringName clip = CharacterAnimations.Of(WeaponStyle.FISTS, Movement.IDLE);
    private float progress;

    public override void _Ready() => Texture = viewport.GetTexture();

    /// <summary>Makes it look like a character in the world.</summary>
    public void Dress(CharacterSprite character)
    {
        model.Dress(CharacterRenderer.Current!.Meshes.Get(character.Look), character.TeamColor);
        clip = CharacterAnimations.Of(character.Style, Movement.IDLE);
    }

    public override void _Process(double delta)
    {
        progress = Mathf.PosMod(progress + (float)delta / IdleSeconds, 1);
        model.Pose(clip, progress);
    }

    /// <summary>Also for a finger: Godot makes mouse events of those.</summary>
    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion { ButtonMask: MouseButtonMask.Left } drag)
        {
            model.RotateY(drag.Relative.X * turnSpeed);
        }
    }
}
