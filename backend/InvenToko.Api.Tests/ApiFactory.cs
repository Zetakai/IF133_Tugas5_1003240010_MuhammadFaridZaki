using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace InvenToko.Api.Tests;

// nyalain API beneran di memori (tanpa buka port) buat dites
// tiap kelas test dapat file database SQLite sendiri, jadi datanya ga saling ganggu
public class ApiFactory : WebApplicationFactory<Program>
{
    // password ini cuma dipakai di test, bukan password admin asli
    public const string AdminUsername = "admin";
    public const string AdminPassword = "AdminTest123";

    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"inventoko-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_dbPath}");
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Jwt:Key", "kunci-jwt-khusus-test-minimal-32-karakter");
        builder.UseSetting("SeedAdmin:Username", AdminUsername);
        builder.UseSetting("SeedAdmin:Password", AdminPassword);
        builder.UseSetting("Cors:AllowedOrigins:0", "http://localhost:4200");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        // hapus file database test
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        foreach (var file in new[] { _dbPath, _dbPath + "-shm", _dbPath + "-wal" })
        {
            if (File.Exists(file))
            {
                File.Delete(file);
            }
        }
    }
}
