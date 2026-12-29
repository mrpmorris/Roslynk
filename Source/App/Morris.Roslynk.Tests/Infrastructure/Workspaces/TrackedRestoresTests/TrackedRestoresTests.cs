using Microsoft.CodeAnalysis;
using Morris.Roslynk.Infrastructure.Lifecycle;
using Morris.Roslynk.Infrastructure.Workspaces;

namespace Morris.Roslynk.Tests.Infrastructure.Workspaces.TrackedRestoresTests;

public class TrackedRestoresTests : MutatingTestBase
{
	[Fact]
	public async Task WhenASolutionOpenedUnrestoredIsRestored_ThenTheNextCallReturnsASnapshotWithItsReferences()
	{
		string solutionPath = Scratch(TestSolutions.CreateScratchMultiTargetSolution);
		Action restore = Unrestore(solutionPath);
		RoslynInstance instance = await Registry.GetOrBeginAsync(solutionPath);
		Assert.NotEmpty(await MissingFrameworkErrorsAsync(instance));

		restore();
		RoslynInstance same = await Registry.GetOrBeginAsync(solutionPath);

		Assert.Same(instance, same);
		Assert.Equal(SolutionStatus.Ready, instance.CurrentModel.Status);
		Assert.Empty(await MissingFrameworkErrorsAsync(instance));
	}

	[Fact]
	public async Task WhenNothingWasRestoredSinceTheLoad_ThenTheSnapshotIsNotReplaced()
	{
		string solutionPath = Scratch(TestSolutions.CreateScratchMultiTargetSolution);
		RoslynInstance instance = await Registry.GetOrBeginAsync(solutionPath);
		Solution before = instance.CurrentSolution;

		await Registry.GetOrBeginAsync(solutionPath);

		Assert.Same(before, instance.CurrentSolution);
	}

	[Fact]
	public async Task WhenTheRestoreOutputIsDeleted_ThenTheSnapshotIsNotReplaced()
	{
		string solutionPath = Scratch(TestSolutions.CreateScratchMultiTargetSolution);
		RoslynInstance instance = await Registry.GetOrBeginAsync(solutionPath);
		Solution before = instance.CurrentSolution;

		Unrestore(solutionPath);
		await Registry.GetOrBeginAsync(solutionPath);

		Assert.Same(before, instance.CurrentSolution);
	}

	[Fact]
	public async Task WhenARestoreFinishesDuringTheInitialLoad_ThenTheSameCallReloadsOnce()
	{
		string solutionPath = Scratch(TestSolutions.CreateScratchMultiTargetSolution);
		AddRestoreDuringLoad(solutionPath);
		File.Move(AssetsFile(solutionPath), PendingAssetsFile(solutionPath));

		RoslynInstance instance = await Registry.GetOrBeginAsync(solutionPath);

		// The build put the file back after it had resolved the references, so only a second load can have them.
		Assert.False(File.Exists(PendingAssetsFile(solutionPath)));
		await AssertTheNextCallReturnsTheReferencesAndTheOneAfterDoesNotReloadAsync(instance, solutionPath, expectReload: false);
	}

	[Fact]
	public async Task WhenAnotherRestoreFinishesDuringTheReload_ThenTheNextCallReloadsOnce()
	{
		string solutionPath = Scratch(TestSolutions.CreateScratchMultiTargetSolution);
		AddRestoreDuringLoad(solutionPath);
		RoslynInstance instance = await Registry.GetOrBeginAsync(solutionPath);
		Assert.Empty(await MissingFrameworkErrorsAsync(instance));

		File.Move(AssetsFile(solutionPath), PendingAssetsFile(solutionPath));
		File.WriteAllText(AssetsFile(solutionPath), UnusableAssets);
		Solution loaded = instance.CurrentSolution;
		await Registry.GetOrBeginAsync(solutionPath);
		Assert.False(File.Exists(PendingAssetsFile(solutionPath)));
		Assert.NotSame(loaded, instance.CurrentSolution);

		await AssertTheNextCallReturnsTheReferencesAndTheOneAfterDoesNotReloadAsync(instance, solutionPath);
	}

	[Fact]
	public async Task WhenAnAssetsFileIsRewrittenTwiceBeforeTheNextCall_ThenOneReloadPicksUpTheLastOne()
	{
		string solutionPath = Scratch(TestSolutions.CreateScratchMultiTargetSolution);
		Action restore = Unrestore(solutionPath);
		RoslynInstance instance = await Registry.GetOrBeginAsync(solutionPath);
		Assert.NotEmpty(await MissingFrameworkErrorsAsync(instance));

		File.WriteAllText(AssetsFile(solutionPath), UnusableAssets);
		restore();

		await AssertTheNextCallReturnsTheReferencesAndTheOneAfterDoesNotReloadAsync(instance, solutionPath);
	}

	[Fact]
	public async Task WhenAnAssetsFileIsRewritten_ThenTheChangeIsReportedOnce()
	{
		string solutionPath = Scratch(TestSolutions.CreateScratchSimpleSolution);
		using SolutionWorkspace workspace = await SolutionWorkspace.LoadAsync(solutionPath);
		Assert.False(workspace.TrackedRestores.TakeChange());

		File.AppendAllText(AssetsFiles(solutionPath).Single(), "\n");

		Assert.True(workspace.TrackedRestores.TakeChange());
		Assert.False(workspace.TrackedRestores.TakeChange());
	}

	[Fact]
	public async Task WhenAnAssetsFileWasWrittenDuringTheLoad_ThenItCountsAsChangedOnce()
	{
		string solutionPath = Scratch(TestSolutions.CreateScratchSimpleSolution);
		using SolutionWorkspace workspace = await SolutionWorkspace.LoadAsync(solutionPath);
		DateTime written = File.GetLastWriteTimeUtc(AssetsFiles(solutionPath).Single());

		TrackedRestores subject = TrackedRestores.Of(workspace.Solution, loadStartedUtc: written.AddSeconds(-1));

		Assert.True(subject.TakeChange());
		Assert.False(subject.TakeChange());
	}

	[Fact]
	public async Task WhenAnAssetsFileIsDatedInTheFuture_ThenItDoesNotCountAsWrittenDuringTheLoad()
	{
		string solutionPath = Scratch(TestSolutions.CreateScratchSimpleSolution);
		File.SetLastWriteTimeUtc(AssetsFiles(solutionPath).Single(), DateTime.UtcNow.AddDays(1));

		using SolutionWorkspace workspace = await SolutionWorkspace.LoadAsync(solutionPath);

		Assert.False(workspace.TrackedRestores.TakeChange());
	}

	[Fact]
	public async Task WhenObjIsMovedByTheArtifactsLayout_ThenARestoreThereIsNoticed()
	{
		string solutionPath = Scratch(TestSolutions.CreateScratchSimpleSolution);
		Unrestore(solutionPath);
		string root = Path.GetDirectoryName(solutionPath)!;
		File.WriteAllText(
			Path.Combine(root, "Directory.Build.props"),
			"<Project><PropertyGroup><UseArtifactsOutput>true</UseArtifactsOutput></PropertyGroup></Project>");
		using SolutionWorkspace workspace = await SolutionWorkspace.LoadAsync(solutionPath);
		Assert.False(workspace.TrackedRestores.TakeChange());

		string folder = Path.Combine(root, "artifacts", "obj", "SimpleLibrary");
		Directory.CreateDirectory(folder);
		File.WriteAllText(Path.Combine(folder, "project.assets.json"), "{}");

		Assert.True(workspace.TrackedRestores.TakeChange());
	}

	/// <summary>Deletes the copy's restore output and returns an action that writes it back, as a restore would.</summary>
	private static Action Unrestore(string solutionPath)
	{
		var contents = AssetsFiles(solutionPath)
			.SelectMany(path => Directory.EnumerateFiles(Path.GetDirectoryName(path)!))
			.ToDictionary(path => path, File.ReadAllText);
		Assert.NotEmpty(contents);
		foreach (string path in contents.Keys)
			File.Delete(path);

		return () =>
		{
			foreach ((string path, string text) in contents)
				File.WriteAllText(path, text);
		};
	}

	/// <summary>A rewritten assets file standing in for a restore that changed it. Framework references still
	/// resolve from it (they come from the targeting packs), but its stamp differs, so a reload picks it up.</summary>
	private const string UnusableAssets = "{}";

	private static string AssetsFile(string solutionPath) =>
		Path.Combine(Path.GetDirectoryName(solutionPath)!, "Multi", "obj", "project.assets.json");

	private static string PendingAssetsFile(string solutionPath) => AssetsFile(solutionPath) + ".pending";

	/// <summary>
	/// Adds a target that has a load's own design-time build move the pending assets file, when there is one, into
	/// place once the netstandard2.0 references are resolved without it: a restore that finishes at a fixed point inside
	/// the load. Call it before the first load, or the watcher reloads the solution for the new build file.
	/// </summary>
	private static void AddRestoreDuringLoad(string solutionPath) =>
		File.WriteAllText(
			Path.Combine(Path.GetDirectoryName(solutionPath)!, "Multi", "Directory.Build.targets"),
			"""
			<Project>
			  <Target Name="RestoreDuringLoad" BeforeTargets="CoreCompile" Condition="'$(TargetFramework)' == 'netstandard2.0' And Exists('obj/project.assets.json.pending')">
			    <Copy SourceFiles="obj/project.assets.json.pending" DestinationFiles="obj/project.assets.json" />
			    <Touch Files="obj/project.assets.json" />
			    <Delete Files="obj/project.assets.json.pending" />
			  </Target>
			</Project>
			""");

	private async Task AssertTheNextCallReturnsTheReferencesAndTheOneAfterDoesNotReloadAsync(RoslynInstance instance, string solutionPath, bool expectReload = true)
	{
		Solution before = instance.CurrentSolution;
		Assert.Same(instance, await Registry.GetOrBeginAsync(solutionPath));
		Assert.Empty(await MissingFrameworkErrorsAsync(instance));

		Solution reloaded = instance.CurrentSolution;
		if (expectReload)
			Assert.NotSame(before, reloaded);
		else
			Assert.Same(before, reloaded);
		await Registry.GetOrBeginAsync(solutionPath);
		Assert.Same(reloaded, instance.CurrentSolution);
	}

	private static string[] AssetsFiles(string solutionPath) =>
		Directory.GetFiles(ScratchDirectories.RootOf(solutionPath), "project.assets.json", SearchOption.AllDirectories);

	/// <summary>CS0518 (predefined type not defined): the framework references are missing.</summary>
	private static async Task<IReadOnlyList<Diagnostic>> MissingFrameworkErrorsAsync(RoslynInstance instance)
	{
		DiagnosticsResult result = await instance.RequestDiagnosticsAsync(instance.CurrentSolution);
		return [.. result.Diagnostics.Where(diagnostic => diagnostic.Id == "CS0518")];
	}
}
