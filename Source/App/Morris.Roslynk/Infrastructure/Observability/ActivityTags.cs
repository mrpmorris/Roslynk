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

	public const string DiagnosticCountTag = "roslynk.diagnostic.count";
	public const string AnalyzerCountTag = "roslynk.analyzer.count";
	public const string AnalyzerDegradedTag = "roslynk.analyzer.degraded";
	public const string ScanKindsTag = "roslynk.scan.kinds";
	public const string ScanDocumentsTag = "roslynk.scan.documents";
	public const string ScanCallersTag = "roslynk.scan.callers";
	public const string ChangedCountTag = "roslynk.changed.count";
	public const string LoadElapsedTag = "roslynk.load.elapsed";
	public const string LoadDurationTag = "roslynk.load.duration";
	public const string SymbolNameTag = "roslynk.symbol.name";
	public const string SymbolSignatureTag = "roslynk.symbol.signature";
	public const string ResolveGeneratedTag = "roslynk.resolve.generated";
	public const string ResolveSuffixTag = "roslynk.resolve.suffix";
	public const string MatchCountTag = "roslynk.match.count";
	public const string MatchLevelTag = "roslynk.match.level";
	public const string FilePathTag = "roslynk.file.path";
	public const string LineTag = "roslynk.line";
	public const string ColumnTag = "roslynk.column";
}
