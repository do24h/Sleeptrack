using Sleeptrack_SaaS.Models;

namespace Sleeptrack_SaaS.Services;

/// <summary>
/// US-42 — lit le cookie de devise au début de chaque requête.
///
/// Même rôle que UseSleeptrackLocalization pour la culture : la devise choisie doit être
/// connue avant que la moindre vue ne s'affiche, sinon les premiers montants de la page
/// sortiraient dans la devise de la langue et les suivants dans celle choisie.
///
/// À placer APRÈS UseSleeptrackLocalization : quand aucune devise n'est choisie, la
/// langue sert de repli, et il faut donc qu'elle soit déjà établie.
/// </summary>
public static class CurrencySetup
{
    public static IApplicationBuilder UseSleeptrackCurrency(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            // Un cookie trafiqué ou une devise retirée du catalogue sont ignorés :
            // UseForRequest ne retient qu'un code du catalogue, sinon null.
            Currencies.UseForRequest(context.Request.Cookies[Currencies.CookieName]);
            await next();
        });
}
