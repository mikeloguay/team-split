namespace TeamSplit.Api;

/// <summary>
/// <paramref name="Level"/> is the effective level (base level plus adjustments)
/// used for splitting; <paramref name="BaseLevel"/> is the original level set by
/// the user and <paramref name="LevelAdjust"/> is the cumulative automatic
/// adjustment (0 when the player has not been affected).
/// </summary>
public record PlayerResponse(
    string Name,
    int Level,
    int BaseLevel,
    int LevelAdjust,
    IReadOnlyList<string> Labels);
