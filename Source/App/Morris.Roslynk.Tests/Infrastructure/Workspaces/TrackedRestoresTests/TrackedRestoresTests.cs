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

	private static string[] AssetsFiles(string solutionPath) =>
		Directory.GetFiles(ScratchDirectories.RootOf(solutionPath), "project.assets.json", SearchOption.AllDirectories);

	/// <summary>CS0518 (predefined type not defined): the framework references are missing.</summary>
	private static async Task<IReadOnlyList<Diagnostic>> MissingFrameworkErrorsAsync(RoslynInstance instance)
	{
		DiagnosticsResult result = await instance.RequestDiagnosticsAsync(instance.CurrentSolution);
		return [.. result.Diagnostics.Where(diagnostic => diagnostic.Id == "CS0518")];
	}
}
