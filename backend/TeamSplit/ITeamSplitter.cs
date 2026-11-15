namespace TeamSplit;

public interface ITeamSplitter
{
    /// <summary>
    /// Splits the players and reports any exclusion labels that could not be honoured.
    /// </summary>
    SplitOutcome Split(HashSet<Player> players);

    Versus BestSplitRandomFromTops(HashSet<Player> players);
    HashSet<Versus> TopSplits(HashSet<Player> players);
}
