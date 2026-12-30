namespace TeamSplit.Api;

public record MatchResponse(
    int Id,
    DateOnly Date,
    IReadOnlyList<string> Team1,
    IReadOnlyList<string> Team2,
    int? Team1Goals,
    int? Team2Goals,
    bool UsedForLevelCalculation = false);

public readonly record struct UpdateMatchResultRequest(int? Team1Goals, int? Team2Goals);
public readonly record struct UpdateMatchDateRequest(string? Date);
public readonly record struct UpdateMatchLevelUsageRequest(bool? UsedForLevelCalculation);
