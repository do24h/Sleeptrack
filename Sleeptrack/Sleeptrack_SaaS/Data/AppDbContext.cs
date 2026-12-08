using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions options) : base(options) { }

    public DbSet<SleepEntry> SleepEntries => Set<SleepEntry>();
    public DbSet<HabitEntry> HabitEntries => Set<HabitEntry>();
    public DbSet<SleepScore> SleepScores => Set<SleepScore>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<CreditTransaction> CreditTransactions => Set<CreditTransaction>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<ArticleView> ArticleViews => Set<ArticleView>();
    public DbSet<EquipmentClick> EquipmentClicks => Set<EquipmentClick>();
    public DbSet<Message> Messages => Set<Message>();

    public virtual Task LockSleepJournalAsync(string userId, CancellationToken ct) =>
        Database.ExecuteSqlInterpolatedAsync(
            $"SELECT [Id] FROM [AspNetUsers] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {userId}", ct);

    protected virtual string CheckColumn(string name) => $"[{name}]";

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.Timezone).HasMaxLength(64);
            e.Property(u => u.Goal).HasMaxLength(200);
            e.Property(u => u.PasswordResetCodeHash).HasMaxLength(500);
            e.Property(u => u.TargetSleepHours).HasPrecision(4, 1);
            e.Property(u => u.DateOfBirth).HasColumnType("date");
        });

        builder.Entity<Message>(e =>
        {
            e.Property(x => x.MemberUserId).HasMaxLength(450);
            e.Property(x => x.AuthorUserId).HasMaxLength(450);
            e.Property(x => x.Body).HasMaxLength(2000).IsRequired();
            e.HasOne(x => x.MemberUser).WithMany().HasForeignKey(x => x.MemberUserId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.MemberUserId, x.CreatedAt });
        });

        builder.Entity<SleepEntry>(e =>
        {
            e.Property(x => x.Date).HasColumnType("date");
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasOne(x => x.User).WithMany(u => u.SleepEntries).HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.UserId, x.Date }).IsUnique();   // une entrée par nuit
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SleepEntry_Quality", $"{CheckColumn("QualityRating")} BETWEEN 1 AND 10");
                t.HasCheckConstraint("CK_SleepEntry_Refreshment", $"{CheckColumn("RefreshmentRating")} BETWEEN 1 AND 10");
                t.HasCheckConstraint("CK_SleepEntry_Times", $"{CheckColumn("WakeTime")} > {CheckColumn("Bedtime")}");
                t.HasCheckConstraint("CK_SleepEntry_Counts", $"{CheckColumn("SleepOnsetMinutes")} >= 0 AND {CheckColumn("Awakenings")} >= 0");
            });
        });

        builder.Entity<HabitEntry>(e =>
        {
            e.Property(x => x.Date).HasColumnType("date");
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasOne(x => x.User).WithMany(u => u.HabitEntries).HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.UserId, x.Date }).IsUnique();   // une entrée par jour
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_HabitEntry_Stress", $"{CheckColumn("StressLevel")} BETWEEN 1 AND 10");
                t.HasCheckConstraint("CK_HabitEntry_Counts",
                    $"{CheckColumn("AlcoholDrinks")} >= 0 AND {CheckColumn("ScreenMinutesBeforeBed")} >= 0 AND {CheckColumn("ExerciseMinutes")} >= 0 AND {CheckColumn("NapMinutes")} >= 0");
            });
        });

        builder.Entity<SleepScore>(e =>
        {
            e.Property(x => x.Date).HasColumnType("date");
            e.Property(x => x.DurationScore).HasPrecision(5, 2);
            e.Property(x => x.QualityScore).HasPrecision(5, 2);
            e.Property(x => x.RoutineScore).HasPrecision(5, 2);
            e.Property(x => x.TotalScore).HasPrecision(5, 2);
            e.Property(x => x.HabitScore).HasPrecision(5, 2);
            e.HasOne(x => x.User).WithMany(u => u.SleepScores).HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.UserId, x.Date }).IsUnique();   // recalcul idempotent
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SleepScore_Duration", $"{CheckColumn("DurationScore")} BETWEEN 0 AND 40");
                t.HasCheckConstraint("CK_SleepScore_Quality", $"{CheckColumn("QualityScore")} BETWEEN 0 AND 30");
                t.HasCheckConstraint("CK_SleepScore_Routine", $"{CheckColumn("RoutineScore")} BETWEEN 0 AND 30");
                t.HasCheckConstraint("CK_SleepScore_Total", $"{CheckColumn("TotalScore")} BETWEEN 0 AND 100");
                t.HasCheckConstraint("CK_SleepScore_Habit", $"{CheckColumn("HabitScore")} IS NULL OR {CheckColumn("HabitScore")} BETWEEN 0 AND 100");
            });
        });

        builder.Entity<Report>(e =>
        {
            e.Property(x => x.DateRangeStart).HasColumnType("date");
            e.Property(x => x.DateRangeEnd).HasColumnType("date");
            e.Property(x => x.PdfPath).HasMaxLength(500);
            e.HasOne(x => x.User).WithMany(u => u.Reports).HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.UserId, x.CreatedAt });
        });

        builder.Entity<CreditTransaction>(e =>
        {
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.User).WithMany(u => u.CreditTransactions).HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.UserId, x.CreatedAt });
            e.ToTable(t => t.HasCheckConstraint("CK_CreditTransaction_Balance", $"{CheckColumn("Balance")} >= 0"));
        });

        builder.Entity<Order>(e =>
        {
            e.Property(x => x.StripeSessionId).HasMaxLength(255);
            e.Property(x => x.Amount).HasPrecision(10, 2);
            e.Property(x => x.Currency).HasMaxLength(3);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.User).WithMany(u => u.Orders).HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.StripeSessionId).IsUnique();
        });

        builder.Entity<Article>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Slug).HasMaxLength(160);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Summary).HasMaxLength(500);
            e.Property(x => x.CoverImageUrl).HasMaxLength(500);
            e.Property(x => x.Tags).HasMaxLength(200);
            e.HasOne(x => x.Author).WithMany(u => u.Articles).HasForeignKey(x => x.AuthorUserId)
             .OnDelete(DeleteBehavior.SetNull);   // supprimer un admin ne supprime pas ses articles
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => x.PublishedAt);
        });

        builder.Entity<Equipment>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.ImageUrl).HasMaxLength(500);
            e.Property(x => x.AffiliateUrl).HasMaxLength(1000);
            e.Property(x => x.Category).HasMaxLength(60);
            e.HasIndex(x => x.DisplayOrder);
        });

        builder.Entity<ArticleView>(e =>
        {
            e.Property(x => x.VisitorHash).HasMaxLength(64);
            e.HasOne(x => x.Article).WithMany().HasForeignKey(x => x.ArticleId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.ArticleId, x.VisitorHash });
        });

        builder.Entity<EquipmentClick>(e =>
        {
            e.HasOne(x => x.Equipment).WithMany().HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.EquipmentId, x.ClickedAt });
        });
    }
}
