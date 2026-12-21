namespace DuchyOfThorns;

/// <summary>
/// Writes and reads the save file. The file holds one <see cref="SaveFile"/> as JSON.
/// </summary>
public static class SaveSystem
{
	private const string SaveDir = "user://saves/";
	private const string SavePath = SaveDir + "save.dat";
	/// <summary>
	/// Only obfuscates the save file so it can't be edited casually. It ships inside the game
	/// binary (and is in git history), so it is not a secret and gives no real protection.
	/// </summary>
	private const string SaveObfuscationKey = "Big8008135!";

	/// <summary>True when there is a save file this version of the game can load.</summary>
	public static bool HasSave => Read(reportProblems: false) is not null;

	public static bool Save(World world)
	{
		if (!DirAccess.DirExistsAbsolute(SaveDir))
		{
			DirAccess.MakeDirRecursiveAbsolute(SaveDir);
		}
		using var saveFile = Godot.FileAccess.OpenEncryptedWithPass(SavePath, Godot.FileAccess.ModeFlags.Write, SaveObfuscationKey);
		if (saveFile is null)
		{
			GD.PushError($"Failed to save data: {Godot.FileAccess.GetOpenError()}");
			return false;
		}
		saveFile.StoreString(SaveJsonContext.Write(new SaveFile(SaveFile.CurrentVersion, world.Save())));
		return true;
	}

	/// <summary>Reads and checks the save file; null if it is missing, unreadable or from another version.</summary>
	public static SaveFile? Read(bool reportProblems = true)
	{
		if (!Godot.FileAccess.FileExists(SavePath))
		{
			return null;
		}
		using var saveFile = Godot.FileAccess.OpenEncryptedWithPass(SavePath, Godot.FileAccess.ModeFlags.Read, SaveObfuscationKey);
		if (saveFile is null)
		{
			if (reportProblems)
			{
				GD.PushError($"Failed to load data: {Godot.FileAccess.GetOpenError()}");
			}
			return null;
		}
		SaveFile? save = SaveJsonContext.Parse(saveFile.GetAsText());
		if (save is null || save.Version != SaveFile.CurrentVersion)
		{
			if (reportProblems)
			{
				GD.PushWarning("Ignoring the save file: it is unreadable or from an older version of the game.");
			}
			return null;
		}
		return save;
	}
}
