using System.Data;
using Microsoft.EntityFrameworkCore;

namespace QueueHub.Infrastructure.Persistence;

public static class SchemaPatch
{
    public static async Task ApplyAsync(AppDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS DiningTables (
                Id TEXT NOT NULL CONSTRAINT PK_DiningTables PRIMARY KEY,
                VenueId TEXT NOT NULL,
                CounterId TEXT NOT NULL,
                Name TEXT NOT NULL,
                Capacity INTEGER NOT NULL,
                IsOpen INTEGER NOT NULL,
                CurrentTokenId TEXT NULL
            );
            """);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE UNIQUE INDEX IF NOT EXISTS IX_DiningTables_CounterId_Name
            ON DiningTables (CounterId, Name);
            """);
        await AddColumnIfMissingAsync(db, "Counters", "UsesTables", "INTEGER NOT NULL DEFAULT 0");
        await AddColumnIfMissingAsync(db, "Counters", "OnlineJoinOpen", "INTEGER NOT NULL DEFAULT 1");
        await AddColumnIfMissingAsync(db, "Counters", "TurnMinutes", "INTEGER NOT NULL DEFAULT 4");
        await AddColumnIfMissingAsync(db, "Tokens", "PartySize", "INTEGER NOT NULL DEFAULT 1");
        await AddColumnIfMissingAsync(db, "Tokens", "TableId", "TEXT NULL");
        await AddColumnIfMissingAsync(db, "DiningTables", "IsCleaning", "INTEGER NOT NULL DEFAULT 0");
    }

    private static async Task AddColumnIfMissingAsync(AppDbContext db, string table, string column, string definition)
    {
        var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync();

        await using var check = connection.CreateCommand();
        check.CommandText = $"PRAGMA table_info({table})";
        await using var reader = await check.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
                return;
        }
        await reader.DisposeAsync();

        await using var alter = connection.CreateCommand();
        alter.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {definition}";
        await alter.ExecuteNonQueryAsync();
    }
}
