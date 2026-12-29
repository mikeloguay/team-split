namespace TeamSplit.Test;

public class LevelAdjusterTest
{
    private static LevelMatch Match(
        int id, string[] team1, string[] team2, int goals1, int goals2, int day = 1) =>
        new(id, new DateOnly(2026, 1, day), team1, team2, goals1, goals2);

    [Fact]
    public void FewerThanThreeMatches_DoesNothing()
    {
        var matches = new[]
        {
            Match(1, ["A"], ["B"], 3, 1),
            Match(2, ["A"], ["B"], 3, 1),
        };

        var result = LevelAdjuster.Calculate(matches);

        Assert.Empty(result.LevelChanges);
        Assert.Empty(result.UsedMatchIds);
    }

    [Fact]
    public void ThreeWinsInARow_IncreasesWinnerAndDecreasesLoserByFive()
    {
        var matches = new[]
        {
            Match(1, ["A"], ["B"], 2, 1),
            Match(2, ["A"], ["B"], 4, 0),
            Match(3, ["A"], ["B"], 3, 2),
        };

        var result = LevelAdjuster.Calculate(matches);

        Assert.Equal(5, result.LevelChanges["A"]);
        Assert.Equal(-5, result.LevelChanges["B"]);
        Assert.Equal(2, result.LevelChanges.Count);
        Assert.Equal(new[] { 1, 2, 3 }, result.UsedMatchIds.Order());
    }

    [Fact]
    public void DrawAndAlternatingResults_BreakStreaks()
    {
        var matches = new[]
        {
            Match(1, ["A"], ["B"], 2, 1),
            Match(2, ["A"], ["B"], 2, 2),
            Match(3, ["A"], ["B"], 2, 1),
            Match(4, ["A"], ["B"], 1, 2),
            Match(5, ["A"], ["B"], 2, 1),
        };

        var result = LevelAdjuster.Calculate(matches);

        Assert.Empty(result.LevelChanges);
        Assert.Empty(result.UsedMatchIds);
    }

    [Fact]
    public void FourWinsInARow_ConsumesOnlyTheFirstThreeMatches()
    {
        var matches = new[]
        {
            Match(1, ["A"], ["B"], 1, 0),
            Match(2, ["A"], ["B"], 1, 0),
            Match(3, ["A"], ["B"], 1, 0),
            Match(4, ["A"], ["B"], 1, 0),
        };

        var result = LevelAdjuster.Calculate(matches);

        Assert.Equal(5, result.LevelChanges["A"]);
        Assert.Equal(-5, result.LevelChanges["B"]);
        Assert.Equal(new[] { 1, 2, 3 }, result.UsedMatchIds.Order());

        // Match 4 was not consumed, so two more wins complete the next streak.
        var next = LevelAdjuster.Calculate(new[]
        {
            Match(4, ["A"], ["B"], 1, 0),
            Match(5, ["A"], ["B"], 1, 0),
            Match(6, ["A"], ["B"], 1, 0),
        });

        Assert.Equal(5, next.LevelChanges["A"]);
        Assert.Equal(new[] { 4, 5, 6 }, next.UsedMatchIds.Order());
    }

    [Fact]
    public void SixWinsInARow_ProducesTwoAdjustments()
    {
        var matches = Enumerable.Range(1, 6)
            .Select(day => Match(day, ["A"], ["B"], 2, 1, day))
            .ToArray();

        var result = LevelAdjuster.Calculate(matches);

        Assert.Equal(10, result.LevelChanges["A"]);
        Assert.Equal(-10, result.LevelChanges["B"]);
        Assert.Equal(Enumerable.Range(1, 6), result.UsedMatchIds.Order());
    }

    [Fact]
    public void OverlappingStreaks_AreAllEvaluatedBeforeMarkingMatchesUsed()
    {
        // A wins 1,2,3; B loses 2,3,4. Both streaks share matches 2 and 3.
        var matches = new[]
        {
            Match(1, ["A"], ["C"], 2, 1),
            Match(2, ["A"], ["B"], 2, 1),
            Match(3, ["A"], ["B"], 2, 1),
            Match(4, ["C"], ["B"], 2, 1),
        };

        var result = LevelAdjuster.Calculate(matches);

        Assert.Equal(5, result.LevelChanges["A"]);
        Assert.Equal(-5, result.LevelChanges["B"]);
        Assert.Equal(0, result.LevelChanges.GetValueOrDefault("C"));
        Assert.Equal(new[] { 1, 2, 3, 4 }, result.UsedMatchIds.Order());
    }

    [Fact]
    public void OrdersByDateThenId_RegardlessOfInputOrder()
    {
        var matches = new[]
        {
            Match(3, ["A"], ["B"], 2, 1, 3),
            Match(1, ["A"], ["B"], 2, 1, 1),
            Match(2, ["A"], ["B"], 1, 2, 2),
            Match(4, ["A"], ["B"], 2, 1, 4),
        };

        var result = LevelAdjuster.Calculate(matches);

        Assert.Empty(result.LevelChanges);
    }
}
