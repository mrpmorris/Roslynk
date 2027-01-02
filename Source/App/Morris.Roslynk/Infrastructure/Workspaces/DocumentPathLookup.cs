using Microsoft.CodeAnalysis;
using Morris.Roslynk.Infrastructure.Writing;

namespace Morris.Roslynk.Infrastructure.Workspaces;

internal static class DocumentPathLookup
{
	/// <summary>
	/// Roslyn's GetDocumentIdsWithFilePath matches paths case-insensitively, so on Linux it can also
	/// return documents whose paths differ only by case. Keep only the documents whose path matches
	/// with the platform path comparer.
	/// </summary>
	public static IEnumerable<DocumentId> GetDocumentIdsWithExactFilePath(this Solution solution, string path)
	{
		foreach (DocumentId id in solution.GetDocumentIdsWithFilePath(path))
		{
			string? filePath = solution.GetDocument(id)?.FilePath
				?? solution.GetAdditionalDocument(id)?.FilePath
				?? solution.GetAnalyzerConfigDocument(id)?.FilePath;
			if (filePath is null || AtomicFileWriter.PathComparer.Equals(filePath, path))
				yield return id;
		}
	}
}
