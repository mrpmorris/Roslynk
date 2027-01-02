using Morris.Roslynk.Infrastructure.Lifecycle;
using Morris.Roslynk.Infrastructure.Writing;

namespace Morris.Roslynk.Infrastructure.Watching;

/// <summary>
/// The OS-facing half of the watcher: owns the <see cref="FileSystemWatcher"/>s over the directories that
/// back the loaded documents and build files, debounces their noisy event bursts (editors save in 2-3
/// events), and hands each batch of changed paths to <see cref="SolutionFileSync"/>. Deliberately thin and
/// best-effort; a dropped, late, or duplicated event only costs freshness, never safety, because the
/// apply pipeline's stale-write guard is what protects the user. Errors a reload would not fix are kept in its
/// own <see cref="Diagnostics"/>.
/// </summary>
public sealed class SolutionFileWatcher : IInstanceWatcher
{
	private const int DebounceMilliseconds = 250;

	/// <summary>
	/// An overflow costs a full reload, and recursive watches see bin/obj/node_modules bursts the sync ignores, so
	/// use the largest buffer every share accepts (the default is 8 KB, about 60 notifications on Windows).
	/// </summary>
	private const int InternalBufferBytes = 64 * 1024;

	private readonly SolutionFileSync Sync;
	private readonly List<FileSystemWatcher> Watchers = [];
	private readonly HashSet<string> Pending = new(AtomicFileWriter.PathComparer);
	private readonly Lock StateGate = new();
	private readonly Timer Debounce;
	private bool Disposed;

	/// <summary>
	/// The watcher whose EnableRaisingEvents is running, and on which thread: only its synchronous errors are
	/// start errors. Errors from watchers already running are classified like any later error.
	/// </summary>
	private FileSystemWatcher? Starting;
	private int StartingThread;

	public WatchDiagnostics Diagnostics { get; } = new();

	public SolutionFileWatcher(SolutionFileSync sync)
	{
		Sync = sync ?? throw new ArgumentNullException(nameof(sync));
		Debounce = new Timer(_ => Flush(), state: null, Timeout.Infinite, Timeout.Infinite);

		try
		{
			foreach (WatchTarget target in sync.WatchTargets())
				TryWatch(target);
		}
		catch
		{
			// Never leave started watchers running behind a constructor that threw.
			Dispose();
			throw;
		}
	}

	private void TryWatch(WatchTarget target)
	{
		if (!Directory.Exists(target.Directory))
			return;

		FileSystemWatcher? watcher = null;
		try
		{
			watcher = new FileSystemWatcher(target.Directory)
			{
				IncludeSubdirectories = target.Recursive,
				InternalBufferSize = InternalBufferBytes,
				// DirectoryName: a directory created, moved in, renamed or moved out raises one event for itself and
				// none for the files it holds.
				NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size,
			};

			watcher.Changed += OnChanged;
			watcher.Created += OnChanged;
			watcher.Deleted += OnChanged;
			watcher.Renamed += OnRenamed;
			// Subscribed before raising starts: on Linux a watch that cannot be added (e.g. the inotify watch limit)
			// is reported only through this event, synchronously from EnableRaisingEvents on .NET 10 but
			// asynchronously on .NET 11 (the tool rolls forward), so OnWatcherError classifies it by the error, not
			// by when it arrives.
			watcher.Error += OnError;
			lock (StateGate)
			{
				Starting = watcher;
				StartingThread = Environment.CurrentManagedThreadId;
			}

			try
			{
				watcher.EnableRaisingEvents = true;
			}
			finally
			{
				lock (StateGate)
					Starting = null;
			}

			Watchers.Add(watcher);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
		{
			// Thrown rather than raised: the inotify instance limit, a Windows open failure, or a directory that
			// vanished since the check above (which needs no watch, as before).
			watcher?.Dispose();
			if (!Directory.Exists(target.Directory))
				return;

			lock (StateGate)
			{
				if (!Disposed)
					Sync.OnWatcherError(Diagnostics, target.Directory, exception, whileStarting: true);
			}
		}
	}

	private void OnChanged(object sender, FileSystemEventArgs e)
	{
		// A directory's own Changed event only says a file inside it was written, which that file's event covers.
		if (e.ChangeType == WatcherChangeTypes.Changed && Directory.Exists(e.FullPath))
			return;

		Queue(e.FullPath);
	}

	private void OnRenamed(object sender, RenamedEventArgs e)
	{
		Queue(e.OldFullPath);
		Queue(e.FullPath);
	}

	private void OnError(object sender, ErrorEventArgs e)
	{
		// Under the gate so that once Dispose has returned, a replaced watcher no longer dirties the instance.
		lock (StateGate)
		{
			if (Disposed)
				return;
			bool whileStarting = ReferenceEquals(sender, Starting) && StartingThread == Environment.CurrentManagedThreadId;
			Sync.OnWatcherError(Diagnostics, ((FileSystemWatcher)sender).Path, e.GetException(), whileStarting);
		}
	}

	/// <summary>Raises <paramref name="error"/> as <paramref name="sender"/> would, so tests drive the real gating.</summary>
	internal void RaiseErrorForTest(FileSystemWatcher sender, Exception error) => OnError(sender, new ErrorEventArgs(error));

	private void Queue(string path)
	{
		lock (StateGate)
		{
			if (Disposed)
				return;
			Pending.Add(path);
			Debounce.Change(DebounceMilliseconds, Timeout.Infinite);
		}
	}

	private void Flush()
	{
		string[] paths;
		lock (StateGate)
		{
			if (Disposed)
				return;
			paths = [.. Pending];
			Pending.Clear();
		}

		_ = HandleAsync(paths);
	}

	private async Task HandleAsync(IReadOnlyList<string> paths)
	{
		try
		{
			await Sync.OnFilesChangedAsync(paths);
		}
		catch
		{
			// Freshness is best-effort; the stale-write guard protects correctness regardless.
		}
	}

	public void Dispose()
	{
		lock (StateGate)
		{
			if (Disposed)
				return;
			Disposed = true;
		}

		Debounce.Dispose();
		foreach (FileSystemWatcher watcher in Watchers)
		{
			watcher.EnableRaisingEvents = false;
			watcher.Dispose();
		}
	}
}
