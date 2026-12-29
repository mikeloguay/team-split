using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeamSplit.Api.Migrations;

/// <inheritdoc />
public partial class _20261229180441_PlayerLevelAdjust : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "LevelAdjust",
            table: "Players",
            type: "integer",
            nullable: false,
            defaultValue: 0);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "LevelAdjust",
            table: "Players");
    }
}
