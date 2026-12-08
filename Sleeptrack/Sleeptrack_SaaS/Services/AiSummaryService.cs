using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Models;

namespace Sleeptrack_SaaS.Services;

public interface IAiSummaryService
{
    // Produit un résumé narratif à partir des scores DÉJÀ calculés.
    // Renvoie null si aucun résumé n'a pu être produit : le rapport reste valide.
    Task<string?> SummarizeAsync(ReportData data, CancellationToken ct = default);
}

// Envoie les scores calculés au fournisseur configuré pour obtenir un résumé.
public sealed class HttpAiSummaryService(
    IHttpClientFactory fabrique,
    IConfiguration configuration,
    ILogger<HttpAiSummaryService> logger) : IAiSummaryService
{
    public async Task<string?> SummarizeAsync(ReportData data, CancellationToken ct = default)
    {
        var cle = configuration["Ai:ApiKey"];
        var adresse = configuration["Ai:Endpoint"];

        // Seule l'adresse est obligatoire : un modèle local servi par Ollama écoute sur
        // http://localhost:11434/v1/chat/completions et n'attend aucune clé.
        if (string.IsNullOrWhiteSpace(adresse)) return null;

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
            if (!string.IsNullOrWhiteSpace(cle))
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
        var langue = CultureInfo.CurrentUICulture.Name;

        return $"""
                Write a short sleep summary addressed to the person concerned, three
                sentences at most.

                LANGUAGE RULE, before every other rule: write the whole summary in the
                language whose culture code is "{langue}". Never use another language.

                Here are their scores, ALREADY computed by the application. Rephrase them,
                never recalculate them, and never invent a figure that is not listed here:

                - nights analysed: {data.DaysCount.ToString(c)}
                - average overall score: {data.AvgTotal.ToString("0.#", c)} out of 100
                - duration: {data.AvgDuration.ToString("0.#", c)} out of 40
                - quality: {data.AvgQuality.ToString("0.#", c)} out of 30
                - routine: {data.AvgRoutine.ToString("0.#", c)} out of 30
                - best night: {data.BestTotal.ToString(c)}
                - worst night: {data.WorstTotal.ToString(c)}
                - change over the second half of the period: {data.TrendDelta.ToString("0.#", c)} point(s)

                Neutral and encouraging tone. No medical advice, no diagnosis.
                Answer with the summary only, no title and no list.
                """;
    }
}

// Compose un résumé local si aucune clé API n’est configurée.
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

// Enchaîne le service distant et le repli local : si le modèle ne répond pas, le
// rapport sort quand même avec un résumé composé localement et annoncé comme tel.
public sealed class FallbackAiSummaryService(
    IAiSummaryService distant,
    IAiSummaryService local,
    ILogger<FallbackAiSummaryService> logger) : IAiSummaryService
{
    public async Task<string?> SummarizeAsync(ReportData data, CancellationToken ct = default)
    {
        var texte = await distant.SummarizeAsync(data, ct);
        if (!string.IsNullOrWhiteSpace(texte)) return texte;

        logger.LogInformation("Le modèle n'a rien renvoyé ; repli sur le résumé local.");
        return await local.SummarizeAsync(data, ct);
    }
}
