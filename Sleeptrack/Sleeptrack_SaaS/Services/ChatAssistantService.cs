using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Data;

namespace Sleeptrack_SaaS.Services;

// Un tour de conversation. Role vaut "user" ou "assistant".
public sealed record ChatTurn(string Role, string Content);

public interface IChatAssistantService
{
    // Faux quand aucun modèle n'est configuré : la vue affiche alors un message
    // clair au lieu d'un champ de saisie qui ne répondrait jamais.
    bool Available { get; }

    Task<string?> AnswerAsync(IReadOnlyList<ChatTurn> historique, string question,
        string contexte, CancellationToken ct = default);
}

// Construit le contexte envoyé au modèle à partir des données RÉELLES du membre.
// Le modèle ne calcule aucun score : il reçoit ceux que le moteur C# a déjà produits.
public interface IMemberSleepContext
{
    Task<string> BuildAsync(string userId, CancellationToken ct = default);
}

public sealed class MemberSleepContext(AppDbContext db) : IMemberSleepContext
{
    private const int Jours = 14;

    public async Task<string> BuildAsync(string userId, CancellationToken ct = default)
    {
        var c = CultureInfo.InvariantCulture;

        var scores = await db.SleepScores
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.Date)
            .Take(Jours)
            .ToListAsync(ct);

        if (scores.Count == 0)
            return "This person has not recorded any night yet. Invite them to add one.";

        var texte = new StringBuilder();
        texte.AppendLine(CultureInfo.InvariantCulture,
            $"Nights recorded in the period: {scores.Count.ToString(c)}.");
        texte.AppendLine(CultureInfo.InvariantCulture,
            $"Average overall score: {scores.Average(s => (double)s.TotalScore).ToString("0.#", c)} out of 100.");
        texte.AppendLine(CultureInfo.InvariantCulture,
            $"Average duration score: {scores.Average(s => (double)s.DurationScore).ToString("0.#", c)} out of 40.");
        texte.AppendLine(CultureInfo.InvariantCulture,
            $"Average quality score: {scores.Average(s => (double)s.QualityScore).ToString("0.#", c)} out of 30.");
        texte.AppendLine(CultureInfo.InvariantCulture,
            $"Average routine score: {scores.Average(s => (double)s.RoutineScore).ToString("0.#", c)} out of 30.");

        var habitudes = scores.Where(s => s.HabitScore.HasValue).ToList();
        if (habitudes.Count > 0)
            texte.AppendLine(CultureInfo.InvariantCulture,
                $"Average habit score: {habitudes.Average(s => (double)s.HabitScore!.Value).ToString("0.#", c)} out of 100.");

        texte.AppendLine("Night by night, most recent first:");
        foreach (var score in scores)
        {
            texte.AppendLine(string.Format(c,
                "- {0:yyyy-MM-dd}: total {1}, duration {2}, quality {3}, routine {4}",
                score.Date,
                score.TotalScore.ToString("0.#", c),
                score.DurationScore.ToString("0.#", c),
                score.QualityScore.ToString("0.#", c),
                score.RoutineScore.ToString("0.#", c)));
        }

        var derniere = await db.SleepEntries
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.Date)
            .FirstOrDefaultAsync(ct);

        if (derniere is not null)
        {
            texte.AppendLine(string.Format(c,
                "Latest entry: bedtime {0:HH\\:mm}, wake time {1:HH\\:mm}, time to fall asleep {2} min, " +
                "awakenings {3}, self-rated quality {4} out of 10.",
                derniere.Bedtime,
                derniere.WakeTime,
                derniere.SleepOnsetMinutes.ToString(c),
                derniere.Awakenings.ToString(c),
                derniere.QualityRating.ToString(c)));
        }

        return texte.ToString();
    }
}

// Appelle un modèle exposant l'API de complétion de discussion compatible OpenAI.
// Ollama la fournit sur http://localhost:11434/v1/chat/completions, sans clé.
public sealed class HttpChatAssistantService(
    IHttpClientFactory fabrique,
    IConfiguration configuration,
    ILogger<HttpChatAssistantService> logger) : IChatAssistantService
{
    private const int MaxTours = 8;

    public bool Available => !string.IsNullOrWhiteSpace(configuration["Ai:Endpoint"]);

    public async Task<string?> AnswerAsync(IReadOnlyList<ChatTurn> historique, string question,
        string contexte, CancellationToken ct = default)
    {
        var adresse = configuration["Ai:Endpoint"];
        if (string.IsNullOrWhiteSpace(adresse)) return null;

        var messages = new List<object>
        {
            new { role = "system", content = Consigne(contexte) }
        };

        foreach (var tour in historique.TakeLast(MaxTours))
            messages.Add(new { role = tour.Role, content = tour.Content });

        messages.Add(new { role = "user", content = question });

        var corps = new
        {
            model = configuration["Ai:Model"] ?? "llama3.2",
            stream = false,
            max_tokens = 400,
            messages
        };

        try
        {
            using var client = fabrique.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(60);

            using var requete = new HttpRequestMessage(HttpMethod.Post, adresse)
            {
                Content = new StringContent(JsonSerializer.Serialize(corps), Encoding.UTF8, "application/json")
            };

            var cle = configuration["Ai:ApiKey"];
            if (!string.IsNullOrWhiteSpace(cle))
                requete.Headers.TryAddWithoutValidation("Authorization", $"Bearer {cle}");

            using var reponse = await client.SendAsync(requete, ct);
            if (!reponse.IsSuccessStatusCode)
            {
                logger.LogWarning("L'assistant a reçu le code {Code}.", (int)reponse.StatusCode);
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
            logger.LogError(ex, "L'appel à l'assistant a échoué.");
            return null;
        }
    }

    // La consigne est en anglais : un petit modèle local répond dans la langue de son
    // instruction système avant celle de la question. En français, il répondait en
    // français même à une question posée en anglais.
    private static string Consigne(string contexte)
    {
        var langue = CultureInfo.CurrentUICulture.Name;

        return $"""
                You are the Sleeptrack assistant. Sleeptrack is a sleep tracking application.

                LANGUAGE RULE. This rule comes before every other rule: write your whole
                answer in the SAME language the person used in their most recent message.
                If their language is unclear, answer in the language whose culture code is
                "{langue}". Never answer in another language, and never translate yourself.

                Other rules, no exceptions:
                - You never compute a score. The scores below were computed by the
                  application's own engine. You rephrase them, you never recalculate them.
                - Never invent a number or a date that is not listed below. If the data is
                  missing, say that it is missing.
                - You are not a doctor. No diagnosis, no medication, no treatment. Send any
                  health worry to a health professional.
                - Stay on sleep, habits and how to use the application.
                - Three to five sentences at most. Neutral and encouraging tone.

                The person's data, already computed by the application:
                {contexte}
                """;
    }
}

// Utilisé quand aucune adresse de modèle n'est configurée.
public sealed class UnavailableChatAssistantService(IStringLocalizer<SharedResource> localizer)
    : IChatAssistantService
{
    public bool Available => false;

    public Task<string?> AnswerAsync(IReadOnlyList<ChatTurn> historique, string question,
        string contexte, CancellationToken ct = default)
        => Task.FromResult<string?>(localizer["Assistant.Unavailable"].Value);
}
