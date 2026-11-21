namespace Sleeptrack_SaaS.Models.Entities;

public class Article
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public ArticleType Type { get; set; } = ArticleType.Article;
    public string Summary { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? CoverImageUrl { get; set; }
    /// <summary>Étiquettes séparées par des virgules (ex. "sommeil,routine").</summary>
    public string? Tags { get; set; }
    /// <summary>Null = brouillon.</summary>
    public DateTime? PublishedAt { get; set; }
    public string? AuthorUserId { get; set; }
    public ApplicationUser? Author { get; set; }
}
