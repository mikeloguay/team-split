namespace TeamSplit.Api;

public readonly record struct VersusResponse(
    int MatchId,
    TeamResponse Team1,
    TeamResponse Team2,
    IReadOnlyList<string> ViolatedLabels);

public readonly record struct TeamResponse(IReadOnlyList<string> Players);
