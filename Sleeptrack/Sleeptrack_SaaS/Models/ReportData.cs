using System.Text.Json;

namespace Sleeptrack_SaaS.Models { 

public record ScorePoint(DateOnly Date, int Total, int Duration, int Quality, int Routine, int Habit);

// Contenu sérialisé dans Report.ScoresJson.
public class ReportData
{
    public int DaysCount { get; set; }
    public double AvgTotal { get; set; }
    public double AvgDuration { get; set; }
    public double AvgQuality { get; set; }
    public double AvgRoutine { get; set; }
    public double AvgHabit { get; set; }
    public int BestTotal { get; set; }
    public DateOnly BestDate { get; set; }
    public int WorstTotal { get; set; }
    public DateOnly WorstDate { get; set; }
    public double TrendDelta { get; set; }
    public List<ScorePoint> Points { get; set; } = new();

    // Résumé narratif facultatif, stocké avec les données du rapport.
    public string? AiSummary { get; set; }

    // Langue du texte fourni par le service externe. Les résumés locaux sont recréés à la lecture.
    public string? AiSummaryLanguage { get; set; }
}

public static class ReportJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    public static ReportData ReadData(string json) =>
        JsonSerializer.Deserialize<ReportData>(json, Options) ?? new ReportData();

    public static List<string> ReadRecommendations(string json) =>
        JsonSerializer.Deserialize<List<string>>(json, Options) ?? new List<string>();
}
}
