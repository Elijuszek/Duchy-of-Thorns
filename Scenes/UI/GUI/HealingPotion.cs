using Godot.Collections;

namespace DuchyOfThorns;

public partial class HealingPotion : TextureButton
{
	[Export] public Array<AnimatedSprite2D> sprites = null!;
    protected Globals globals = null!;
    private int pressCount;

    public override void _Ready()
    {
        globals = Globals.Instance;

        foreach (AnimatedSprite2D sprite in sprites)
        {
            sprite.Visible = false;
            sprite.Play("default");
        }

        sprites[0].Visible = true;
    }

    private void OnPressed()
    {
        if (pressCount < 3)
        {
            sprites[pressCount].Visible = false;
            pressCount++;
            sprites[pressCount].Visible = true;

            globals.DrinkHealingPotion(50);
        }
    }
}
