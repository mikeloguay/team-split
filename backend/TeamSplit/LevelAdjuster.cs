namespace TeamSplit;

/// <summary>A finished match as seen by the level adjustment algorithm.</summary>
public sealed record LevelMatch(
    int Id,
    DateOnly Date,
    IReadOnlyList<string> Team1,
    IReadOnlyList<string> Team2,
    int Team1Goals,
    int Team2Goals);

/// <summary>
/// Level delta per player and the matches consumed to produce those deltas.
/// </summary>
public sealed record LevelAdjustmentResult(
    IReadOnlyDictionary<string, int> LevelChanges,
    IReadOnlySet<int> UsedMatchIds)
{
    public static readonly LevelAdjustmentResult None =
        new(new Dictionary<string, int>(), new HashSet<int>());
}

/// <summary>
/// Adjusts player levels from consecutive wins/losses in matches that have not
/// been used by a previous calculation:
/// <list type="bullet">
/// <item>3 wins in a row → +5 levels</item>
/// <item>3 losses in a row → -5 levels</item>
/// </list>
/// A draw breaks the streak. Each match is reported as used at most once, and
/// every player's streak is evaluated before any match is marked as consumed so
/// overlapping streaks from the same matches are all taken into account.
/// </summary>
public static class LevelAdjuster
{
    public const int StreakLength = 3;
    public const int LevelDelta = 5;

    public static LevelAdjustmentResult Calculate(IEnumerable<LevelMatch> matches)
    {
        var ordered = matches
            .OrderBy(m => m.Date)
            .ThenBy(m => m.Id)
            .ToArray();

        if (ordered.Length < StreakLength) return LevelAdjustmentResult.None;

        // Per player, collect their outcome (1 = win, -1 = loss, 0 = draw) in
        // chronological order along with the match that produced it.
        var outcomes = new Dictionary<string, List<(int MatchId, int Result)>>(StringComparer.Ordinal);
        foreach (var match in ordered)
        {
            int team1Result = match.Team1Goals.CompareTo(match.Team2Goals);
            foreach (var name in match.Team1.Distinct(StringComparer.Ordinal))
                AddOutcome(outcomes, name, match.Id, team1Result);
            foreach (var name in match.Team2.Distinct(StringComparer.Ordinal))
                AddOutcome(outcomes, name, match.Id, -team1Result);
        }

        var levelChanges = new Dictionary<string, int>(StringComparer.Ordinal);
        var usedMatchIds = new HashSet<int>();

        foreach (var (name, playerMatches) in outcomes)
        {
            int streakSign = 0;
            var streak = new List<int>(StreakLength);

            foreach (var (matchId, result) in playerMatches)
            {
                if (result == 0)
                {
                    streakSign = 0;
                    streak.Clear();
                    continue;
                }

                if (result != streakSign)
                {
                    streakSign = result;
                    streak.Clear();
                }

                streak.Add(matchId);
                if (streak.Count == StreakLength)
                {
                    levelChanges[name] = levelChanges.GetValueOrDefault(name) + streakSign * LevelDelta;
                    foreach (var id in streak) usedMatchIds.Add(id);
                    streak.Clear();
                }
            }
        }

        if (levelChanges.Count == 0) return LevelAdjustmentResult.None;
        return new LevelAdjustmentResult(levelChanges, usedMatchIds);
    }

    private static void AddOutcome(
        Dictionary<string, List<(int MatchId, int Result)>> outcomes,
        string name,
        int matchId,
        int result)
    {
        if (!outcomes.TryGetValue(name, out var list))
            outcomes[name] = list = [];

        list.Add((matchId, result));
    }
}
