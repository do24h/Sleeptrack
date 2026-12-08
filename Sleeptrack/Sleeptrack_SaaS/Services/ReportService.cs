using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Services;

public enum ReportStatus { Created, InsufficientCredits, NoData }

public record ReportResult(ReportStatus Status, int ReportId = 0);

public interface IReportService
{
    Task<ReportsIndexViewModel> GetIndexAsync(string userId, bool insufficient, CancellationToken ct = default);

    Task<ReportResult> GenerateAsync(string userId, DateTime start, DateTime end, CancellationToken ct = default);

    Task<ReportDetailsViewModel?> GetDetailsAsync(string userId, int id, CancellationToken ct = default);

    // Détail d'un rapport SANS filtre d'appartenance. Réservé à l'administration.
    Task<ReportDetailsViewModel?> GetAnyDetailsAsync(int id, CancellationToken ct = default);

    Task<AdminReportsViewModel> GetAdminAsync(string? q, int? id, int page = 1, CancellationToken ct = default);
}

public class ReportService(AppDbContext db, ICreditService credits, IAiSummaryService ai, LocalAiSummaryService localSummary) : IReportService
{
    public const int PageSize = 20;

    public const int Cost = 1;

    // ---------------- US-41 : liste ----------------
    public async Task<ReportsIndexViewModel> GetIndexAsync(string userId, bool insufficient,
        CancellationToken ct = default)
    {
        var reports = await db.Reports.AsNoTracking()
            .Where(report => report.UserId == userId)
            .OrderByDescending(report => report.CreatedAt)
            .ThenByDescending(report => report.Id)
            .Take(PageSize)
            .Select(report => new { report.Id, report.DateRangeStart, report.DateRangeEnd, report.CreatedAt, report.ScoresJson })
            .ToListAsync(ct);

        var transactions = await db.CreditTransactions.AsNoTracking()
            .Where(transaction => transaction.UserId == userId)
            .OrderByDescending(transaction => transaction.CreatedAt)
            .ThenByDescending(transaction => transaction.Id)
            .Take(PageSize)
            .Select(transaction => new
            {
                transaction.Id,
                transaction.Type,
                transaction.Amount,
                transaction.Balance,
                transaction.ReferenceId,
                transaction.CreatedAt
            })
            .ToListAsync(ct);

        return new ReportsIndexViewModel
        {
            CreditBalance = await credits.GetBalanceAsync(userId, ct),
            ShowInsufficientCredits = insufficient,
            Reports = reports.Select(report => new ReportRow(
                report.Id,
                DateOnly.FromDateTime(report.DateRangeStart),
                DateOnly.FromDateTime(report.DateRangeEnd),
                report.CreatedAt,
                (decimal)ReportJson.ReadData(report.ScoresJson).AvgTotal)).ToList(),
            Transactions = transactions.Select(transaction => new CreditRow(
                transaction.Id,
                string.Empty,
                transaction.Type,
                transaction.Amount,
                transaction.Balance,
                transaction.ReferenceId is null ? null : $"Rapport #{transaction.ReferenceId}",
                transaction.CreatedAt)).ToList()
        };
    }

    // ---------------- US-37 : génération ----------------
    public async Task<ReportResult> GenerateAsync(string userId, DateTime start, DateTime end,
        CancellationToken ct = default)
    {
        var first = start.Date;
        var last = end.Date;

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        await db.LockSleepJournalAsync(userId, ct);

        var balance = await credits.GetBalanceAsync(userId, ct);
        if (balance < Cost) return new ReportResult(ReportStatus.InsufficientCredits);

        var scores = await db.SleepScores.AsNoTracking()
            .Where(score => score.UserId == userId && score.Date >= first && score.Date <= last)
            .OrderBy(score => score.Date)
            .ToListAsync(ct);

        if (scores.Count == 0) return new ReportResult(ReportStatus.NoData);

        var data = Summarize(scores);

        // US-63 — l'IA reçoit les scores DÉJÀ calculés : Summarize a fini son travail
        // avant cet appel, et rien de ce que renvoie le service ne revient dans les
        // chiffres. Si le service échoue ou n'est pas configuré, SummarizeAsync rend
        // null et le rapport sort sans résumé — le crédit a été débité, il doit sortir.
        data.AiSummary = await ai.SummarizeAsync(data, ct);
        if (ai is not LocalAiSummaryService && !string.IsNullOrWhiteSpace(data.AiSummary))
            data.AiSummaryLanguage = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

        var report = new Report
        {
            UserId = userId,
            DateRangeStart = first,
            DateRangeEnd = last,
            ScoresJson = ReportJson.Serialize(data),
            RecommendationsJson = ReportJson.Serialize(Recommend(data)),
            CreatedAt = DateTime.UtcNow
        };

        db.Reports.Add(report);
        await db.SaveChangesAsync(ct);

        db.CreditTransactions.Add(new CreditTransaction
        {
            UserId = userId,
            Type = CreditTransactionType.Spend,
            Amount = -Cost,
            Balance = balance - Cost,
            ReferenceId = report.Id,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);
        return new ReportResult(ReportStatus.Created, report.Id);
    }

    // ---------------- US-38 : détail ----------------
    public async Task<ReportDetailsViewModel?> GetDetailsAsync(string userId, int id,
        CancellationToken ct = default)
    {
        var report = await db.Reports.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id && item.UserId == userId, ct);

        return report is null ? null : await BuildDetailsAsync(report, ct);
    }

    // L’accès admin est séparé de la recherche par propriétaire.
    public async Task<ReportDetailsViewModel?> GetAnyDetailsAsync(int id,
        CancellationToken ct = default)
    {
        var report = await db.Reports.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, ct);

        return report is null ? null : await BuildDetailsAsync(report, ct);
    }

    private async Task<ReportDetailsViewModel> BuildDetailsAsync(Report report,
        CancellationToken ct)
    {
        // Le courriel vient du propriétaire du rapport, pas de l'appelant : côté membre
        // c'est la même personne, côté administration c'est celle qu'il faut afficher.
        var email = await db.Users.AsNoTracking()
            .Where(user => user.Id == report.UserId)
            .Select(user => user.Email)
            .SingleOrDefaultAsync(ct) ?? string.Empty;

        var data = ReportJson.ReadData(report.ScoresJson);
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        if (string.IsNullOrWhiteSpace(data.AiSummary) || data.AiSummaryLanguage != language)
            data.AiSummary = await localSummary.SummarizeAsync(data, ct);

        return new ReportDetailsViewModel
        {
            Report = report,
            Data = data,
            Email = email,
            UserEmail = email,
            RangeLabel = DisplayHelpers.Range(
                DateOnly.FromDateTime(report.DateRangeStart),
                DateOnly.FromDateTime(report.DateRangeEnd)),
            Recommendations = ReportJson.ReadRecommendations(report.RecommendationsJson),
            AiSummary = data.AiSummary,
            Id = report.Id,
            Start = report.DateRangeStart,
            End = report.DateRangeEnd,
            CreatedAt = report.CreatedAt,
            AverageScore = (decimal)data.AvgTotal,
            DurationScore = (decimal)data.AvgDuration,
            QualityScore = (decimal)data.AvgQuality,
            RoutineScore = (decimal)data.AvgRoutine,
            HasPdf = !string.IsNullOrEmpty(report.PdfPath)
        };
    }

    // ---------------- US-53 : vue administrateur ----------------
    public async Task<AdminReportsViewModel> GetAdminAsync(string? q, int? id, int page = 1,
        CancellationToken ct = default)
    {
        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();

        var all = db.Reports.AsNoTracking();
        var filtered = q is null
            ? all
            : all.Where(report => report.User!.Email != null && report.User.Email.Contains(q));

        var count = await filtered.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var rows = await filtered
            .OrderByDescending(report => report.CreatedAt)
            .ThenByDescending(report => report.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(report => new
            {
                report.Id,
                Email = report.User!.Email,
                report.DateRangeStart,
                report.DateRangeEnd,
                report.CreatedAt,
                report.ScoresJson,
                report.RecommendationsJson
            })
            .ToListAsync(ct);

        var items = rows.Select(row => new AdminReportRow(
            row.Id,
            row.Email ?? string.Empty,
            DateOnly.FromDateTime(row.DateRangeStart),
            DateOnly.FromDateTime(row.DateRangeEnd),
            row.CreatedAt,
            (decimal)ReportJson.ReadData(row.ScoresJson).AvgTotal,
            Cost)).ToList();

        var chosen = rows.FirstOrDefault(row => row.Id == id) ?? rows.FirstOrDefault();
        var since = DateTime.UtcNow.AddDays(-30);

        return new AdminReportsViewModel
        {
            Q = q,
            Page = page,
            TotalPages = totalPages,
            TotalReports = await all.CountAsync(ct),
            ReportsLast30Days = await all.CountAsync(report => report.CreatedAt >= since, ct),
            CreditsSpent = Math.Abs(await db.CreditTransactions.AsNoTracking()
                .Where(transaction => transaction.Type == CreditTransactionType.Spend)
                .SumAsync(transaction => (int?)transaction.Amount, ct) ?? 0),
            Items = items,
            Selected = chosen is null ? null : new AdminReportDetail
            {
                Id = chosen.Id,
                UserEmail = chosen.Email ?? string.Empty,
                RangeLabel = DisplayHelpers.Range(
                    DateOnly.FromDateTime(chosen.DateRangeStart),
                    DateOnly.FromDateTime(chosen.DateRangeEnd)),
                Data = ReportJson.ReadData(chosen.ScoresJson),
                Recommendations = ReportJson.ReadRecommendations(chosen.RecommendationsJson)
            }
        };
    }

    private static ReportData Summarize(IReadOnlyList<SleepScore> scores)
    {
        var points = scores.Select(score => new ScorePoint(
            DateOnly.FromDateTime(score.Date),
            Whole(score.TotalScore),
            Whole(score.DurationScore),
            Whole(score.QualityScore),
            Whole(score.RoutineScore),
            Whole(score.HabitScore ?? 0))).ToList();

        var best = points.MaxBy(point => point.Total)!;
        var worst = points.MinBy(point => point.Total)!;

        var half = points.Count / 2;
        var trendDelta = points.Count < 2
            ? 0
            : Math.Round(points.Skip(half).Average(point => (double)point.Total)
                - points.Take(Math.Max(1, half)).Average(point => (double)point.Total), 1);

        return new ReportData
        {
            DaysCount = points.Count,
            AvgTotal = Average(points.Select(point => point.Total)),
            AvgDuration = Average(points.Select(point => point.Duration)),
            AvgQuality = Average(points.Select(point => point.Quality)),
            AvgRoutine = Average(points.Select(point => point.Routine)),
            AvgHabit = Average(scores.Where(score => score.HabitScore.HasValue)
                .Select(score => Whole(score.HabitScore!.Value))),
            BestTotal = best.Total,
            BestDate = best.Date,
            WorstTotal = worst.Total,
            WorstDate = worst.Date,
            TrendDelta = trendDelta,
            Points = points
        };
    }

    // US-53/US-54 — on enregistre une CLÉ de ressource, pas la phrase. Le texte est
    // traduit à l'affichage par DisplayHelpers.Advice(). Les deux conseils qui citent
    // un nombre le transportent après « | », au format invariant pour rester stable
    // en base quelle que soit la langue de celui qui a généré le rapport.
    private static List<string> Recommend(ReportData data)
    {
        var advice = new List<string>();

        if (data.AvgDuration < 24)
            advice.Add("Advice.Duration");

        if (data.AvgRoutine < 20)
            advice.Add("Advice.Routine");

        if (data.AvgQuality < 20)
            advice.Add("Advice.Quality");

        if (data.AvgHabit > 0 && data.AvgHabit < 70)
            advice.Add("Advice.Habits");

        if (data.TrendDelta <= -5)
            advice.Add($"Advice.TrendDown|{Math.Abs(data.TrendDelta).ToString("0.#", CultureInfo.InvariantCulture)}");
        else if (data.TrendDelta >= 5)
            advice.Add($"Advice.TrendUp|{data.TrendDelta.ToString("0.#", CultureInfo.InvariantCulture)}");

        if (data.DaysCount < 7)
            advice.Add("Advice.FewNights");

        if (advice.Count == 0)
            advice.Add("Advice.AllGood");

        return advice;
    }

    private static double Average(IEnumerable<int> values)
    {
        var list = values.ToList();
        return list.Count == 0 ? 0 : Math.Round(list.Average(), 1);
    }

    private static int Whole(decimal value) => (int)Math.Round(value, 0, MidpointRounding.AwayFromZero);
}
