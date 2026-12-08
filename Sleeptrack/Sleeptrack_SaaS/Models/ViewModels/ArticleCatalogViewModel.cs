using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class ArticleCatalogViewModel
{
    public string? Search { get; set; }
    public ArticleType? Type { get; set; }
    public string? Tag { get; set; }
    public IReadOnlyList<string> Tags { get; init; } = [];
    public IReadOnlyList<Article> Articles { get; init; } = [];
}
