using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Morris.Roslynk.Infrastructure.Lifecycle;
using Morris.Roslynk.Infrastructure.Writing;

namespace Morris.Roslynk.Tests.Infrastructure.Writing;

public class ApplyPipelineTests : MutatingTestBase
{
	[Fact]
	public async Task WhenARazorFileOnDiskDiffersFromTheLoadedText_ThenTheWriteIsRefusedAsStale()
	{
		string solutionPath = Scratch(() => TestSolutions.CreateScratchRazorSolution());
		string counterPath = Path.Combine(Path.GetDirectoryName(solutionPath)!, "RazorLib", "Counter.razor");

		using var registry = new InstanceRegistry();
		RoslynInstance instance = await registry.GetOrAddAsync(solutionPath);
		Solution solution = instance.CurrentSolution;

		DocumentId additionalId = solution.GetDocumentIdsWithFilePath(counterPath)
			.First(id => solution.GetAdditionalDocument(id) is not null);
		SourceText loaded = await solution.GetAdditionalDocument(additionalId)!.GetTextAsync();
		Solution updated = solution.WithAdditionalDocumentText(
			additionalId, SourceText.From(loaded.ToString().Replace("CurrentCount", "Total")));

		// An external edit lands on disk after the solution was loaded; the stale guard must refuse the write.
		string externallyEdited = loaded.ToString() + "\n@* external edit *@\n";
		await File.WriteAllTextAsync(counterPath, externallyEdited);

		await Assert.ThrowsAsync<StaleWriteException>(() => new ApplyPipeline().ApplyAsync(instance, updated));
		Assert.Equal(externallyEdited, await File.ReadAllTextAsync(counterPath));
	}

	[Fact]
	public async Task WhenAnAdditionalDocumentChanges_ThenItsPathIsListedForCheckOnly()
	{
		string solutionPath = Scratch(() => TestSolutions.CreateScratchRazorSolution());
		string counterPath = Path.Combine(Path.GetDirectoryName(solutionPath)!, "RazorLib", "Counter.razor");

		using var registry = new InstanceRegistry();
		RoslynInstance instance = await registry.GetOrAddAsync(solutionPath);
		Solution solution = instance.CurrentSolution;

		DocumentId additionalId = solution.GetDocumentIdsWithFilePath(counterPath)
			.First(id => solution.GetAdditionalDocument(id) is not null);
		SourceText loaded = await solution.GetAdditionalDocument(additionalId)!.GetTextAsync();
		Solution updated = solution.WithAdditionalDocumentText(
			additionalId, SourceText.From(loaded.ToString().Replace("CurrentCount", "Total")));

		IReadOnlyList<string> changed = ApplyPipeline.GetChangedFilePaths(solution, updated);

		Assert.Contains(counterPath, changed);
	}
	[Fact]
	public async Task WhenAChangedDocumentWasEditedAfterTheBaseSnapshot_ThenTheWriteIsRefusedAsStale()
	{
		string solutionPath = Scratch(() => TestSolutions.CreateScratchSimpleSolution());
		string greeterPath = Directory.EnumerateFiles(Path.GetDirectoryName(solutionPath)!, "Greeter.cs", SearchOption.AllDirectories).First();

		using var registry = new InstanceRegistry();
		RoslynInstance instance = await registry.GetOrAddAsync(solutionPath);
		Solution basedOn = instance.CurrentSolution;
		DocumentId greeterId = basedOn.GetDocumentIdsWithFilePath(greeterPath).First();
		string loaded = (await basedOn.GetDocument(greeterId)!.GetTextAsync()).ToString();
		Solution updated = basedOn.WithDocumentText(greeterId, SourceText.From(loaded + "// computed edit\n"));

		// Another write edits the same file (disk and model agree) after the update was computed.
		string intervening = loaded + "// intervening edit\n";
		await new ApplyPipeline().ApplyAsync(instance, basedOn.WithDocumentText(greeterId, SourceText.From(intervening)));

		await Assert.ThrowsAsync<StaleWriteException>(() => new ApplyPipeline().ApplyAsync(instance, updated, basedOn));
		Assert.Equal(intervening, await File.ReadAllTextAsync(greeterPath));
	}

	[Fact]
	public async Task WhenOnlyAnUnrelatedDocumentChangedAfterTheBaseSnapshot_ThenTheWriteSucceeds()
	{
		string solutionPath = Scratch(() => TestSolutions.CreateScratchSimpleSolution());
		string directory = Path.GetDirectoryName(solutionPath)!;
		string greeterPath = Directory.EnumerateFiles(directory, "Greeter.cs", SearchOption.AllDirectories).First();
		string widgetPath = Directory.EnumerateFiles(directory, "Widget.cs", SearchOption.AllDirectories).First();

		using var registry = new InstanceRegistry();
		RoslynInstance instance = await registry.GetOrAddAsync(solutionPath);
		Solution basedOn = instance.CurrentSolution;
		DocumentId greeterId = basedOn.GetDocumentIdsWithFilePath(greeterPath).First();
		DocumentId widgetId = basedOn.GetDocumentIdsWithFilePath(widgetPath).First();
		string greeter = (await basedOn.GetDocument(greeterId)!.GetTextAsync()).ToString();
		string widget = (await basedOn.GetDocument(widgetId)!.GetTextAsync()).ToString();
		Solution updated = basedOn.WithDocumentText(greeterId, SourceText.From(greeter + "// computed edit\n"));

		await new ApplyPipeline().ApplyAsync(instance, basedOn.WithDocumentText(widgetId, SourceText.From(widget + "// unrelated\n")));
		await new ApplyPipeline().ApplyAsync(instance, updated, basedOn);

		Assert.Equal(greeter + "// computed edit\n", await File.ReadAllTextAsync(greeterPath));

		// The intervening edit to the other file is neither reverted on disk nor in the published model.
		Assert.Equal(widget + "// unrelated\n", await File.ReadAllTextAsync(widgetPath));
		Assert.Equal(widget + "// unrelated\n", (await instance.CurrentSolution.GetDocument(widgetId)!.GetTextAsync()).ToString());
	}

	[Fact]
	public async Task WhenSeveralDocumentsShareOnePhysicalPath_ThenGetChangedFilePathsListsItOnce()
	{
		string solutionPath = Scratch(() => TestSolutions.CreateScratchMultiTargetSolution());
		string legacyPath = Path.Combine(Path.GetDirectoryName(solutionPath)!, "Multi", "Legacy.cs");

		using var registry = new InstanceRegistry();
		RoslynInstance instance = await registry.GetOrAddAsync(solutionPath);
		Solution solution = instance.CurrentSolution;
		string loaded = (await solution.GetDocument(solution.GetDocumentIdsWithFilePath(legacyPath).First())!.GetTextAsync()).ToString();
		SourceText changed = SourceText.From(loaded + "// shared edit\n");
		Solution updated = solution;
		foreach (DocumentId documentId in solution.GetDocumentIdsWithFilePath(legacyPath))
			updated = updated.WithDocumentText(documentId, changed);

		IReadOnlyList<string> paths = ApplyPipeline.GetChangedFilePaths(solution, updated);

		Assert.Single(paths, legacyPath);
	}

	[Fact]
	public async Task WhenPathsDifferOnlyInCase_ThenDedupFollowsThePlatformCasePolicy()
	{
		if (OperatingSystem.IsLinux())
			await WhenPathsDifferOnlyInCaseOnLinux_ThenBothFilesAreWritten();
		else
			await WhenPathsDifferOnlyInCase_OnCaseInsensitivePlatforms_CollapseToOnePath();
	}

	private async Task WhenPathsDifferOnlyInCase_OnCaseInsensitivePlatforms_CollapseToOnePath()
	{
		string solutionPath = Scratch(() => TestSolutions.CreateScratchSimpleSolution());
		string widgetPath = Path.Combine(Path.GetDirectoryName(solutionPath)!, "SimpleLibrary", "Widget.cs");
		string variantPath = Path.Combine(Path.GetDirectoryName(widgetPath)!, "widget.cs");

		using var registry = new InstanceRegistry();
		RoslynInstance instance = await registry.GetOrAddAsync(solutionPath);
		Solution solution = instance.CurrentSolution;
		Project project = solution.Projects.Single();
		DocumentId widgetId = FindDocumentIdByExactPath(solution, widgetPath);
		string loaded = (await solution.GetDocument(widgetId)!.GetTextAsync()).ToString();

		// On Windows and macOS widget.cs names the same file as Widget.cs, so a second document under that
		// spelling is the same physical file and must collapse into one changed path and one write.
		DocumentId variantId = DocumentId.CreateNewId(project.Id);
		solution = solution.AddDocument(variantId, "widget.cs", SourceText.From(loaded), filePath: variantPath);
		Solution updated = solution
			.WithDocumentText(widgetId, SourceText.From(loaded + "// Widget edit\n"))
			.WithDocumentText(variantId, SourceText.From(loaded + "// Widget edit\n"));

		IReadOnlyList<string> preview = ApplyPipeline.GetChangedFilePaths(solution, updated);
		Assert.Single(preview);

		await new ApplyPipeline().ApplyAsync(instance, updated);

		Assert.Equal(loaded + "// Widget edit\n", await File.ReadAllTextAsync(widgetPath));
	}

	private async Task WhenPathsDifferOnlyInCaseOnLinux_ThenBothFilesAreWritten()
	{
		string solutionPath = Scratch(CreateCasePairSolution);
		string library = Path.Combine(Path.GetDirectoryName(solutionPath)!, "CaseLibrary");
		string upperCasePath = Path.Combine(library, "Pair.cs");
		string lowerCasePath = Path.Combine(library, "pair.cs");

		using var registry = new InstanceRegistry();
		RoslynInstance instance = await registry.GetOrAddAsync(solutionPath);
		Solution solution = instance.CurrentSolution;

		DocumentId upperId = FindDocumentIdByExactPath(solution, upperCasePath);
		DocumentId lowerId = FindDocumentIdByExactPath(solution, lowerCasePath);
		string upperLoaded = (await solution.GetDocument(upperId)!.GetTextAsync()).ToString();
		string lowerLoaded = (await solution.GetDocument(lowerId)!.GetTextAsync()).ToString();
		Solution updated = solution
			.WithDocumentText(upperId, SourceText.From(upperLoaded + "// Pair edit\n"))
			.WithDocumentText(lowerId, SourceText.From(lowerLoaded + "// pair edit\n"));

		IReadOnlyList<string> preview = ApplyPipeline.GetChangedFilePaths(solution, updated);
		Assert.Equal(2, preview.Count);
		Assert.Contains(upperCasePath, preview);
		Assert.Contains(lowerCasePath, preview);

		await new ApplyPipeline().ApplyAsync(instance, updated);

		Assert.Equal(upperLoaded + "// Pair edit\n", await File.ReadAllTextAsync(upperCasePath));
		Assert.Equal(lowerLoaded + "// pair edit\n", await File.ReadAllTextAsync(lowerCasePath));
	}

	private static DocumentId FindDocumentIdByExactPath(Solution solution, string path) =>
		solution.Projects
			.SelectMany(project => project.DocumentIds)
			.Single(documentId => string.Equals(solution.GetDocument(documentId)!.FilePath, path, StringComparison.Ordinal));

	private static string CreateCasePairSolution()
	{
		string root = Path.Combine(Path.GetTempPath(), "roslynk-tests", Guid.NewGuid().ToString("N"));
		string library = Path.Combine(root, "CaseLibrary");
		Directory.CreateDirectory(library);

		File.WriteAllText(Path.Combine(library, "Pair.cs"), """
			namespace CaseLibrary;

			public class PairUpper { public const string Tag = "Pair"; }
			""");

		File.WriteAllText(Path.Combine(library, "pair.cs"), """
			namespace CaseLibrary;

			public class PairLower { public const string Tag = "pair"; }
			""");

		File.WriteAllText(Path.Combine(library, "CaseLibrary.csproj"), """
			<Project Sdk="Microsoft.NET.Sdk">
			  <PropertyGroup>
			    <TargetFramework>net10.0</TargetFramework>
			    <ImplicitUsings>enable</ImplicitUsings>
			    <Nullable>enable</Nullable>
			    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
			  </PropertyGroup>
			  <ItemGroup>
			    <Compile Include="Pair.cs" />
			    <Compile Include="pair.cs" />
			  </ItemGroup>
			</Project>
			""");

		string solutionPath = Path.Combine(root, "CasePair.slnx");
		File.WriteAllText(solutionPath, """
			<Solution>
			  <Project Path="CaseLibrary/CaseLibrary.csproj" />
			</Solution>
			""");

		DotnetRestore(solutionPath);
		return solutionPath;
	}

	private static void DotnetRestore(string solutionPath)
	{
		var startInfo = new ProcessStartInfo("dotnet", $"restore \"{solutionPath}\" --disable-build-servers --disable-parallel")
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			UseShellExecute = false
		};
		startInfo.Environment.Remove("MSBUILD_EXE_PATH");
		startInfo.Environment.Remove("MSBuildExtensionsPath");
		startInfo.Environment.Remove("MSBuildSDKsPath");
		startInfo.Environment.Remove("DOTNET_MSBUILD_SDK_RESOLVER_SDKS_DIR");

		using Process process = Process.Start(startInfo)
			?? throw new InvalidOperationException("Failed to start dotnet restore.");
		string output = process.StandardOutput.ReadToEnd();
		string error = process.StandardError.ReadToEnd();
		process.WaitForExit();
		if (process.ExitCode != 0)
			throw new InvalidOperationException($"dotnet restore failed:\n{output}\n{error}");
	}
}
