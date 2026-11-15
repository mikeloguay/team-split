using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace TeamSplit.Api;

public static class DatabaseInitializer
{
    private const string MigrationsHistoryTable =
        """
        CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
            "MigrationId" character varying(150) NOT NULL,
            "ProductVersion" character varying(32) NOT NULL,
            CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
        );
        """;

    /// <summary>
    /// Applies pending EF Core migrations. Databases created before migrations
    /// existed (with <c>EnsureCreated</c>) are brought up to date and baselined
    /// so future migrations apply cleanly.
    /// </summary>
    public static async Task InitializeAsync(AppDbContext db, ILogger logger)
    {
        var creator = db.Database.GetService<IRelationalDatabaseCreator>();
        if (!await creator.ExistsAsync())
            await creator.CreateAsync();

        await db.Database.ExecuteSqlRawAsync(MigrationsHistoryTable);

        await BaselineLegacyDatabaseAsync(db, logger);

        await db.Database.MigrateAsync();
    }

    private static async Task BaselineLegacyDatabaseAsync(AppDbContext db, ILogger logger)
    {
        var applied = await db.Database.GetAppliedMigrationsAsync();
        if (applied.Any()) return;

        bool hasLegacySchema = await db.Database
            .SqlQueryRaw<bool>("""
                SELECT to_regclass('public."Players"') IS NOT NULL AS "Value"
                """)
            .SingleAsync();

        if (!hasLegacySchema) return; // Empty database: migrations will create everything.

        // The existing database was created with EnsureCreated(), so only columns
        // added after that point are missing.
        await db.Database.ExecuteSqlRawAsync(
            """ALTER TABLE "Players" ADD COLUMN IF NOT EXISTS "Labels" text[] NOT NULL DEFAULT ARRAY[]::text[];""");

        var baselineMigration = db.Database.GetMigrations().First();

        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
            VALUES ({0}, {1})
            ON CONFLICT DO NOTHING;
            """,
            baselineMigration,
            ProductInfo.GetVersion());

        logger.LogInformation(
            "Existing database detected: applied the exclusion-labels column and baselined migration {Migration}",
            baselineMigration);
    }
}
