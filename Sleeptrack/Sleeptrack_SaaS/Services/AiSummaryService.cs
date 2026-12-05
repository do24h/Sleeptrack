using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Models;

namespace Sleeptrack_SaaS.Services;

public interface IAiSummaryService
{
    /// <summary>
    /// Produit un résumé narratif à partir des scores DÉJÀ calculés.
    /// Renvoie null si aucun résumé n'a pu être produit : le rapport reste valide.
    /// </summary>
    Task<string?> SummarizeAsync(ReportData data, CancellationToken ct = default);
}

/// <summary>
/// US-63 — appel à un service d'IA externe.
///
/// Critère d'acceptation : « l'IA reçoit les scores déjà calculés et ne les calcule
/// jamais ». C'est la raison d'être de ConstruirePrompt : on n'envoie que des nombres
/// finis, et on demande une reformulation en français courant. Aucune valeur renvoyée
/// par le modèle n'est réinjectée dans le rapport — seul le texte est conservé.
///
/// L'API visée est celle, très répandue, des « chat completions » : un POST JSON avec
/// une liste de messages. Endpoint, clé et modèle viennent de la configuration, donc
/// changer de fournisseur ne demande pas de recompiler.
/// </summary>
public sealed class HttpAiSummaryService(
    IHttpClientFactory fabrique,
    IConfiguration configuration,
    ILogger<HttpAiSummaryService> logger) : IAiSummaryService
{
    public async Task<string?> SummarizeAsync(ReportData data, CancellationToken ct = default)
    {
        var cle = configuration["Ai:ApiKey"];
        var adresse = configuration["Ai:Endpoint"];
        if (string.IsNullOrWhiteSpace(cle) || string.IsNullOrWhiteSpace(adresse)) return null;

        var corps = new
        {
            model = configuration["Ai:Model"] ?? "gpt-4o-mini",
            max_tokens = 220,
            messages = new[]
            {
                new
                {
                    role = "user",
                    content = ConstruirePrompt(data)
                }
            }
        };

        try
        {
            using var client = fabrique.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(20);

            using var requete = new HttpRequestMessage(HttpMethod.Post, adresse)
            {
                Content = new StringContent(JsonSerializer.Serialize(corps), Encoding.UTF8, "application/json")
            };
            requete.Headers.TryAddWithoutValidation("Authorization", $"Bearer {cle}");

            using var reponse = await client.SendAsync(requete, ct);
            if (!reponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Le service d'IA a répondu {Code}.", (int)reponse.StatusCode);
                return null;
            }

            using var flux = await reponse.Content.ReadAsStreamAsync(ct);
            using var json = await JsonDocument.ParseAsync(flux, cancellationToken: ct);

            var texte = json.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return string.IsNullOrWhiteSpace(texte) ? null : texte.Trim();
        }
        catch (Exception ex)
        {
            // Un service d'IA lent ou en panne ne doit pas empêcher de générer un
            // rapport : le crédit a été débité, le rapport doit sortir.
            logger.LogError(ex, "Le résumé par IA a échoué ; le rapport est produit sans.");
            return null;
        }
    }

    private static string ConstruirePrompt(ReportData data)
    {
        var c = CultureInfo.InvariantCulture;
        var langue = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

        return $"""
                Tu rédiges un court résumé de sommeil pour la personne concernée, en trois
                phrases au maximum, dans la langue dont le code ISO est « {langue} ».

                Voici ses scores, DÉJÀ calculés. Reformule-les, ne les recalcule pas, et
                n'invente aucun chiffre qui ne figure pas ci-dessous :

                - nuits analysées : {data.DaysCount.ToString(c)}
                - score global moyen : {data.AvgTotal.ToString("0.#", c)} sur 100
                - durée : {data.AvgDuration.ToString("0.#", c)} sur 40
                - qualité : {data.AvgQuality.ToString("0.#", c)} sur 30
                - régularité : {data.AvgRoutine.ToString("0.#", c)} sur 30
                - meilleure nuit : {data.BestTotal.ToString(c)}
                - moins bonne nuit : {data.WorstTotal.ToString(c)}
                - évolution sur la seconde moitié de la période : {data.TrendDelta.ToString("0.#", c)} point(s)

                Ton neutre et encourageant. Pas de conseil médical, pas de diagnostic.
                Réponds uniquement par le résumé, sans titre ni liste.
                """;
    }
}

/// <summary>
/// Repli utilisé tant qu'aucune clé n'est configurée.
///
/// Ce service n'appelle AUCUNE intelligence artificielle : il compose une phrase à
/// partir des scores. Il porte donc une mention explicite, pour qu'un résumé fabriqué
/// localement ne puisse pas être pris pour un texte produit par un modèle.
/// </summary>
public sealed class LocalAiSummaryService(IStringLocalizer<SharedResource> localizer) : IAiSummaryService
{
    public Task<string?> SummarizeAsync(ReportData data, CancellationToken ct = default)
    {
        if (data.DaysCount == 0) return Task.FromResult<string?>(null);

        var culture = CultureInfo.CurrentCulture;

        var texte = new StringBuilder(localizer["Ai.LocalSummary",
            data.DaysCount.ToString(culture),
            data.AvgTotal.ToString("0.#", culture),
            data.BestTotal.ToString(culture)].Value);

        // Les deux clés de tendance existent déjà depuis l'US-53 et sont traduites
        // dans les neuf langues : inutile d'en créer de nouvelles.
        if (data.TrendDelta >= 5)
            texte.Append(' ').Append(localizer["Advice.TrendUp",
                data.TrendDelta.ToString("0.#", culture)].Value);
        else if (data.TrendDelta <= -5)
            texte.Append(' ').Append(localizer["Advice.TrendDown",
                Math.Abs(data.TrendDelta).ToString("0.#", culture)].Value);

        texte.Append(' ').Append(localizer["Ai.LocalNote"].Value);

        return Task.FromResult<string?>(texte.ToString());
    }
}
