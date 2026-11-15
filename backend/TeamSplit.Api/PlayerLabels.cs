namespace TeamSplit.Api;

public static class PlayerLabels
{
    /// <summary>
    /// Trims labels, drops blanks and removes duplicates (case-insensitive),
    /// keeping the first spelling provided.
    /// </summary>
    public static List<string> Normalize(IEnumerable<string>? labels)
    {
        if (labels is null) return [];

        return labels
            .Select(label => label?.Trim() ?? string.Empty)
            .Where(label => label.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
