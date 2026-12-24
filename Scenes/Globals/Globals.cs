global using Godot;
global using System;
global using System.Linq;
global using System.Globalization;
namespace DuchyOfThorns;

/// <summary>
/// Autoloaded event bus for gameplay events that cross scenes: a weapon fires a projectile
/// that the world's ProjectileManager spawns, a troop drops coins that the LootManager spawns.
/// Saving is in <see cref="SaveSystem"/> and scene changes in <see cref="SceneChanger"/>.
/// </summary>
public partial class Globals : Node
{
	/// <summary>The autoloaded instance. Set before any scene node's _Ready runs.</summary>
	public static Globals Instance { get; private set; } = null!;

	[Signal] public delegate void CoinsDroppedEventHandler(int coins, Vector2 position, bool explosive);
	[Signal] public delegate void BloodSpilledEventHandler(Vector2 position, float rotation);
	[Signal] public delegate void DamageShownEventHandler(int amount, DamagePopupType type, Node2D target);

	/// <summary>C# events, because a signal can't carry these.</summary>
	public event Action<Shot>? ProjectileFired;
	/// <summary>An enemy leaves something: the item and the place.</summary>
	public event Action<ItemInfo, Vector2>? ItemDropped;
	/// <summary>A ring that spreads over the ground from a skill: the place, the reach in pixels and the colour.</summary>
	public event Action<Vector2, float, Color>? SkillShown;
	/// <summary>An arrow hit a tree, a wall or a building: its kind, the place on the ground below it, its angle, and what it hit.</summary>
	public event Action<ProjectileType, Vector2, float, Node>? ArrowStopped;

	public override void _EnterTree() => Instance = this;

	public void FireProjectile(Shot shot) => ProjectileFired?.Invoke(shot);
	public void ShowSkill(Vector2 position, float range, Color color) => SkillShown?.Invoke(position, range, color);
	public void StopArrow(ProjectileType type, Vector2 position, float rotation, Node body) => ArrowStopped?.Invoke(type, position, rotation, body);
	public void DropItem(ItemInfo item, Vector2 position) => ItemDropped?.Invoke(item, position);
	public void DropCoins(int coins, Vector2 position, bool explosive) => EmitSignalCoinsDropped(coins, position, explosive);
	public void SpillBlood(Vector2 position, float rotation) => EmitSignalBloodSpilled(position, rotation);
	public void ShowDamage(int amount, DamagePopupType type, Node2D target) => EmitSignalDamageShown(amount, type, target);
}
