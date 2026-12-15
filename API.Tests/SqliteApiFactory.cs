using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;

namespace Hesketh.MecatolArchives.API.Tests;

/// <summary>
/// Uses a new SQLite database, as the in-memory one does not enforce relationships and starts with random data
/// </summary>
public sealed class SqliteApiFactory : ApiFactory
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"mecatol-tests-{Guid.NewGuid()}.db");

    protected override void UseDatabase(IWebHostBuilder builder)
    {
        builder.UseSetting("DatabaseMode", "sqlite");
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_path}");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        // Connections are kept open for reuse, which stops the file from being deleted
        using var connection = new SqliteConnection($"Data Source={_path}");
        SqliteConnection.ClearPool(connection);
        File.Delete(_path);
    }
}
