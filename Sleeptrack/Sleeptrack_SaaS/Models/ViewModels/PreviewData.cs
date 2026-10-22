using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models.ViewModels;

/// <summary>
/// Données FICTIVES pour l aperçu des pages (PreviewController).
/// À supprimer quand les vrais contrôleurs seront branchés.
/// </summary>
public static class PreviewData
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public static ReportsIndexViewModel ReportsIndex() => new()
    {
        Balance = 7,
        Form = new GenerateReportViewModel { Start = Today.AddDays(-29), End = Today },
        Reports = new List<ReportRow>
        {
            new(3, Today.AddDays(-29), Today, DateTime.UtcNow.AddDays(-1), 74.5),
            new(2, Today.AddDays(-59), Today.AddDays(-30), DateTime.UtcNow.AddDays(-12), 68.2),
            new(1, Today.AddDays(-89), Today.AddDays(-60), DateTime.UtcNow.AddDays(-25), 61.9)
        },
        Transactions = new List<CreditRow>
        {
            new(4, "", CreditTransactionType.Spend, -1, 7, "report:3", DateTime.UtcNow.AddDays(-1)),
            new(3, "", CreditTransactionType.Spend, -1, 8, "report:2", DateTime.UtcNow.AddDays(-12)),
            new(2, "", CreditTransactionType.Spend, -1, 9, "report:1", DateTime.UtcNow.AddDays(-25)),
            new(1, "", CreditTransactionType.FreeGrant, 10, 10, "signup", DateTime.UtcNow.AddDays(-30))
        }
    };

    public static ReportDetailsViewModel ReportDetails()
    {
        var rnd = new Random(7);
        var points = new List<ScorePoint>();
        for (var i = 14; i >= 1; i--)
        {
            var d = rnd.Next(22, 41);
            var q = rnd.Next(14, 31);
            var r = rnd.Next(14, 31);
            points.Add(new ScorePoint(Today.AddDays(-i), d + q + r, d, q, r, rnd.Next(40, 96)));
        }
        var best = points.MaxBy(p => p.Total)!;
        var worst = points.MinBy(p => p.Total)!;

        var data = new ReportData
        {
            DaysCount = points.Count,
            AvgTotal = Math.Round(points.Average(p => p.Total), 1),
            AvgDuration = Math.Round(points.Average(p => p.Duration), 1),
            AvgQuality = Math.Round(points.Average(p => p.Quality), 1),
            AvgRoutine = Math.Round(points.Average(p => p.Routine), 1),
            AvgHabit = Math.Round(points.Average(p => p.Habit), 1),
            BestTotal = best.Total,
            BestDate = best.Date,
            WorstTotal = worst.Total,
            WorstDate = worst.Date,
            TrendDelta = 4.2,
            Points = points
        };

        return new ReportDetailsViewModel
        {
            Report = new Report
            {
                Id = 1,
                UserId = "preview",
                DateRangeStart = points[0].Date,
                DateRangeEnd = points[^1].Date,
                CreatedAt = DateTime.UtcNow
            },
            Data = data,
            Recommendations = new List<string>
            {
                "Gardez des heures de coucher et de lever régulières, même la fin de semaine.",
                "Limitez la caféine en fin de journée et les écrans avant le coucher.",
                "Belle progression sur la période : continuez ce qui fonctionne pour vous."
            }
        };
    }

    public static BuyCreditsViewModel Buy() => new() { Balance = 7 };

    public static BuyCreditsViewModel Insufficient() => new() { Balance = 0 };

    public static Order PaidOrder() => new()
    {
        Id = 12,
        UserId = "preview",
        AmountUsd = 10m,
        Status = OrderStatus.Paid,
        CreditsGranted = 30,
        StripeSessionId = "fake_preview",
        CreatedAt = DateTime.UtcNow
    };

    public static Order PendingOrder() => new()
    {
        Id = 12,
        UserId = "preview",
        AmountUsd = 10m,
        Status = OrderStatus.Pending,
        CreditsGranted = 0,
        StripeSessionId = "fake_preview",
        CreatedAt = DateTime.UtcNow
    };

    public static AdminReportsViewModel AdminReports() => new()
    {
        Page = 1,
        TotalPages = 1,
        TotalReports = 42,
        ReportsLast30Days = 17,
        CreditsSpent = 42,
        Items = new List<AdminReportRow>
        {
            new(3, "demo@sleeptrack.local", Today.AddDays(-29), Today, DateTime.UtcNow.AddDays(-1), 74.5, 30),
            new(2, "rose@example.com", Today.AddDays(-14), Today, DateTime.UtcNow.AddDays(-2), 70.1, 14),
            new(1, "amphy@example.com", Today.AddDays(-7), Today, DateTime.UtcNow.AddDays(-4), 66.8, 7)
        }
    };

    public static AdminCreditsViewModel AdminCredits(string tab)
    {
        var vm = new AdminCreditsViewModel
        {
            Tab = tab == "orders" ? "orders" : "transactions",
            Page = 1,
            TotalPages = 1,
            CreditsGranted = 40,
            CreditsPurchased = 90,
            CreditsSpent = 42,
            Revenue = 30m,
            PaidOrders = 3,
            PendingOrders = 1
        };
        vm.Transactions = new List<CreditRow>
        {
            new(3, "demo@sleeptrack.local", CreditTransactionType.Spend, -1, 7, "report:3", DateTime.UtcNow.AddDays(-1)),
            new(2, "demo@sleeptrack.local", CreditTransactionType.Purchase, 30, 8, "order:1", DateTime.UtcNow.AddDays(-10)),
            new(1, "rose@example.com", CreditTransactionType.FreeGrant, 10, 10, "signup", DateTime.UtcNow.AddDays(-30))
        };
        vm.Orders = new List<OrderRow>
        {
            new(3, "demo@sleeptrack.local", 10m, OrderStatus.Paid, 30, "fake_a1b2c3", DateTime.UtcNow.AddDays(-10)),
            new(2, "rose@example.com", 10m, OrderStatus.Canceled, 0, "fake_d4e5f6", DateTime.UtcNow.AddDays(-12)),
            new(1, "amphy@example.com", 10m, OrderStatus.Pending, 0, "fake_g7h8i9", DateTime.UtcNow.AddDays(-1))
        };
        return vm;
    }
}
