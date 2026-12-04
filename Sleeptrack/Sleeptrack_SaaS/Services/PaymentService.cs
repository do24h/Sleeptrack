using System.Globalization;
using Stripe;
using Stripe.Checkout;
using Sleeptrack_SaaS.Models;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Services;

public interface IPaymentService
{
    /// <summary>Faux tant qu'aucune clé Stripe n'est configurée.</summary>
    bool EstConfigure { get; }

    /// <summary>Ouvre une session de paiement et renvoie son URL, ou null si Stripe n'est pas configuré.</summary>
    Task<string?> CreateCheckoutUrlAsync(Order order, string successUrl, string cancelUrl,
        CancellationToken ct = default);

    /// <summary>Redemande à Stripe si la session a bien été payée.</summary>
    Task<bool> IsPaidAsync(string sessionId, CancellationToken ct = default);
}

/// <summary>
/// US-43 — paiement par Stripe Checkout.
///
/// Sans clé configurée, EstConfigure est faux et CreateCheckoutUrlAsync renvoie null :
/// le contrôleur retombe alors sur l'écran simulé. C'est voulu — le projet doit rester
/// exécutable par le reste de l'équipe et au moment de la correction sans qu'on ait à
/// distribuer un compte Stripe.
/// </summary>
public sealed class StripePaymentService(IConfiguration configuration,
    ILogger<StripePaymentService> logger) : IPaymentService
{
    public bool EstConfigure => !string.IsNullOrWhiteSpace(configuration["Stripe:SecretKey"]);

    public async Task<string?> CreateCheckoutUrlAsync(Order order, string successUrl, string cancelUrl,
        CancellationToken ct = default)
    {
        if (!EstConfigure) return null;
        StripeConfiguration.ApiKey = configuration["Stripe:SecretKey"];

        var devise = Currencies.Find(order.Currency);

        var options = new SessionCreateOptions
        {
            Mode = "payment",
            // Le numéro de commande voyage avec la session : il permet de recoller les
            // deux côtés si on branche un jour un webhook.
            ClientReferenceId = order.Id.ToString(CultureInfo.InvariantCulture),
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = devise.Code.ToLowerInvariant(),
                        UnitAmount = MontantStripe(order.Amount, devise.Decimals),
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = $"Sleeptrack · {SleeptrackRules.CreditPackSize} crédits"
                        }
                    }
                }
            ]
            // Pas de PaymentMethodTypes : Stripe.net 53 l'a retiré de SessionCreateOptions.
            // Les moyens de paiement sont ceux activés dans le tableau de bord Stripe.
        };

        try
        {
            var session = await new SessionService().CreateAsync(options, cancellationToken: ct);
            return session.Url;
        }
        catch (StripeException ex)
        {
            // Une clé invalide ou une devise refusée ne doit pas renvoyer une page
            // d'erreur : la commande reste en attente et le membre peut réessayer.
            logger.LogError(ex, "Stripe a refusé la création de la session pour la commande {Id}.", order.Id);
            return null;
        }
    }

    public async Task<bool> IsPaidAsync(string sessionId, CancellationToken ct = default)
    {
        if (!EstConfigure || string.IsNullOrWhiteSpace(sessionId)) return false;
        StripeConfiguration.ApiKey = configuration["Stripe:SecretKey"];

        try
        {
            var session = await new SessionService().GetAsync(sessionId, cancellationToken: ct);
            return session.PaymentStatus == "paid";
        }
        catch (StripeException ex)
        {
            logger.LogError(ex, "Stripe n'a pas pu confirmer la session {Session}.", sessionId);
            return false;
        }
    }

    /// <summary>
    /// Stripe attend le montant dans la plus petite unité de la devise : 14,00 CAD
    /// devient 1400, mais 1500 JPY reste 1500 — le yen n'a pas de décimales. C'est
    /// exactement ce que porte CurrencyOption.Decimals depuis l'US-42.
    /// </summary>
    private static long MontantStripe(decimal montant, int decimales) =>
        (long)Math.Round(montant * (decimal)Math.Pow(10, decimales), MidpointRounding.AwayFromZero);
}
