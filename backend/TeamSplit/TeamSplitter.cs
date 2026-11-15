using Microsoft.Extensions.Logging;

namespace TeamSplit;

public class TeamSplitter(ILogger<TeamSplitter> logger) : ITeamSplitter
{
    private const int Unreachable = int.MaxValue;

    // Non-bipartite components (e.g. three players sharing one label) have no
    // split that honours every rule, so every assignment is enumerated to find
    // the best-effort one. Above this size enumeration is not worth it and a
    // greedy two-colouring is used instead.
    private const int MaxEnumeratedComponentSize = 8;

    public Versus BestSplitRandomFromTops(HashSet<Player> players) => Split(players).Versus;

    public SplitOutcome Split(HashSet<Player> players)
    {
        var tops = TopSplits(players);
        var best = tops.ElementAt(Random.Shared.Next(tops.Count));
        var violatedLabels = FindViolatedLabels(best);

        if (violatedLabels.Count > 0)
            logger.LogWarning(
                "No split honours every exclusion label; {Count} label(s) could not be respected: {Labels}",
                violatedLabels.Count,
                string.Join(", ", violatedLabels));

        logger.LogInformation("Best split: {Split}", best);
        return new SplitOutcome(best, violatedLabels);
    }

    public HashSet<Versus> TopSplits(HashSet<Player> players)
    {
        Validate(players);
        logger.LogInformation("Splitting {Count} players", players.Count);

        var arr = players
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Level)
            .ToArray();

        int half = arr.Length / 2;
        int total = arr.Sum(p => p.Level);

        // Cost encoding: violated labels dominate, same-team pairs break ties.
        // No split can contain more than n*n same-team pairs, so this weight
        // makes the comparison lexicographic.
        int pairWeight = arr.Length * arr.Length + 1;

        var components = BuildComponents(arr, pairWeight);

        // dp[c,t,s] = minimum exclusion cost using the first c components, with
        // t players in team 1 and a level sum of s in team 1.
        var dp = BuildDP(components, half, total);

        // Prefer splits that honour every label (cost 0), then the smallest level
        // difference. Only sums <= total/2 are considered so that mirrored splits
        // (T1 vs T2 and T2 vs T1) are not generated twice.
        int bestCost = Unreachable;
        int bestDiff = Unreachable;
        for (int s = 0; s <= total / 2; s++)
        {
            int cost = dp[components.Count, half, s];
            if (cost == Unreachable) continue;

            int diff = total - 2 * s;
            if (cost < bestCost || (cost == bestCost && diff < bestDiff))
            {
                bestCost = cost;
                bestDiff = diff;
            }
        }

        var result = new HashSet<Versus>();
        var chosen = new ComponentOption?[components.Count];
        for (int s = 0; s <= total / 2; s++)
        {
            if (dp[components.Count, half, s] != bestCost || total - 2 * s != bestDiff)
                continue;

            CollectSplits(components, dp, components.Count, half, s, bestCost, chosen, arr, result);
        }

        logger.LogInformation(
            "Found {Count} optimal splits with diff {Diff}, {Labels} violated label(s) and {Pairs} same-team pair(s)",
            result.Count, bestDiff, bestCost / pairWeight, bestCost % pairWeight);

        return result;
    }

    /// <summary>
    /// Groups players into connected components of the "must be in different
    /// teams" graph. Players that share at least one label are connected.
    /// </summary>
    private List<Component> BuildComponents(Player[] arr, int pairWeight)
    {
        int n = arr.Length;

        var playersByLabel = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < n; i++)
        {
            foreach (var rawLabel in arr[i].Labels)
            {
                var label = rawLabel.Trim();
                if (label.Length == 0) continue;

                if (!playersByLabel.TryGetValue(label, out var group))
                    playersByLabel[label] = group = [];

                group.Add(i);
            }
        }

        // Unique edges: two players sharing several labels still only need one
        // "different team" edge.
        var edges = new HashSet<(int Low, int High)>();
        foreach (var group in playersByLabel.Values)
        {
            for (int a = 0; a < group.Count; a++)
            {
                for (int b = a + 1; b < group.Count; b++)
                {
                    int low = Math.Min(group[a], group[b]);
                    int high = Math.Max(group[a], group[b]);
                    edges.Add((low, high));
                }
            }
        }

        var adjacency = new List<int>[n];
        for (int i = 0; i < n; i++) adjacency[i] = [];
        foreach (var (low, high) in edges)
        {
            adjacency[low].Add(high);
            adjacency[high].Add(low);
        }

        var visited = new bool[n];
        var components = new List<Component>();

        for (int start = 0; start < n; start++)
        {
            if (visited[start]) continue;

            var members = new List<int>();
            var stack = new Stack<int>();
            stack.Push(start);
            visited[start] = true;

            while (stack.Count > 0)
            {
                int current = stack.Pop();
                members.Add(current);

                foreach (var neighbour in adjacency[current])
                {
                    if (visited[neighbour]) continue;
                    visited[neighbour] = true;
                    stack.Push(neighbour);
                }
            }

            var indices = members
                .OrderBy(i => arr[i].Name, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            components.Add(new Component
            {
                Indices = indices,
                Options = BuildOptions(arr, indices, edges, playersByLabel, pairWeight)
            });
        }

        return components;
    }

    /// <summary>
    /// Every component contributes a set of possible ways to divide its players
    /// between the two teams, each with a size, a level sum and the number of
    /// broken exclusion rules it implies.
    /// </summary>
    private List<ComponentOption> BuildOptions(
        Player[] arr,
        int[] indices,
        HashSet<(int Low, int High)> edges,
        Dictionary<string, List<int>> playersByLabel,
        int pairWeight)
    {
        int m = indices.Length;

        var localIndex = new Dictionary<int, int>(m);
        for (int i = 0; i < m; i++) localIndex[indices[i]] = i;

        var localEdges = new List<(int A, int B)>();
        foreach (var (low, high) in edges)
        {
            if (localIndex.TryGetValue(low, out int a) && localIndex.TryGetValue(high, out int b))
                localEdges.Add((a, b));
        }

        // All members of a label always live in the same component, so label
        // violations can be evaluated per component and added up.
        var localLabelGroups = new List<List<int>>();
        foreach (var group in playersByLabel.Values)
        {
            if (group.Count < 2) continue;

            var local = new List<int>(group.Count);
            foreach (var globalIndex in group)
            {
                if (localIndex.TryGetValue(globalIndex, out int localPosition))
                    local.Add(localPosition);
            }

            localLabelGroups.Add(local);
        }

        // A component without edges is a single unconstrained player.
        if (localEdges.Count == 0)
        {
            return
            [
                OptionFromMask(arr, indices, 0, localEdges, localLabelGroups, pairWeight),
                OptionFromMask(arr, indices, 1, localEdges, localLabelGroups, pairWeight)
            ];
        }

        // A connected "must differ" graph is satisfiable with two teams only when
        // it is bipartite. In that case there are exactly two valid orientations.
        if (TryTwoColor(m, localEdges, out int[] colors))
        {
            return
            [
                OptionFromColors(arr, indices, colors, flip: false, localEdges, localLabelGroups, pairWeight),
                OptionFromColors(arr, indices, colors, flip: true, localEdges, localLabelGroups, pairWeight)
            ];
        }

        if (m > MaxEnumeratedComponentSize)
        {
            logger.LogWarning(
                "Exclusion group of {Count} players cannot be fully satisfied and is too large to explore; using a greedy split",
                m);

            int[] greedy = GreedyTwoColor(m, localEdges);
            return
            [
                OptionFromColors(arr, indices, greedy, flip: false, localEdges, localLabelGroups, pairWeight),
                OptionFromColors(arr, indices, greedy, flip: true, localEdges, localLabelGroups, pairWeight)
            ];
        }

        // Unsatisfiable component: enumerate every two-team assignment so the DP
        // can pick the one that breaks the fewest rules. Fixing the first player
        // in team 2 and adding the mirror explicitly halves the work.
        int assignmentCount = 1 << m;
        int allBits = assignmentCount - 1;
        var options = new List<ComponentOption>(assignmentCount);

        for (int mask = 0; mask < assignmentCount; mask++)
        {
            if ((mask & 1) != 0) continue;

            options.Add(OptionFromMask(arr, indices, mask, localEdges, localLabelGroups, pairWeight));
            options.Add(OptionFromMask(arr, indices, allBits ^ mask, localEdges, localLabelGroups, pairWeight));
        }

        return options;
    }

    private static ComponentOption OptionFromColors(
        Player[] arr,
        int[] indices,
        int[] colors,
        bool flip,
        List<(int A, int B)> edges,
        List<List<int>> labelGroups,
        int pairWeight)
    {
        var inTeam1 = new bool[indices.Length];
        for (int i = 0; i < colors.Length; i++)
            inTeam1[i] = colors[i] == (flip ? 1 : 0);

        return BuildOption(arr, indices, inTeam1, edges, labelGroups, pairWeight);
    }

    private static ComponentOption OptionFromMask(
        Player[] arr,
        int[] indices,
        int mask,
        List<(int A, int B)> edges,
        List<List<int>> labelGroups,
        int pairWeight)
    {
        var inTeam1 = new bool[indices.Length];
        for (int i = 0; i < indices.Length; i++)
            inTeam1[i] = (mask & (1 << i)) != 0;

        return BuildOption(arr, indices, inTeam1, edges, labelGroups, pairWeight);
    }

    private static ComponentOption BuildOption(
        Player[] arr,
        int[] indices,
        bool[] inTeam1,
        List<(int A, int B)> edges,
        List<List<int>> labelGroups,
        int pairWeight)
    {
        int size = 0;
        int sum = 0;

        for (int i = 0; i < indices.Length; i++)
        {
            if (!inTeam1[i]) continue;
            size++;
            sum += arr[indices[i]].Level;
        }

        int violatedLabels = 0;
        foreach (var group in labelGroups)
        {
            int inTeam1Count = 0;
            foreach (var localIndex in group)
            {
                if (inTeam1[localIndex]) inTeam1Count++;
            }

            if (inTeam1Count >= 2 || group.Count - inTeam1Count >= 2)
                violatedLabels++;
        }

        int brokenPairs = 0;
        foreach (var (a, b) in edges)
        {
            if (inTeam1[a] == inTeam1[b]) brokenPairs++;
        }

        return new ComponentOption
        {
            Size = size,
            Sum = sum,
            Cost = violatedLabels * pairWeight + brokenPairs,
            InTeam1 = inTeam1
        };
    }

    private static bool TryTwoColor(int m, List<(int A, int B)> edges, out int[] colors)
    {
        var adjacency = BuildLocalAdjacency(m, edges);
        colors = new int[m];
        Array.Fill(colors, -1);

        colors[0] = 0;
        var queue = new Queue<int>();
        queue.Enqueue(0);

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();

            foreach (var neighbour in adjacency[current])
            {
                if (colors[neighbour] == -1)
                {
                    colors[neighbour] = 1 - colors[current];
                    queue.Enqueue(neighbour);
                }
                else if (colors[neighbour] == colors[current])
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static int[] GreedyTwoColor(int m, List<(int A, int B)> edges)
    {
        var adjacency = BuildLocalAdjacency(m, edges);
        var colors = new int[m];
        Array.Fill(colors, -1);

        for (int start = 0; start < m; start++)
        {
            if (colors[start] != -1) continue;

            colors[start] = 0;
            var queue = new Queue<int>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();

                foreach (var neighbour in adjacency[current])
                {
                    if (colors[neighbour] != -1) continue;
                    colors[neighbour] = 1 - colors[current];
                    queue.Enqueue(neighbour);
                }
            }
        }

        return colors;
    }

    private static List<int>[] BuildLocalAdjacency(int m, List<(int A, int B)> edges)
    {
        var adjacency = new List<int>[m];
        for (int i = 0; i < m; i++) adjacency[i] = [];

        foreach (var (a, b) in edges)
        {
            adjacency[a].Add(b);
            adjacency[b].Add(a);
        }

        return adjacency;
    }

    private static int[,,] BuildDP(List<Component> components, int half, int total)
    {
        int count = components.Count;
        var dp = new int[count + 1, half + 1, total + 1];

        for (int c = 0; c <= count; c++)
            for (int t = 0; t <= half; t++)
                for (int s = 0; s <= total; s++)
                    dp[c, t, s] = Unreachable;

        dp[0, 0, 0] = 0;

        for (int c = 0; c < count; c++)
        {
            var options = components[c].Options;

            for (int t = 0; t <= half; t++)
            {
                for (int s = 0; s <= total; s++)
                {
                    int current = dp[c, t, s];
                    if (current == Unreachable) continue;

                    foreach (var option in options)
                    {
                        int nextT = t + option.Size;
                        int nextS = s + option.Sum;

                        if (nextT > half || nextS > total) continue;

                        int nextCost = current + option.Cost;
                        if (nextCost < dp[c + 1, nextT, nextS])
                            dp[c + 1, nextT, nextS] = nextCost;
                    }
                }
            }
        }

        return dp;
    }

    private static void CollectSplits(
        List<Component> components,
        int[,,] dp,
        int index,
        int taken,
        int sum,
        int cost,
        ComponentOption?[] chosen,
        Player[] players,
        HashSet<Versus> result)
    {
        if (index == 0)
        {
            var team1 = new HashSet<Player>();
            var team2 = new HashSet<Player>();

            for (int c = 0; c < components.Count; c++)
            {
                var option = chosen[c]!;
                var indices = components[c].Indices;

                for (int i = 0; i < indices.Length; i++)
                    (option.InTeam1[i] ? team1 : team2).Add(players[indices[i]]);
            }

            result.Add(new Versus { Team1 = new Team(team1), Team2 = new Team(team2) });
            return;
        }

        var component = components[index - 1];
        foreach (var option in component.Options)
        {
            int previousTaken = taken - option.Size;
            int previousSum = sum - option.Sum;
            int previousCost = cost - option.Cost;

            if (previousTaken < 0 || previousSum < 0 || previousCost < 0) continue;
            if (dp[index - 1, previousTaken, previousSum] != previousCost) continue;

            chosen[index - 1] = option;
            CollectSplits(
                components, dp, index - 1, previousTaken, previousSum, previousCost,
                chosen, players, result);
        }
    }

    private static IReadOnlyList<string> FindViolatedLabels(Versus versus)
    {
        var labelsByKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var player in versus.Team1.Players.Concat(versus.Team2.Players))
        {
            foreach (var rawLabel in player.Labels)
            {
                var label = rawLabel.Trim();
                if (label.Length == 0) continue;
                labelsByKey.TryAdd(label, label);
            }
        }

        var team1Counts = CountLabels(versus.Team1);
        var team2Counts = CountLabels(versus.Team2);

        var violated = new List<string>();
        foreach (var (key, display) in labelsByKey)
        {
            team1Counts.TryGetValue(key, out int inTeam1);
            team2Counts.TryGetValue(key, out int inTeam2);

            if (inTeam1 > 1 || inTeam2 > 1)
                violated.Add(display);
        }

        violated.Sort(StringComparer.OrdinalIgnoreCase);
        return violated;
    }

    private static Dictionary<string, int> CountLabels(Team team)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var player in team.Players)
        {
            foreach (var rawLabel in player.Labels)
            {
                var label = rawLabel.Trim();
                if (label.Length == 0) continue;
                counts[label] = counts.GetValueOrDefault(label) + 1;
            }
        }

        return counts;
    }

    private static void Validate(HashSet<Player> players)
    {
        if (players.Count <= 0 || players.Count % 2 != 0)
            throw new ArgumentException("El número de jugadores debe ser par y mayor que cero.");
    }

    private sealed class Component
    {
        public required int[] Indices { get; init; }
        public required List<ComponentOption> Options { get; init; }
    }

    private sealed class ComponentOption
    {
        public required int Size { get; init; }
        public required int Sum { get; init; }
        public required int Cost { get; init; }
        public required bool[] InTeam1 { get; init; }
    }
}
