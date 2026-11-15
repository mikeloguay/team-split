namespace TeamSplit.Api;

public record PlayerResponse(string Name, int Level, IReadOnlyList<string> Labels);
