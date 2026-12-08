using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;

[Area("Member"), Authorize(Roles = AppRoles.User)]
public class AssistantController(
    IChatAssistantService assistant,
    IMemberSleepContext contexte,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    private const int MaxQuestion = 500;
    private const int MaxTours = 8;

    private string UserId => User.GetSleeptrackUserId()!;

    [HttpGet("assistant")]
    public IActionResult Index()
    {
        ViewData["Title"] = localizer["Assistant.Title"].Value;
        ViewData["AssistantAvailable"] = assistant.Available;
        return View();
    }

    // L'historique circule avec la requête : rien n'est stocké en base, donc aucune
    // migration et aucune donnée de conversation conservée après la session.
    [HttpPost("assistant/message"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Message(string question, string? history, CancellationToken ct)
    {
        question = (question ?? string.Empty).Trim();

        if (question.Length == 0)
            return Json(new { ok = false, message = localizer["Assistant.EmptyQuestion"].Value });

        if (question.Length > MaxQuestion)
            question = question[..MaxQuestion];

        if (!assistant.Available)
            return Json(new { ok = false, message = localizer["Assistant.Unavailable"].Value });

        var tours = Lire(history);
        var donnees = await contexte.BuildAsync(UserId, ct);
        var reponse = await assistant.AnswerAsync(tours, question, donnees, ct);

        if (string.IsNullOrWhiteSpace(reponse))
            return Json(new { ok = false, message = localizer["Assistant.Error"].Value });

        return Json(new { ok = true, message = reponse });
    }

    private static List<ChatTurn> Lire(string? history)
    {
        if (string.IsNullOrWhiteSpace(history)) return [];

        try
        {
            var brut = JsonSerializer.Deserialize<List<ChatTurn>>(history,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];

            // On ne fait confiance ni au rôle ni à la longueur : les deux viennent du
            // navigateur et serviraient sinon à détourner la consigne du modèle.
            return brut
                .Where(t => t.Role is "user" or "assistant" && !string.IsNullOrWhiteSpace(t.Content))
                .Select(t => new ChatTurn(t.Role,
                    t.Content.Length > MaxQuestion ? t.Content[..MaxQuestion] : t.Content))
                .TakeLast(MaxTours)
                .ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
