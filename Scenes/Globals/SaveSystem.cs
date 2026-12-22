using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace DuchyOfThorns;

/// <summary>
/// Writes and reads the save file. The file holds one <see cref="SaveFile"/> as JSON.
///
/// Writing happens on another thread, so it never holds up the game. The new save is written next to the
/// old one and checked before it takes its place, and the old one is kept as a backup.
/// </summary>
public static class SaveSystem
{
	private const string SaveDir = "user://saves/";
	private const string SavePath = SaveDir + "save.dat";
	private const string BackupPath = SaveDir + "save.bak";
	private const string NewPath = SaveDir + "save.new";
	/// <summary>
	/// Only obfuscates the save file so it can't be edited casually. It ships inside the game
	/// binary (and is in git history), so it is not a secret and gives no real protection.
	/// </summary>
	private const string SaveObfuscationKey = "Big8008135!";

	private static readonly Lock gate = new();
	/// <summary>The newest save that still has to be written.</summary>
	private static SaveFile? waiting;
	private static bool writing;
	private static Task writer = Task.CompletedTask;

	/// <summary>Raised on the main thread when a save begins.</summary>
	public static event Action? Started;
	/// <summary>Raised on the main thread when a save could not be written.</summary>
	public static event Action? Failed;

	/// <summary>True when there is a save file this version of the game can load.</summary>
	public static bool HasSave => Read(reportProblems: false) is not null;

	/// <summary>
	/// Writes a save in the background. Nothing in it may change afterwards. When saves come faster than they
	/// can be written, only the newest one is.
	/// </summary>
	public static void Save(SaveFile save)
	{
		lock (gate)
		{
			waiting = save;
			if (!writing)
			{
				writing = true;
				writer = Task.Run(WriteWaiting);
			}
		}
		Started?.Invoke();
	}

	/// <summary>Waits until everything is written. For when the app is about to stop, and before reading.</summary>
	public static void Flush()
	{
		Task current;
		lock (gate)
		{
			current = writer;
		}
		current.Wait();
	}

	private static void WriteWaiting()
	{
		while (true)
		{
			SaveFile save;
			lock (gate)
			{
				if (waiting is null)
				{
					writing = false;
					return;
				}
				save = waiting;
				waiting = null;
			}
			if (!TryWrite(save))
			{
				Callable.From(() => Failed?.Invoke()).CallDeferred();
			}
		}
	}

	private static bool TryWrite(SaveFile save)
	{
		try
		{
			Directory.CreateDirectory(ProjectSettings.GlobalizePath(SaveDir));
			using (var file = Godot.FileAccess.OpenEncryptedWithPass(NewPath, Godot.FileAccess.ModeFlags.Write, SaveObfuscationKey))
			{
				if (file is null)
				{
					GD.PushError($"Failed to save data: {Godot.FileAccess.GetOpenError()}");
					return false;
				}
				file.StoreString(SaveJsonContext.Write(save));
			}
			// The file is only really written when it closes, which reports no errors. Reading it back does.
			if (ReadFile(NewPath, reportProblems: true) is null)
			{
				return false;
			}
			string path = ProjectSettings.GlobalizePath(SavePath);
			if (File.Exists(path))
			{
				File.Copy(path, ProjectSettings.GlobalizePath(BackupPath), overwrite: true);
			}
			// Replaces the old save in one step, so there is a complete save at every moment.
			File.Move(ProjectSettings.GlobalizePath(NewPath), path, overwrite: true);
			return true;
		}
		catch (Exception e) // Whatever it is, the next save must still get its chance.
		{
			GD.PushError($"Failed to save data: {e.Message}");
			return false;
		}
	}

	/// <summary>
	/// Reads and checks the save file, or the backup when that one is damaged.
	/// Null if there is none, or none that this version can load.
	/// </summary>
	public static SaveFile? Read(bool reportProblems = true)
	{
		Flush();
		return ReadFile(SavePath, reportProblems) ?? ReadFile(BackupPath, reportProblems);
	}

	private static SaveFile? ReadFile(string path, bool reportProblems)
	{
		if (!Godot.FileAccess.FileExists(path))
		{
			return null;
		}
		using var saveFile = Godot.FileAccess.OpenEncryptedWithPass(path, Godot.FileAccess.ModeFlags.Read, SaveObfuscationKey);
		if (saveFile is null)
		{
			if (reportProblems)
			{
				GD.PushError($"Failed to load {path}: {Godot.FileAccess.GetOpenError()}");
			}
			return null;
		}
		SaveFile? save = SaveJsonContext.Parse(saveFile.GetAsText());
		if (save is null && reportProblems)
		{
			GD.PushWarning($"Ignoring {path}: it is unreadable or from another version of the game.");
		}
		return save;
	}
}
