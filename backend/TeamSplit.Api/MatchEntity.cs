namespace TeamSplit.Api;

public class MatchEntity
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public required DateOnly Date { get; set; }
    public required List<string> Team1 { get; set; }
    public required List<string> Team2 { get; set; }

    /// <summary>Goals for each team; both null while the result has not been entered yet.</summary>
    public int? Team1Goals { get; set; }
    public int? Team2Goals { get; set; }

    /// <summary>
    /// True once this match's result has been consumed by a level calculation,
    /// so the same match is never used again to adjust player levels.
    /// </summary>
    public bool UsedForLevelCalculation { get; set; }

    public UserEntity User { get; set; } = null!;
}
