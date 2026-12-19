namespace Morris.Roslynk.Infrastructure.Observability;

/// <summary>
/// Shared conventions for the tags Roslynk attaches to its <see cref="RoslynkActivitySource"/> spans and
/// to MCP request spans.
/// </summary>
public static class ActivityTags
{
	public const string SolutionPathTag = "roslynk.solution.path";
	public const string ProjectCountTag = "roslynk.project.count";
	public const string TargetFrameworkTag = "roslynk.target.framework";
	public const string ConfigurationTag = "roslynk.configuration";
	public const string ResultTag = "roslynk.result";

	public static class Diagnostic
	{
		public const string CountTag = "roslynk.diagnostic.count";
	}

	public static class Analyzer
	{
		public const string CountTag = "roslynk.analyzer.count";
		public const string DegradedTag = "roslynk.analyzer.degraded";
	}

	public static class Scan
	{
		public const string KindsTag = "roslynk.scan.kinds";
		public const string DocumentsTag = "roslynk.scan.documents";
		public const string CallersTag = "roslynk.scan.callers";
	}

	public static class Changed
	{
		public const string CountTag = "roslynk.changed.count";
	}

	public static class Load
	{
		public const string ElapsedTag = "roslynk.load.elapsed";
		public const string DurationTag = "roslynk.load.duration";
		/// <summary>Why a load did not use or did not fill the compiler argument cache, on its span.</summary>
		public const string CacheReasonTag = "roslynk.load.cache_reason";
	}

	public static class Symbol
	{
		public const string NameTag = "roslynk.symbol.name";
		public const string SignatureTag = "roslynk.symbol.signature";
	}

	public static class Resolve
	{
		public const string GeneratedTag = "roslynk.resolve.generated";
		public const string SuffixTag = "roslynk.resolve.suffix";
	}

	public static class Match
	{
		public const string CountTag = "roslynk.match.count";
		public const string LevelTag = "roslynk.match.level";
	}

	public static class File
	{
		public const string PathTag = "roslynk.file.path";
	}

	public const string LineTag = "roslynk.line";
	public const string ColumnTag = "roslynk.column";
}
