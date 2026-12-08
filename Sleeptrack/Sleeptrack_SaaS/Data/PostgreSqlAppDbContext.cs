using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Data;

/// <summary>PostgreSQL model used by the container deployment. SQL Server remains the local default.</summary>
public sealed class PostgreSqlAppDbContext(DbContextOptions<PostgreSqlAppDbContext> options)
    : AppDbContext(options), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override string CheckColumn(string name) => $"\"{name}\"";

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<SleepEntry>(entry =>
        {
            entry.Property(night => night.Bedtime).HasColumnType("timestamp without time zone");
            entry.Property(night => night.WakeTime).HasColumnType("timestamp without time zone");
        });
    }

    public override Task LockSleepJournalAsync(string userId, CancellationToken ct) =>
        Database.ExecuteSqlInterpolatedAsync(
            $"SELECT \"Id\" FROM \"AspNetUsers\" WHERE \"Id\" = {userId} FOR UPDATE", ct);
}

public sealed class PostgreSqlAppDbContextFactory : IDesignTimeDbContextFactory<PostgreSqlAppDbContext>
{
    public PostgreSqlAppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__PostgreSql")
            ?? "Host=localhost;Port=5432;Database=sleeptrack;Username=sleeptrack;Password=sleeptrack";
        var options = new DbContextOptionsBuilder<PostgreSqlAppDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new PostgreSqlAppDbContext(options);
    }
}
