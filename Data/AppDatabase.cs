using SQLite;
using Lab5_Solodovnyk.Models;

namespace Lab5_Solodovnyk.Data;

public class AppDatabase
{
    private SQLiteAsyncConnection? _connection;
    private readonly SemaphoreSlim _initLock = new(1, 1);

    public string DbPath { get; } = Path.Combine(FileSystem.AppDataDirectory, "students.db3");

    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_connection is not null) return _connection;

        await _initLock.WaitAsync();
        try
        {
            if (_connection is null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);

                var connection = new SQLiteAsyncConnection(
                    DbPath,
                    SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

                await MigrateAsync(connection);
                _connection = connection;
            }
        }
        finally
        {
            _initLock.Release();
        }

        return _connection;
    }

    // Версіонування схеми БД
    private static async Task MigrateAsync(SQLiteAsyncConnection db)
    {
        var version = await db.ExecuteScalarAsync<int>("PRAGMA user_version");

        if (version < 1)
        {
            await db.CreateTableAsync<Student>();
            await db.CreateTableAsync<SyncQueueItem>();
            await db.ExecuteAsync("PRAGMA user_version = 1");
        }

        // Наступні версії схеми додавалися б тут:
        // if (version < 2) { ALTER TABLE ...; PRAGMA user_version = 2 }
    }
}