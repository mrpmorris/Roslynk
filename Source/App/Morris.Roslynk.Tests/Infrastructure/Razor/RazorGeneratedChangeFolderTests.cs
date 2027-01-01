using Morris.Roslynk.Infrastructure.Writing;

namespace Morris.Roslynk.Tests.Infrastructure.Razor;

public class RazorGeneratedChangeFolderTests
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
		Assert.False(razorChangesByPath.ContainsKey(lowerRazor));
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