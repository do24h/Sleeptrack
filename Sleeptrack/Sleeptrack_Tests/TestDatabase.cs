using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack.Tests;


internal sealed class TestDatabase : IDisposable
{
    public const string UserId = "test-user";

    private readonly SqliteConnection _connection;


    private sealed class TestDbContext(DbContextOptions<AppDbContext> options) : AppDbContext(options)
    {
        // Les requêtes de chaque scénario SQLite sont exécutées séquentiellement.
        public override Task LockSleepJournalAsync(string userId, CancellationToken ct) => Task.CompletedTask;

        protected override void ConfigureConventions(ModelConfigurationBuilder builder)
        {
            base.ConfigureConventions(builder);
            builder.Properties<decimal>().HaveConversion<double>();
        }
    }

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        Db = CreateContext();
        Db.Database.EnsureCreated();

        Db.Users.Add(new ApplicationUser
        {
            Id = UserId,
            UserName = "test@sleeptrack.local",
            Email = "test@sleeptrack.local",
            DateOfBirth = new DateTime(2000, 1, 1),
            Timezone = "America/Toronto",
            TargetSleepHours = 8
        });
        Db.SaveChanges();
    }

    public AppDbContext Db { get; }

    public AppDbContext CreateContext() => new TestDbContext(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public IScoreService Service => new ScoreService(Db);

    public async Task AddNightAsync(SleepEntry night)
    {
        Db.SleepEntries.Add(night);
        await Db.SaveChangesAsync();
    }

    public async Task AddHabitsAsync(HabitEntry habits)
    {
        Db.HabitEntries.Add(habits);
        await Db.SaveChangesAsync();
    }

    public Task<List<SleepScore>> ScoresAsync() =>
        Db.SleepScores.AsNoTracking().OrderBy(score => score.Date).ToListAsync();

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}