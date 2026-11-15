namespace TeamSplit.Api;

public class PlayerEntity
{
    public required string UserId { get; set; }
    public required string Name { get; set; }
    public required int Level { get; set; }

    /// <summary>Exclusion labels, persisted as a PostgreSQL text[].</summary>
    public List<string> Labels { get; set; } = [];

    public UserEntity User { get; set; } = null!;
}
