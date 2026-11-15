using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Moq;

namespace TeamSplit.Test;

public class TeamSplitterTest
{
    private readonly ITeamSplitter _teamSplitter;
    private readonly Mock<ILogger<TeamSplitter>> _loggerMock = new();

    public TeamSplitterTest()
    {
        _teamSplitter = new TeamSplitter(_loggerMock.Object);
    }

    [Fact]
    public void OddNumPlayer_Split_Error()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Miki", Level = 10},
            new Player { Name = "Ale", Level = 10},
            new Player { Name = "Antonio", Level = 10},
        ];

        var exception = Assert.Throws<ArgumentException>(() => _teamSplitter.BestSplitRandomFromTops(players));
    }

    [Fact]
    public void EvenNumPlayer_Split_OK()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Miki", Level = 10},
            new Player { Name = "Ale", Level = 10},
            new Player { Name = "Antonio", Level = 10},
            new Player { Name = "Dani", Level = 10},
        ];

        Versus teamsCombination = _teamSplitter.BestSplitRandomFromTops(players);
        Assert.Equal(2, teamsCombination.Team1.Players.Count);
        Assert.Equal(2, teamsCombination.Team2.Players.Count);
    }

    [Fact]
    public void FourPlayers_Split_OK()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Canijo", Level = 100},
            new Player { Name = "Ale", Level = 50},
            new Player { Name = "Antonio", Level = 50},
            new Player { Name = "Roberto", Level = 10},
        ];

        Versus teamsCombination = _teamSplitter.BestSplitRandomFromTops(players);
        Assert.Equal(players.Count / 2, teamsCombination.Team1.Players.Count);
        Assert.Equal(players.Count / 2, teamsCombination.Team2.Players.Count);

        Team canijoTeam = teamsCombination.Team1.Players.Any(p => p.Name == "Canijo") ?
            teamsCombination.Team1 :
            teamsCombination.Team2;
        Assert.Contains(canijoTeam.Players, p => p.Name == "Roberto");
    }

    [Fact]
    public void TenPlayers_Split_OK()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Canijo", Level = 100},
            new Player { Name = "Roberto", Level = 10},
            new Player { Name = "Ale1", Level = 50},
            new Player { Name = "Ale2", Level = 50},
            new Player { Name = "Ale3", Level = 50},
            new Player { Name = "Ale4", Level = 50},
            new Player { Name = "Ale5", Level = 50},
            new Player { Name = "Ale6", Level = 50},
            new Player { Name = "Ale7", Level = 50},
            new Player { Name = "Ale8", Level = 50},
        ];

        Versus teamsCombination = _teamSplitter.BestSplitRandomFromTops(players);
        Assert.Equal(players.Count / 2, teamsCombination.Team1.Players.Count);
        Assert.Equal(players.Count / 2, teamsCombination.Team2.Players.Count);

        Team canijoTeam = teamsCombination.Team1.Players.Any(p => p.Name == "Canijo") ?
            teamsCombination.Team1 :
            teamsCombination.Team2;
        Assert.Contains(canijoTeam.Players, p => p.Name == "Roberto");
    }

    [Fact]
    public void TwelvePlayers_Split_OK()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Canijo", Level = 100},
            new Player { Name = "Roberto", Level = 10},
            new Player { Name = "Ale1", Level = 50},
            new Player { Name = "Ale2", Level = 50},
            new Player { Name = "Ale3", Level = 50},
            new Player { Name = "Ale4", Level = 50},
            new Player { Name = "Ale5", Level = 50},
            new Player { Name = "Ale6", Level = 50},
            new Player { Name = "Ale7", Level = 50},
            new Player { Name = "Ale8", Level = 50},
            new Player { Name = "Ale9", Level = 50},
            new Player { Name = "Ale10", Level = 50},
        ];

        Versus teamsCombination = _teamSplitter.BestSplitRandomFromTops(players);
        Assert.Equal(players.Count / 2, teamsCombination.Team1.Players.Count);
        Assert.Equal(players.Count / 2, teamsCombination.Team2.Players.Count);

        Team canijoTeam = teamsCombination.Team1.Players.Any(p => p.Name == "Canijo") ?
            teamsCombination.Team1 :
            teamsCombination.Team2;
        Assert.Contains(canijoTeam.Players, p => p.Name == "Roberto");
    }

    [Fact]
    public void FourteenPlayers_Split_OK()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Canijo", Level = 100},
            new Player { Name = "Roberto", Level = 10},
            new Player { Name = "Ale1", Level = 50},
            new Player { Name = "Ale2", Level = 50},
            new Player { Name = "Ale3", Level = 50},
            new Player { Name = "Ale4", Level = 50},
            new Player { Name = "Ale5", Level = 50},
            new Player { Name = "Ale6", Level = 50},
            new Player { Name = "Ale7", Level = 50},
            new Player { Name = "Ale8", Level = 50},
            new Player { Name = "Ale9", Level = 50},
            new Player { Name = "Ale10", Level = 50},
            new Player { Name = "Ale11", Level = 50},
            new Player { Name = "Ale12", Level = 50},
        ];

        Versus teamsCombination = _teamSplitter.BestSplitRandomFromTops(players);
        Assert.Equal(players.Count / 2, teamsCombination.Team1.Players.Count);
        Assert.Equal(players.Count / 2, teamsCombination.Team2.Players.Count);

        Team canijoTeam = teamsCombination.Team1.Players.Any(p => p.Name == "Canijo") ?
            teamsCombination.Team1 :
            teamsCombination.Team2;
        Assert.Contains(canijoTeam.Players, p => p.Name == "Roberto");
    }

    [Fact]
    public void EasySplit_TopSplits_AllOptimal()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Canijo", Level = 100},
            new Player { Name = "Ale", Level = 50},
            new Player { Name = "Antonio", Level = 50},
            new Player { Name = "Roberto", Level = 10},
        ];

        HashSet<Versus> versusList = _teamSplitter.TopSplits(players);
        int minDiff = versusList.Min(v => v.LevelDiff);
        Assert.All(versusList, v => Assert.Equal(minDiff, v.LevelDiff));
    }

    [Fact]
    public void TwoTeamsDifferentOrder_Equals_Same()
    {
        Team team1 = new()
        {
            Players =
            [
                new Player { Name = "Canijo", Level = 100 },
                new Player { Name = "Ale", Level = 50 }
            ]
        };

        Team team2 = new()
        {
            Players =
            [
                new Player { Name = "Ale", Level = 50 },
                new Player { Name = "Canijo", Level = 100 }
            ]
        };

        Assert.Equal(team1, team2);
    }

    [Fact]
    public void TwoVersusDifferentOrder_Equals_Same()
    {
        Team team1 = new()
        {
            Players =
            [
                new Player { Name = "Canijo", Level = 100 },
                new Player { Name = "Ale", Level = 50 }
            ]
        };

        Team team2 = new()
        {
            Players =
            [
                new Player { Name = "Ale", Level = 50 },
                new Player { Name = "Canijo", Level = 100 }
            ]
        };

        Versus versus1 = new()
        {
            Team1 = team1,
            Team2 = team2
        };

        Versus versus2 = new()
        {
            Team1 = team2,
            Team2 = team1
        };

        Versus versus3 = new()
        {
            Team1 = new Team(team1),
            Team2 = new Team(team2)
        };

        Assert.Equal(versus1, versus2);
        Assert.Equal(versus1, versus3);
        Assert.Equal(versus3, versus2);
    }

    [Fact]
    public void TwentyTwoPlayers_Split_FastAndCorrect()
    {
        var players = MockedPlayersDatabase.Players;
        Assert.Equal(22, players.Count);

        var sw = Stopwatch.StartNew();
        Versus result = _teamSplitter.BestSplitRandomFromTops(players);
        sw.Stop();

        Assert.Equal(11, result.Team1.Players.Count);
        Assert.Equal(11, result.Team2.Players.Count);
        Assert.True(sw.Elapsed.TotalSeconds < 5, $"Split took {sw.Elapsed.TotalSeconds:F2}s — expected under 5s");
    }

    [Fact]
    public void RepeatedPlayers_Set_DoesNotAllowRepeated()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Canijo", Level = 100 },
            new Player { Name = "Ale", Level = 50 },
            new Player { Name = "Ale", Level = 50 },
        ];
        players.Add(new Player { Name = "Ale", Level = 50 });

        Assert.Equal(2, players.Count);
    }

    [Fact]
    public void RepeatedTeams_Set_DoesNotAllowRepeated()
    {
        HashSet<Team> teams =
        [
            new Team
            {
                Players =
                [
                    new Player { Name = "Canijo", Level = 100 },
                    new Player { Name = "Ale", Level = 50 }
                ]
            },
            new Team
            {
                Players =
                [
                    new Player { Name = "Antonio", Level = 50 },
                    new Player { Name = "Roberto", Level = 10 }
                ]
            },
            new Team
            {
                Players =
                [
                    new Player { Name = "Antonio", Level = 50 },
                    new Player { Name = "Roberto", Level = 10 }
                ]
            },
            new Team
            {
                Players =
                [
                    new Player { Name = "Roberto", Level = 10 },
                    new Player { Name = "Antonio", Level = 50 },
                ]
            }
        ];

        Assert.Equal(2, teams.Count);
    }

    [Fact]
    public void TwoVersusDifferentOrders_Equals_Same()
    {
        Versus versus1 = new()
        {
            Team1 = new()
            {
                Players = [
                new Player { Name = "Ale", Level = 80 },
                new Player { Name = "Roberto", Level = 1 },
            ]
            },
            Team2 = new()
            {
                Players = [
                new Player { Name = "Diego", Level = 50 },
                new Player { Name = "Miki", Level = 75 },
            ]
            },
        };

        Versus versus2 = new()
        {
            Team1 = new()
            {
                Players = [
                new Player { Name = "Miki", Level = 75 },
                new Player { Name = "Diego", Level = 50 },
            ]
            },
            Team2 = new()
            {
                Players = [
                new Player { Name = "Roberto", Level = 1 },
                new Player { Name = "Ale", Level = 80 },
            ]
            },
        };

        Assert.Equal(versus1.GetHashCode(), versus2.GetHashCode());
    }

    [Fact]
    public void TwoPlayersSame_HashCode_Equals()
    {
        Player player1 = new() { Name = "Ale", Level = 80 };
        Player player2 = new() { Name = "Ale", Level = 80 };

        Assert.Equal(player1.GetHashCode(), player2.GetHashCode());
        Assert.Equal(player1, player2);
    }

    [Fact]
    public void TwoTeamsSame_HashCode_Equals()
    {
        Team team1 = new()
        {
            Players =
            [
                new Player { Name = "Ale", Level = 80 },
                new Player { Name = "Roberto", Level = 1 },
            ]
        };

        Team team2 = new()
        {
            Players =
            [
                new Player { Name = "Roberto", Level = 1 },
                new Player { Name = "Ale", Level = 80 },
            ]
        };

        Assert.Equal(team1.GetHashCode(), team2.GetHashCode());
        Assert.Equal(team1, team2);
    }

    [Fact]
    public void Split_WithoutLabels_ReportsNoViolations()
    {
        SplitOutcome outcome = _teamSplitter.Split(MockedPlayersDatabase.Players);

        Assert.Empty(outcome.ViolatedLabels);
        Assert.False(outcome.HasViolations);
    }

    [Fact]
    public void TwoPlayersSameLabel_AreAlwaysInDifferentTeams()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Canijo", Level = 100, Labels = ["goalkeeper"] },
            new Player { Name = "Roberto", Level = 10, Labels = ["goalkeeper"] },
            new Player { Name = "Ale", Level = 50 },
            new Player { Name = "Antonio", Level = 50 },
        ];

        for (int i = 0; i < 20; i++)
        {
            SplitOutcome outcome = _teamSplitter.Split(players);

            Assert.Empty(outcome.ViolatedLabels);
            Assert.NotEqual(TeamOf(outcome, "Canijo"), TeamOf(outcome, "Roberto"));
        }
    }

    [Fact]
    public void PlayerWithSeveralLabels_AllLabelsAreRespected()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Canijo", Level = 100, Labels = ["goalkeeper", "defender"] },
            new Player { Name = "Roberto", Level = 10, Labels = ["goalkeeper"] },
            new Player { Name = "Ale", Level = 50, Labels = ["defender"] },
            new Player { Name = "Antonio", Level = 50 },
        ];

        for (int i = 0; i < 20; i++)
        {
            SplitOutcome outcome = _teamSplitter.Split(players);

            Assert.Empty(outcome.ViolatedLabels);
            Assert.NotEqual(TeamOf(outcome, "Canijo"), TeamOf(outcome, "Roberto"));
            Assert.NotEqual(TeamOf(outcome, "Canijo"), TeamOf(outcome, "Ale"));
        }
    }

    [Fact]
    public void LabelsWithoutCaseDifferences_AreTreatedAsTheSameLabel()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Canijo", Level = 100, Labels = ["Goalkeeper"] },
            new Player { Name = "Roberto", Level = 10, Labels = ["goalkeeper"] },
            new Player { Name = "Ale", Level = 50 },
            new Player { Name = "Antonio", Level = 50 },
        ];

        SplitOutcome outcome = _teamSplitter.Split(players);

        Assert.Empty(outcome.ViolatedLabels);
        Assert.NotEqual(TeamOf(outcome, "Canijo"), TeamOf(outcome, "Roberto"));
    }

    [Fact]
    public void ThreePlayersSameLabel_ReturnsBestEffortAndWarns()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Gk1", Level = 40, Labels = ["goalkeeper"] },
            new Player { Name = "Gk2", Level = 60, Labels = ["goalkeeper"] },
            new Player { Name = "Gk3", Level = 50, Labels = ["goalkeeper"] },
            new Player { Name = "Field", Level = 50 },
        ];

        SplitOutcome outcome = _teamSplitter.Split(players);

        // Three goalkeepers over two teams can never be fully separated.
        Assert.Single(outcome.ViolatedLabels);
        Assert.Equal("goalkeeper", outcome.ViolatedLabels[0]);
        Assert.Equal(2, outcome.Versus.Team1.Players.Count);
        Assert.Equal(2, outcome.Versus.Team2.Players.Count);

        // Minimum possible breakage: exactly one pair shares a team.
        Assert.Equal(1, BrokenPairs(outcome.Versus));

        // Among the best-effort splits, the most balanced one is chosen.
        Assert.Equal(0, outcome.Versus.LevelDiff);
    }

    [Fact]
    public void LabelsArePreferredOverPerfectBalance()
    {
        HashSet<Player> players =
        [
            new Player { Name = "Canijo", Level = 100, Labels = ["goalkeeper"] },
            new Player { Name = "Roberto", Level = 10, Labels = ["goalkeeper"] },
            new Player { Name = "Ale", Level = 50 },
            new Player { Name = "Antonio", Level = 50 },
        ];

        SplitOutcome outcome = _teamSplitter.Split(players);

        Assert.Empty(outcome.ViolatedLabels);
        Assert.NotEqual(TeamOf(outcome, "Canijo"), TeamOf(outcome, "Roberto"));

        // Keeping the goalkeepers apart forces 60 / 150 -> diff 90 instead of the
        // unconstrained optimum of 100 / 110 -> diff 10.
        Assert.Equal(90, outcome.Versus.LevelDiff);
    }

    [Fact]
    public void TopSplits_WithLabels_OnlyReturnsSplitsThatHonourThem()
    {
        HashSet<Player> players =
        [
            new Player { Name = "A", Level = 10, Labels = ["x"] },
            new Player { Name = "B", Level = 20, Labels = ["x"] },
            new Player { Name = "C", Level = 30, Labels = ["y"] },
            new Player { Name = "D", Level = 40, Labels = ["y"] },
            new Player { Name = "E", Level = 50 },
            new Player { Name = "F", Level = 60 },
        ];

        HashSet<Versus> tops = _teamSplitter.TopSplits(players);

        Assert.NotEmpty(tops);
        Assert.All(tops, versus => Assert.Equal(0, BrokenPairs(versus)));
        Assert.All(tops, versus => Assert.Equal(3, versus.Team1.Players.Count));
        Assert.All(tops, versus => Assert.Equal(3, versus.Team2.Players.Count));
        Assert.All(tops, versus => Assert.Equal(10, versus.LevelDiff));
    }

    [Fact]
    public void PlayersWithDifferentLabels_AreNotEqual()
    {
        Player player1 = new() { Name = "Ale", Level = 80, Labels = ["goalkeeper"] };
        Player player2 = new() { Name = "Ale", Level = 80, Labels = ["defender"] };

        Assert.NotEqual(player1, player2);
    }

    [Fact]
    public void PlayersWithSameLabelDifferentCase_AreEqual()
    {
        Player player1 = new() { Name = "Ale", Level = 80, Labels = ["Goalkeeper"] };
        Player player2 = new() { Name = "Ale", Level = 80, Labels = ["goalkeeper"] };

        Assert.Equal(player1, player2);
        Assert.Equal(player1.GetHashCode(), player2.GetHashCode());
    }

    private static int TeamOf(SplitOutcome outcome, string playerName) =>
        outcome.Versus.Team1.Players.Any(p => p.Name == playerName) ? 1 : 2;

    /// <summary>Number of same-team player pairs that share an exclusion label.</summary>
    private static int BrokenPairs(Versus versus)
    {
        int broken = 0;

        foreach (var team in new[] { versus.Team1, versus.Team2 })
        {
            var players = team.Players.ToList();

            for (int i = 0; i < players.Count; i++)
            {
                for (int j = i + 1; j < players.Count; j++)
                {
                    if (players[i].Labels.Overlaps(players[j].Labels)) broken++;
                }
            }
        }

        return broken;
    }
}
