using System.ComponentModel.DataAnnotations.Schema;

namespace TeamSplit.Api;

public class PlayerEntity
{
    public required string UserId { get; set; }
    public required string Name { get; set; }

    /// <summary>Base level set manually by the user; never changed by automatic recalculations.</summary>
    public required int Level { get; set; }

    /// <summary>Cumulative adjustment from automatic level recalculations (positive or negative).</summary>
    public int LevelAdjust { get; set; }

    /// <summary>Level actually used for splitting and display: base level plus adjustments.</summary>
    [NotMapped]
    public int EffectiveLevel => Level + LevelAdjust;

    /// <summary>Exclusion labels, persisted as a PostgreSQL text[].</summary>
    public List<string> Labels { get; set; } = [];

    public UserEntity User { get; set; } = null!;
}
