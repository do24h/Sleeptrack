namespace Sleeptrack_SaaS.Models.Entities;

public class Report
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public DateTime DateRangeStart { get; set; }
    public DateTime DateRangeEnd { get; set; }
    public string ScoresJson { get; set; } = "{}";
    // Recommandations (et résumé IA) en JSON.
    public string RecommendationsJson { get; set; } = "[]";
    public string? PdfPath { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
