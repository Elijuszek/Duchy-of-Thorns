namespace DuchyOfThorns;

/// <summary>
/// Fists, swords, axes and spears. Everyone who is in the hit area during the middle of the swing is hit.
/// Each kind is a scene with different exports.
/// </summary>
public partial class Melee : Weapon
{
    [Export] private CollisionShape2D collisionShape = null!;
    /// <summary>When the swing starts and stops hitting, from 0 to 1.</summary>
    [Export] private float hitStart = 0.36f;
    [Export] private float hitEnd = 0.6f;
    [Export] private float knockBack;
    /// <summary>One of these is played for each hit; without any it is always the same sound.</summary>
    [Export] private AudioStream[] hitSounds = [];

    private bool hitting;
    /// <summary>The piece of wall that this swing has hit. The towers of a gate and its door are separate bodies.</summary>
    private WallPiece? hitWall;

    public override void Initialize(Actor wielder)
    {
        base.Initialize(wielder);
        // It has to stay monitorable: Godot doesn't let other areas notice what never moves, such as walls.
        Area2D hitArea = collisionShape.GetParent<Area2D>();
        hitArea.CollisionMask = CollisionLayers.WithOpponentsOf(hitArea.CollisionMask, team) | CollisionLayers.GatesFor(team);
    }

    public override void Attack()
    {
        base.Attack();
        attackSound.PitchScale = Utilities.GetRandomFloat(0.85f, 1.05f);
        attackSound.Play();
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        SetHitting(AttackProgress >= hitStart && AttackProgress < hitEnd);
        if (AttackProgress >= 1)
        {
            Finish();
        }
    }

    public override void Cancel()
    {
        base.Cancel();
        SetHitting(false);
    }

    private void SetHitting(bool value)
    {
        if (hitting == value)
        {
            return;
        }
        hitting = value;
        hitWall = null;
        // Deferred: an attack can be cancelled from a physics callback, where shapes can't change.
        collisionShape.SetDeferred(CollisionShape2D.PropertyName.Disabled, !value);
    }

    private void Area2DBodyEntered(Node body)
    {
        if (WallPiece.Of(body) is WallPiece wall)
        {
            if (wall != hitWall)
            {
                hitWall = wall;
                wall.TakeHit(Wielder!.CreateHit(AttackDamage, DamageType));
                PlayHit();
            }
            return;
        }
        if (body is not Actor actor || actor.Team == team || actor.IsHighUp != Wielder!.IsHighUp)
        {
            return;
        }
        // Before the hit: a troop that dies from it no longer moves.
        if (knockBack > 0 && actor.InBattle)
        {
            actor.HandleKnockback(knockBack, GlobalPosition);
        }
        actor.HandleHit(Wielder.CreateHit(AttackDamage, DamageType), GlobalPosition);
        PlayHit();
    }

    private void PlayHit()
    {
        if (hitSounds.Length > 0)
        {
            deliverSound.Stream = hitSounds[Random.Shared.Next(hitSounds.Length)];
        }
        deliverSound.Play();
    }
}
