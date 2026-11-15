namespace TeamSplit;

/// <summary>
/// Result of a split together with the exclusion labels that could not be honoured.
/// <see cref="ViolatedLabels"/> is empty when every exclusion rule was satisfied.
/// </summary>
public sealed record SplitOutcome(Versus Versus, IReadOnlyList<string> ViolatedLabels)
{
    public bool HasViolations => ViolatedLabels.Count > 0;
}
