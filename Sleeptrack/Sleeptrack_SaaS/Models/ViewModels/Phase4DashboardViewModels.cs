namespace Sleeptrack_SaaS.Models.ViewModels;

public record TrendPoint(DateTime Date, decimal? Score, double? MinutesAsleep,
    double? BedtimeDeviation, double? WakeDeviation);

public record SleepTrendsViewModel(int Days, IReadOnlyList<TrendPoint> Points,
    int AvailableDays, decimal? AverageScore, decimal? PreviousAverage);

public record AdminRevenue(string Currency, decimal Amount);

public record AdminActivity(DateTime At, string Kind);

public record AdminCountPoint(DateTime Date, int Count);

public record AdminArticleReads(string Title, int Reads, int UniqueReaders);

public record AdminAffiliateClicks(string Name, int Count);

public record AdminStatsViewModel(int Users, int Nights, int Reports, int MonthReports,
    long CreditsUsed, long CreditBalance, int Purchases, IReadOnlyList<AdminRevenue> Revenue,
    IReadOnlyList<AdminActivity> Activity, int Days, IReadOnlyList<AdminCountPoint> Registrations,
    IReadOnlyList<AdminCountPoint> WeeklyReports, IReadOnlyList<AdminArticleReads> Articles,
    IReadOnlyList<AdminAffiliateClicks> AffiliateClicks);
