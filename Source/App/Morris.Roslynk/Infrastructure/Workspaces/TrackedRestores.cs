using Microsoft.CodeAnalysis;

namespace Morris.Roslynk.Infrastructure.Workspaces;

/// <summary>
/// The <c>project.assets.json</c> each project was loaded with, or the lack of one. Package and framework
/// references come from that file, so a solution opened before it was restored lacks them until it is reloaded.
/// The files are compared by stamp on use rather than on watcher events, as <see cref="TrackedAnalyzers"/> are:
/// they live under obj, which the watcher ignores. NuGet leaves the file alone when a restore changes nothing.
/// </summary>
public sealed class TrackedRestores
{
	/// <summary>How far above the intermediate assembly to look: configuration, platform, framework and runtime folders, then obj.</summary>
	private const int IntermediateLevels = 5;

	/// <summary>Matches no real stamp, so the file counts as changed on the first use.</summary>
	private const string UnknownStamp = "";

	private readonly Dictionary<string, string?> Stamps;
	private readonly Lock StateGate = new();

	private TrackedRestores(Dictionary<string, string?> stamps)
	{
		Stamps = stamps;
	}

	/// <summary>
	/// Tracks the assets file of every project in <paramref name="solution"/>. One written since
	/// <paramref name="loadStartedUtc"/> may have been missed by the load, so it counts as changed.
	/// </summary>
	internal static TrackedRestores Of(Solution solution, DateTime loadStartedUtc)
	{
		var stamps = new Dictionary<string, string?>(StringComparer.Ordinal);
		foreach (Project project in solution.Projects)
		{
			List<string> candidates = AssetsFileCandidates(project);
			string? existing = candidates.Find(File.Exists);
			foreach (string path in existing is null ? candidates : [existing])
			{
				// Stamped before the time check, so a file written between the two is never taken as the loaded one.
				string? stamp = FileStamp.Of(path);
				stamps[path] = WrittenDuringLoad(path, loadStartedUtc) ? UnknownStamp : stamp;
			}
		}

		return new TrackedRestores(stamps);
	}

	/// <summary>
	/// Whether a restore wrote any assets file since the last call (or since the load). Each change is reported
	/// once, so concurrent callers ask for one reload. A missing file is not a change: a clean, or a restore under
	/// way, leaves the loaded references usable.
	/// </summary>
	public bool TakeChange()
	{
		lock (StateGate)
		{
			bool changed = false;
			foreach ((string path, string? previous) in Stamps.ToArray())
			{
				if (FileStamp.Of(path) is not string stamp || string.Equals(stamp, previous, StringComparison.Ordinal))
					continue;

				Stamps[path] = stamp;
				changed = true;
			}

			return changed;
		}
	}

	/// <summary>
	/// Where the project's assets file can be: the folders above its intermediate assembly, nearest first (which
	/// covers a moved obj folder, such as the artifacts layout), then obj beside the project. MSBuild properties
	/// are not available to name the one file.
	/// </summary>
	private static List<string> AssetsFileCandidates(Project project)
	{
		var candidates = new List<string>();
		void Add(string folder)
		{
			string path = FileStamp.NormalizePath(Path.Combine(folder, RestoreLogs.AssetsFileName));
			if (!candidates.Contains(path, StringComparer.Ordinal))
				candidates.Add(path);
		}

		string? folder = Path.GetDirectoryName(project.CompilationOutputInfo.AssemblyPath);
		for (int level = 0; level < IntermediateLevels && !string.IsNullOrEmpty(folder); level++)
		{
			Add(folder);
			folder = Path.GetDirectoryName(folder);
		}

		if (Path.GetDirectoryName(project.FilePath) is string projectFolder)
			Add(Path.Combine(projectFolder, "obj"));

		return candidates;
	}

	/// <summary>A write time in the future (clock skew) does not count, or every load would ask for another.</summary>
	private static bool WrittenDuringLoad(string path, DateTime loadStartedUtc)
	{
		try
		{
			DateTime written = File.GetLastWriteTimeUtc(path);
			return written >= loadStartedUtc && written <= DateTime.UtcNow;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return false;
		}
	}
}
