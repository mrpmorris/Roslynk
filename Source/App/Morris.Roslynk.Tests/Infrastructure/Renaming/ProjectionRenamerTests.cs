using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Morris.Roslynk.Infrastructure.Lifecycle;
using Morris.Roslynk.Infrastructure.Renaming;

namespace Morris.Roslynk.Tests.Infrastructure.Renaming;

public class ProjectionRenamerTests : MutatingTestBase
{
	[Fact]
	public async Task WhenPartialTypeSpansPathsThatDifferOnlyInCase_ThenRenameRewritesBothFiles()
	{
		if (!OperatingSystem.IsLinux())
		{
			await RenameOnCaseInsensitivePlatformAsync();
			return;
		}

		(RoslynInstance instance, string solutionPath) = await ScratchAsync(CreateCasePartialSolution);
		Solution solution = instance.CurrentSolution;
		Project project = solution.Projects.Single();
		INamedTypeSymbol? symbol = (await project.GetCompilationAsync())!.GetTypeByMetadataName("CaseLibrary.CaseSplit");
		Assert.NotNull(symbol);

		Solution renamed = await ProjectionRenamer.RenameAsync(
			solution,
			[new RenameTarget(solution, symbol)],
			"CaseRenamed");

		string library = Path.Combine(Path.GetDirectoryName(solutionPath)!, "CaseLibrary");
		string upperPath = Path.Combine(library, "Pair.cs");
		string lowerPath = Path.Combine(library, "pair.cs");

		Assert.Contains("CaseRenamed", await TextAtPath(renamed, upperPath));
		Assert.Contains("CaseRenamed", await TextAtPath(renamed, lowerPath));
	}

	// Windows and macOS cannot hold Pair.cs and pair.cs side by side, so the partial type lives in one
	// file there, and the rename must still rewrite it.
	private async Task RenameOnCaseInsensitivePlatformAsync()
	{
		string solutionPath = Scratch(() => TestSolutions.CreateScratchSimpleSolution());
		(RoslynInstance instance, _) = await ScratchAsync(() => solutionPath);
		Solution solution = instance.CurrentSolution;
		Project project = solution.Projects.Single();
		INamedTypeSymbol? symbol = (await project.GetCompilationAsync())!.GetTypeByMetadataName("SimpleLibrary.Widget");
		Assert.NotNull(symbol);

		Solution renamed = await ProjectionRenamer.RenameAsync(
			solution,
			[new RenameTarget(solution, symbol)],
			"WidgetRenamed");

		string widgetPath = Path.Combine(Path.GetDirectoryName(solutionPath)!, "SimpleLibrary", "Widget.cs");
		string text = await TextAtPath(renamed, widgetPath);
		Assert.Contains("WidgetRenamed", text);
		Assert.DoesNotContain("class Widget", text);
	}

	private static async Task<string> TextAtPath(Solution solution, string path)
	{
		DocumentId documentId = solution.Projects
			.SelectMany(project => project.DocumentIds)
			.Single(id => string.Equals(solution.GetDocument(id)!.FilePath, path, StringComparison.Ordinal));
		return (await solution.GetDocument(documentId)!.GetTextAsync()).ToString();
	}

	private static string CreateCasePartialSolution()
	{
		string root = Path.Combine(Path.GetTempPath(), "roslynk-tests", Guid.NewGuid().ToString("N"));
		string library = Path.Combine(root, "CaseLibrary");
		Directory.CreateDirectory(library);

		File.WriteAllText(Path.Combine(library, "Pair.cs"), """
			namespace CaseLibrary;

			public partial class CaseSplit;
			""");

		File.WriteAllText(Path.Combine(library, "pair.cs"), """
			namespace CaseLibrary;

			public partial class CaseSplit
			{
			    public const int Value = 1;
			}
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

		string solutionPath = Path.Combine(root, "CasePartial.slnx");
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
