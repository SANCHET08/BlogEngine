using System.Text.RegularExpressions;

namespace BlogEngine.Services;

public static class OriginalityChecker
{
    // Compare only complete non-empty lines. Never treat overlap as proof of copying.
    public static Dictionary<int, string> FindMatches(string draft,
        IEnumerable<(string Title, string Content)> sources)
    {
        var lines = draft.ReplaceLineEndings("\n").Split('\n');
        var pending = Enumerable.Range(0, lines.Length)
            .Where(i => !string.IsNullOrWhiteSpace(lines[i]))
            .ToLookup(i => Normalize(lines[i]), StringComparer.OrdinalIgnoreCase);
        var matches = new Dictionary<int, string>();
        foreach (var source in sources)
        {
            foreach (var line in source.Content.ReplaceLineEndings("\n").Split('\n'))
                foreach (var index in pending[Normalize(line)])
                    matches.TryAdd(index, source.Title);
        }
        return matches;
    }

    private static string Normalize(string line) => Regex.Replace(line.Trim(), @"\s+", " ");
}
