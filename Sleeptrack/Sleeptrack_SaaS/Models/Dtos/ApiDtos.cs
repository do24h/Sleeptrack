namespace Sleeptrack_SaaS.Models.Dtos;

public record ApiAntiforgeryToken(string HeaderName, string RequestToken);

// DTO pour SignalR (phase 5) et pour la Web API (phase 6). Les entités ne sortent jamais telles quelles.

/// <summary>Message poussé au tableau de bord quand un score est recalculé.</summary>
public record ScoreUpdateDto(
    DateTime Date,
    decimal TotalScore,
    decimal DurationScore,
    decimal QualityScore,
    decimal RoutineScore,
    decimal? HabitScore);

public record SleepEntryDto(
    int Id,
    DateTime Date,
    DateTime Bedtime,
    DateTime WakeTime,
    int SleepOnsetMinutes,
    int Awakenings,
    int QualityRating,
    int RefreshmentRating,
    string? Notes);

public record SleepEntryCreateDto(
    DateTime Date,
    DateTime Bedtime,
    DateTime WakeTime,
    int SleepOnsetMinutes,
    int Awakenings,
    int QualityRating,
    int RefreshmentRating,
    string? Notes);

public record HabitEntryDto(
    int Id,
    DateTime Date,
    TimeSpan? CaffeineLastTime,
    int AlcoholDrinks,
    int ScreenMinutesBeforeBed,
    int ExerciseMinutes,
    int StressLevel,
    int NapMinutes,
    string? Notes);

public record SleepScoreDto(
    DateTime Date,
    decimal DurationScore,
    decimal QualityScore,
    decimal RoutineScore,
    decimal TotalScore,
    decimal? HabitScore);

public record TrendPointDto(DateTime Date, decimal TotalScore, decimal DurationHours);

public record ReportSummaryDto(int Id, DateTime Start, DateTime End, DateTime CreatedAt, bool HasPdf);

public record CreditBalanceDto(int Balance);

public record ArticleDto(
    int Id,
    string Title,
    string Slug,
    string Type,
    string Summary,
    string? CoverImageUrl,
    IReadOnlyList<string> Tags,
    DateTime? PublishedAt);

public record ArticleDetailsDto(
    int Id,
    string Title,
    string Slug,
    string Type,
    string Summary,
    string Body,
    string? CoverImageUrl,
    IReadOnlyList<string> Tags,
    DateTime? PublishedAt);

public record EquipmentDto(int Id, string Name, string Description, string? ImageUrl, string Category, string AffiliateUrl);
