using Morris.Roslynk.Features.DeadCode.FindDeadCode;

namespace Morris.Roslynk.Tests.Features.DeadCode.FindDeadCodeTests;

/// <summary>
/// Types whose name never appears at a use site, because callers reach them only through their members
/// (reduced extension-method calls, C# 14 extension blocks), are used, not dead.
/// </summary>
public class FindDeadCodeMemberOnlyTypeTests
{
	private static readonly Lazy<string> Solution = new(() =>
	{
		string path = TestSolutions.CreateScratchSimpleSolution();
		string library = Path.Combine(Path.GetDirectoryName(path)!, "SimpleLibrary");
		File.WriteAllText(Path.Combine(library, "MemberOnlyTypes.cs"), Source);
		return path;
	});

	private const string Source = """
		namespace MemberOnly;

		internal static class ClassicExtensions
		{
			public static int Twice(this int value) => value * 2;
		}

		internal static class BlockExtensions
		{
			extension(int value)
			{
				public int Thrice() => value * 3;
			}
		}

		internal static class SelfCallingExtensions
		{
			public static int Once(this int value) => value.Again();

			public static int Again(this int value) => value;
		}

		internal static class UsingStaticHost
		{
			public static int Five() => 5;
		}

		public static class Consumer
		{
			public static int Run() => 1.Twice() + 1.Thrice() + UsingStaticHost.Five();
		}
		""";

	[Fact]
	public async Task WhenAStaticClassIsReachedOnlyThroughAClassicExtensionCall_ThenTheClassIsNotReportedDead()
	{
		string result = await RunAsync();

		Assert.DoesNotContain("error=", result);
		Assert.DoesNotContain("class,ClassicExtensions,", result);
	}

	[Fact]
	public async Task WhenAStaticClassIsReachedOnlyThroughAnExtensionBlockMember_ThenTheClassIsNotReportedDead()
	{
		string result = await RunAsync();

		Assert.DoesNotContain("error=", result);
		Assert.DoesNotContain("class,BlockExtensions,", result);
	}

	[Fact]
	public async Task WhenAStaticClassIsUsedOnlyByItsOwnMembers_ThenTheClassIsStillReportedDead()
	{
		string result = await RunAsync();

		Assert.Contains("class,SelfCallingExtensions,", result);
	}

	[Fact]
	public async Task WhenAStaticClassIsNamedAtTheCallSite_ThenTheClassIsNotReportedDead()
	{
		string result = await RunAsync();

		Assert.DoesNotContain("class,UsingStaticHost,", result);
	}

	private static async Task<string> RunAsync()
	{
		var registry = await TestSolutions.SharedAsync(Solution.Value);
		var subject = new FindDeadCodeTool(registry);

		return await subject.FindDeadCode(Solution.Value, "MemberOnly", includePublic: true);
	}
}
