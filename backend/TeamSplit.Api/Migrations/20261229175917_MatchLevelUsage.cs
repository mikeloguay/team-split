using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeamSplit.Api.Migrations;

/// <inheritdoc />
public partial class _20261229175917_MatchLevelUsage : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "UsedForLevelCalculation",
            table: "Matches",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "UsedForLevelCalculation",
            table: "Matches");
    }
}
