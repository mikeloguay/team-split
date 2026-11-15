namespace TeamSplit.Api;

public record CreatePlayerRequest(string Name, int Level, List<string>? Labels = null);
public record UpdatePlayerRequest(int Level, List<string>? Labels = null);
