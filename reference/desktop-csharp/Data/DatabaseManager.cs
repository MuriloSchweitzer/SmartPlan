using Microsoft.EntityFrameworkCore;
using System.IO;

namespace SmartPlan.Data;

public sealed class DatabaseManager
{
    private readonly DbContextOptions<SmartPlanDbContext> _options;

    public string DatabasePath { get; }

    public DatabaseManager(string? databasePath = null)
    {
        databasePath ??= Environment.GetEnvironmentVariable("SMARTPLAN_DB_PATH");
        if (string.IsNullOrWhiteSpace(databasePath))
        {
            var dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmartPlan");
            Directory.CreateDirectory(dataFolder);
            DatabasePath = Path.Combine(dataFolder, "smartplan.db");
        }
        else
        {
            DatabasePath = databasePath;
            var folder = Path.GetDirectoryName(DatabasePath);
            if (!string.IsNullOrWhiteSpace(folder)) Directory.CreateDirectory(folder);
        }
        _options = new DbContextOptionsBuilder<SmartPlanDbContext>()
            .UseSqlite($"Data Source={DatabasePath};Pooling=False")
            .Options;
    }

    public SmartPlanDbContext CreateContext() => new(_options);

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = ON;");
    }
}
