namespace Sleeptrack_SaaS.Models;

/// <summary>Règles métier du client regroupées au même endroit.</summary>
public static class SleeptrackRules
{
    public const int FreeCreditsOnSignup = 10;
    public const int ReportCost = 1;
    public const int CreditPackSize = 30;
    public const int MaxReportRangeDays = 366;

    // US-42 — le prix du paquet et la devise ne sont plus ici : ils dépendent de la
    // langue affichée et vivent dans Currencies. Les deux anciennes constantes se
    // contredisaient (CreditPackPriceUsd annonçait des $ US, Order.Currency
    // enregistrait des CAD), ce qui affichait le même achat dans deux devises.
}
