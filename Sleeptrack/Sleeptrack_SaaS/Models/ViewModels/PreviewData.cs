using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models.ViewModels;


public static class PreviewData
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public static ReportsIndexViewModel ReportsIndex(bool insufficient = false)
    {
        var vm = new ReportsIndexViewModel
        {
            Balance = insufficient ? 0 : 7,
            ShowInsufficientCredits = insufficient,
            Form = new GenerateReportViewModel
            {
                Start = Today.AddDays(-29).ToDateTime(TimeOnly.MinValue),
                End = Today.ToDateTime(TimeOnly.MinValue)
            }
        };

        if (!insufficient)
        {
            vm.Reports = new List<ReportRow>
            {
                new(3, Today.AddDays(-29), Today, DateTime.UtcNow.AddDays(-1), 82),
                new(2, Today.AddDays(-59), Today.AddDays(-30), DateTime.UtcNow.AddDays(-12), 74),
                new(1, Today.AddDays(-89), Today.AddDays(-60), DateTime.UtcNow.AddDays(-25), 69)
            };
            vm.Transactions = new List<CreditRow>
            {
                new(4, "", CreditTransactionType.Spend, -1, 7, "report:3", DateTime.UtcNow.AddDays(-1)),
                new(3, "", CreditTransactionType.Spend, -1, 8, "report:2", DateTime.UtcNow.AddDays(-12)),
                new(2, "", CreditTransactionType.Spend, -1, 9, "report:1", DateTime.UtcNow.AddDays(-25)),
                new(1, "", CreditTransactionType.FreeGrant, 10, 10, "signup", DateTime.UtcNow.AddDays(-30))
            };
        }
        return vm;
    }

    public static ReportData SampleData()
    {
        var rnd = new Random(7);
        var points = new List<ScorePoint>();
        for (var i = 29; i >= 0; i--)
        {
            var d = Math.Min(40, 24 + (29 - i) / 3 + rnd.Next(0, 8));
            var q = Math.Min(30, 16 + (29 - i) / 5 + rnd.Next(0, 8));
            var r = Math.Min(30, 15 + (29 - i) / 4 + rnd.Next(0, 8));
            points.Add(new ScorePoint(Today.AddDays(-i), d + q + r, d, q, r, rnd.Next(45, 90)));
        }
        var best = points.MaxBy(p => p.Total)!;
        var worst = points.MinBy(p => p.Total)!;

        return new ReportData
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
    }

    public static List<string> Recommendations() => new()
    {
        "Réduire l'écran avant le coucher (moyenne : 62 min)",
        "Garder un coucher plus constant (± 24 min)",
        "Dernière caféine avant 14 h",
        "Viser 8 h : vous êtes à 7 h 12 en moyenne"
    };

    public static ReportDetailsViewModel ReportDetails()
    {
        var data = SampleData();
        return new ReportDetailsViewModel
        {
            Report = new Report
            {
                Id = 3,
                UserId = "preview",
                DateRangeStart = data.Points[0].Date.ToDateTime(TimeOnly.MinValue),
                DateRangeEnd = data.Points[^1].Date.ToDateTime(TimeOnly.MinValue),
                CreatedAt = DateTime.UtcNow
            },
            Data = data,
            RangeLabel = DisplayHelpers.Range(data.Points[0].Date, data.Points[^1].Date),
            Recommendations = Recommendations(),
            Email = "rose@exemple.com"
        };
    }

    public static BuyCreditsViewModel Buy() => new()
    {
        Balance = 10,
        Price = Currencies.Current.PackPrice,
        Currency = Currencies.Current.Code,
        Purchases = new List<PurchaseRow>
        {
            new(Today.AddDays(-50), 30, Currencies.Current.PackPrice, Currencies.Current.Code, OrderStatus.Paid),
            new(Today.AddDays(-90), 30, Currencies.Current.PackPrice, Currencies.Current.Code, OrderStatus.Paid)
        }
    };

    public static Order PaidOrder() => new()
    {
        Id = 7,
        UserId = "preview",
        // US-42 — l'écran de paiement est encore simulé (le vrai Stripe arrive en
        // phase 9) : on y montre au moins la devise et le prix de la langue affichée.
        Amount = Currencies.Current.PackPrice,
        Currency = Currencies.Current.Code,
        Status = OrderStatus.Paid,
        CreditsGranted = 30,
        StripeSessionId = "cs_test_a1B2c3D4e5",
        CreatedAt = DateTime.UtcNow
    };

    public static Order PendingOrder() => new()
    {
        Id = 7,
        UserId = "preview",
        // US-42 — l'écran de paiement est encore simulé (le vrai Stripe arrive en
        // phase 9) : on y montre au moins la devise et le prix de la langue affichée.
        Amount = Currencies.Current.PackPrice,
        Currency = Currencies.Current.Code,
        Status = OrderStatus.Pending,
        CreditsGranted = 0,
        StripeSessionId = "cs_test_a1B2c3D4e5",
        CreatedAt = DateTime.UtcNow
    };

    public static Order CanceledOrder() => new()
    {
        Id = 7,
        UserId = "preview",
        // US-42 — l'écran de paiement est encore simulé (le vrai Stripe arrive en
        // phase 9) : on y montre au moins la devise et le prix de la langue affichée.
        Amount = Currencies.Current.PackPrice,
        Currency = Currencies.Current.Code,
        Status = OrderStatus.Canceled,
        CreditsGranted = 0,
        StripeSessionId = "cs_test_a1B2c3D4e5",
        CreatedAt = DateTime.UtcNow
    };

    public static AdminReportsViewModel AdminReports(int? selectedId = null)
    {
        var items = new List<AdminReportRow>
        {
            new(1, "rose@exemple.com", Today.AddDays(-29), Today, DateTime.UtcNow.AddDays(-1), 82, 30),
            new(2, "alex@exemple.com", Today.AddDays(-59), Today.AddDays(-30), DateTime.UtcNow.AddDays(-12), 74, 30),
            new(3, "sam@exemple.com", Today.AddDays(-14), Today, DateTime.UtcNow.AddDays(-2), 70, 15),
            new(4, "lea@exemple.com", Today.AddDays(-14), Today.AddDays(-1), DateTime.UtcNow.AddDays(-15), 66, 15),
            new(5, "rose@exemple.com", Today.AddDays(-59), Today.AddDays(-30), DateTime.UtcNow.AddDays(-40), 71, 30),
            new(6, "alex@exemple.com", Today.AddDays(-89), Today.AddDays(-60), DateTime.UtcNow.AddDays(-55), 63, 30)
        };
        var selected = items.FirstOrDefault(i => i.Id == selectedId) ?? items[0];

        return new AdminReportsViewModel
        {
            Page = 1,
            TotalPages = 1,
            TotalReports = 91,
            ReportsLast30Days = 23,
            CreditsSpent = 120,
            Items = items,
            Selected = new AdminReportDetail
            {
                Id = selected.Id,
                UserEmail = selected.UserEmail,
                RangeLabel = DisplayHelpers.Range(selected.Start, selected.End),
                Data = SampleData(),
                Recommendations = Recommendations().Take(3).ToList()
            }
        };
    }

    public static AdminCreditsViewModel AdminCredits() => new()
    {
        Page = 1,
        TotalPages = 1,
        CreditsAwarded = 2480 - 420,
        CreditsPurchased = 420,
        CreditsSpent = 120,
        // US-42 — les revenus sont groupés par devise : les commandes de démonstration
        // ci-dessous sont en USD, le total l'est donc aussi.
        Revenue = new List<AdminRevenue> { new("USD", 140m) },
        PaidOrders = 14,
        PendingOrders = 1,
        Transactions = new List<CreditRow>
        {
            new(4, "rose@exemple.com", CreditTransactionType.FreeGrant, 10, 10, null, DateTime.UtcNow.AddDays(-55)),
            new(3, "rose@exemple.com", CreditTransactionType.Spend, -1, 9, "Rapport #12", DateTime.UtcNow.AddDays(-25)),
            new(2, "alex@exemple.com", CreditTransactionType.Purchase, 30, 39, "Order #7", DateTime.UtcNow.AddDays(-53)),
            new(1, "alex@exemple.com", CreditTransactionType.Spend, -1, 38, "Rapport #9", DateTime.UtcNow.AddDays(-53))
        },
        Orders = new List<OrderRow>
        {
            new(3, "alex@exemple.com", 10m, "USD", OrderStatus.Paid, 30, "cs_test_a1B2c3D4e5", DateTime.UtcNow.AddDays(-53)),
            new(2, "sam@exemple.com", 10m, "USD", OrderStatus.Paid, 30, "cs_test_c3D4e5F6g7", DateTime.UtcNow.AddDays(-30)),
            new(1, "lea@exemple.com", 10m, "USD", OrderStatus.Pending, 0, "cs_test_e5F6g7H8i9", DateTime.UtcNow.AddDays(-1))
        }
    };
}
