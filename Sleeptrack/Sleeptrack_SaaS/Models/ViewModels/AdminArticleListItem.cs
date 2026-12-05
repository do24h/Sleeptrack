using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models.ViewModels;

public sealed record AdminArticleListItem(int Id, string Title, ArticleType Type,
    DateTime? PublishedAt, int Reads, int UniqueReaders);
