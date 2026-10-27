namespace Sleeptrack_SaaS.Models;

/// <summary>Règles métier du client regroupées au même endroit.</summary>
public static class SleeptrackRules
{
    public const int FreeCreditsOnSignup = 10;
    public const int ReportCost = 1;
    public const int CreditPackSize = 30;
    public const decimal CreditPackPriceUsd = 10m;
    public const int MaxReportRangeDays = 366;

    /// <summary>Libellé de la devise affiché dans les pages (le cahier des charges parle de $ US, les maquettes de $ CA).</summary>
    public const string CurrencyLabel = "$ US";
}
