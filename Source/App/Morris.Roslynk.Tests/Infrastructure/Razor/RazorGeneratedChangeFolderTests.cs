using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Morris.Roslynk.Infrastructure.Workspaces;
using Morris.Roslynk.Infrastructure.Razor;
using Morris.Roslynk.Infrastructure.Writing;

namespace Morris.Roslynk.Tests.Infrastructure.Razor;

public class RazorGeneratedChangeFolderTests : MutatingTestBase
{
	[Fact]
	public void WhenPathsDifferOnlyInCase_ThenFoldDedupFollowsThePlatformCasePolicy()
	{
		string upperGenerated = "/proj/obj/RoslynkRazorGenerated/Widget_razor.g.cs";
		string lowerGenerated = "/proj/obj/RoslynkRazorGenerated/widget_razor.g.cs";
		string upperRazor = "/proj/Widget.razor";
		string lowerRazor = "/proj/widget.razor";

		if (OperatingSystem.IsLinux())
			AssertBothPathsTrackedSeparately(upperGenerated, lowerGenerated, upperRazor, lowerRazor);
		else
			AssertCaseInsensitiveCollapsing(upperGenerated, lowerGenerated, upperRazor, lowerRazor);
	}

	[Fact]
	public async Task WhenTwoRazorFilesDifferOnlyInCase_ThenFoldAsyncKeepsTheirEditsApart()
	{
		if (!OperatingSystem.IsLinux())
			return;

		string solutionPath = TestSolutions.CreateScratchRazorSolution();
		string library = Path.Combine(Path.GetDirectoryName(solutionPath)!, "RazorLib");
		string upperRazor = Path.Combine(library, "Pair.razor");
		string lowerRazor = Path.Combine(library, "pair.razor");
		File.WriteAllText(upperRazor, "<p>UpperMarker</p>\n");
		File.WriteAllText(lowerRazor, "<p>LowerMarker</p>\n");

		using SolutionWorkspace workspace = await SolutionWorkspace.LoadAsync(solutionPath);
		Solution solution = workspace.Solution;
		ProjectId projectId = solution.ProjectIds.Single();

		// Two Razor files whose names differ only by case stop Razor generation for the project, so the
		// generated documents and their #line mappings are added to the loaded solution directly.
		solution = solution.AddAdditionalDocument(DocumentId.CreateNewId(projectId), "Pair.razor", SourceText.From("<p>UpperMarker</p>\n"), filePath: upperRazor);
		solution = solution.AddAdditionalDocument(DocumentId.CreateNewId(projectId), "pair.razor", SourceText.From("<p>LowerMarker</p>\n"), filePath: lowerRazor);
		DocumentId upperGenerated = DocumentId.CreateNewId(projectId);
		DocumentId lowerGenerated = DocumentId.CreateNewId(projectId);
		solution = solution.AddDocument(upperGenerated, "Pair_razor.g.cs", SourceText.From(Generated("UpperMarker", upperRazor)), filePath: Path.Combine(library, "obj", "RoslynkRazorGenerated", "Pair_razor.g.cs"));
		solution = solution.AddDocument(lowerGenerated, "pair_razor.g.cs", SourceText.From(Generated("LowerMarker", lowerRazor)), filePath: Path.Combine(library, "obj", "RoslynkRazorGenerated", "pair_razor.g.cs"));

		Solution updated = solution
			.WithDocumentText(upperGenerated, SourceText.From(Generated("UpperEdited", upperRazor)))
			.WithDocumentText(lowerGenerated, SourceText.From(Generated("LowerEdited", lowerRazor)));

		Solution folded = await RazorGeneratedChangeFolder.FoldAsync(solution, updated);

		string upper = await AdditionalText(folded, upperRazor);
		string lower = await AdditionalText(folded, lowerRazor);
		Assert.Equal("<p>UpperEdited</p>\n", upper);
		Assert.Equal("<p>LowerEdited</p>\n", lower);
	}

	private static async Task<string> AdditionalText(Solution solution, string path)
	{
		TextDocument document = solution.Projects
			.SelectMany(project => project.AdditionalDocuments)
			.First(document => string.Equals(document.FilePath, path, StringComparison.Ordinal));
		return (await document.GetTextAsync()).ToString();
	}

	private static string Generated(string marker, string razorPath) =>
		"#line 1 \"" + razorPath + "\"\n<p>" + marker + "</p>\n#line default\n";

	private static void AssertBothPathsTrackedSeparately(
		string upperGenerated,
		string lowerGenerated,
		string upperRazor,
		string lowerRazor)
	{
		var foldedGeneratedPaths = new HashSet<string>(AtomicFileWriter.PathComparer);
		Assert.Equal(2, CountFolded(foldedGeneratedPaths, upperGenerated, lowerGenerated));

		var razorChangesByPath = new Dictionary<string, int>(AtomicFileWriter.PathComparer);
		razorChangesByPath[upperRazor] = 1;
		razorChangesByPath[lowerRazor] = 2;
		Assert.Equal(2, razorChangesByPath.Count);
	}

	private static void AssertCaseInsensitiveCollapsing(
		string upperGenerated,
		string lowerGenerated,
		string upperRazor,
		string lowerRazor)
	{
		var foldedGeneratedPaths = new HashSet<string>(AtomicFileWriter.PathComparer);
		Assert.Equal(1, CountFolded(foldedGeneratedPaths, upperGenerated, lowerGenerated));

		var razorChangesByPath = new Dictionary<string, int>(AtomicFileWriter.PathComparer);
		razorChangesByPath[upperRazor] = 1;
		Assert.True(razorChangesByPath.ContainsKey(lowerRazor));
		Assert.Single(razorChangesByPath);
	}

	private static int CountFolded(HashSet<string> foldedGeneratedPaths, string upperGenerated, string lowerGenerated)
	{
		int folded = 0;
		foreach (string path in new[] { upperGenerated, lowerGenerated })
		{
			if (foldedGeneratedPaths.Add(path))
				folded++;
		}

		return folded;
	}
}
