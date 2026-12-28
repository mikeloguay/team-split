using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeamSplit.Api.Migrations;

/// <inheritdoc />
public partial class _20261228193327_MatchGoals : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Team1Goals",
            table: "Matches",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Team2Goals",
            table: "Matches",
            type: "integer",
            nullable: true);

        // Preserve legacy free-text scores like "7 - 5" when possible.
        migrationBuilder.Sql("""
            UPDATE "Matches"
            SET "Team1Goals" = substring("Result" from '^\s*(\d+)\s*\D+\s*(\d+)\s*$')::int,
                "Team2Goals" = substring("Result" from '^\s*\d+\s*\D+\s*(\d+)\s*$')::int
            WHERE "Result" ~ '^\s*\d+\s*\D+\s*\d+\s*$';
            """);

        migrationBuilder.DropColumn(
            name: "Result",
            table: "Matches");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Result",
            table: "Matches",
            type: "text",
            nullable: true);

        migrationBuilder.Sql("""
            UPDATE "Matches"
            SET "Result" = "Team1Goals"::text || ' - ' || "Team2Goals"::text
            WHERE "Team1Goals" IS NOT NULL AND "Team2Goals" IS NOT NULL;
            """);

        migrationBuilder.DropColumn(
            name: "Team1Goals",
            table: "Matches");

        migrationBuilder.DropColumn(
            name: "Team2Goals",
            table: "Matches");
    }
}
