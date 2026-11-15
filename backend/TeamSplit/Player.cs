namespace TeamSplit;

public class Player : IEquatable<Player>
{
    private HashSet<string> _labels = new(StringComparer.OrdinalIgnoreCase);

    public required string Name { get; set; }
    public required int Level { get; set; }

    /// <summary>
    /// Exclusion labels. Two players sharing a label can never be placed in the
    /// same team. A player may belong to any number of labels.
    /// </summary>
    public HashSet<string> Labels
    {
        get => _labels;
        init => _labels = value is null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(value, StringComparer.OrdinalIgnoreCase);
    }

    public bool Equals(Player? other) =>
        other is not null &&
        Name == other.Name &&
        Level == other.Level &&
        Labels.SetEquals(other.Labels);

    public override bool Equals(object? obj) => Equals((Player?)obj);

    public override int GetHashCode()
    {
        int labelsHash = 0;
        foreach (var label in Labels)
            labelsHash ^= StringComparer.OrdinalIgnoreCase.GetHashCode(label);

        return HashCode.Combine(Name, Level, labelsHash);
    }

    public override string ToString() => $"{Name}";
    public string ToStringWithLevel() => $"{Name} ({Level})";
}
