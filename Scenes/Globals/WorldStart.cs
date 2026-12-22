namespace DuchyOfThorns;

/// <summary>
/// How a <see cref="World"/> scene should set itself up when it starts.
/// <see cref="SceneChanger"/> hands it to the next World, which reads it in _Ready.
/// </summary>
public abstract record WorldStart
{
	/// <summary>A new game: a new player at the spawn point.</summary>
	/// <param name="Class">The class the player starts as.</param>
	public sealed record NewGame(DamageType Class = DamageType.PHYSICAL) : WorldStart;

	/// <summary>The same player continues on another map, or restarts this one.</summary>
	public sealed record CarryOver(PlayerSave Player) : WorldStart;

	/// <summary>The world and player as they were saved.</summary>
	public sealed record FromSave(SaveFile Save) : WorldStart;
}
