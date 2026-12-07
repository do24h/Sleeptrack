using Sleeptrack_SaaS.Models;

namespace Sleeptrack_SaaS.Services;

// Applique le choix de devise après la localisation pour permettre le repli vers la culture.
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
