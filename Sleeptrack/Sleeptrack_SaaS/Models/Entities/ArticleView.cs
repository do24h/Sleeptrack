namespace Sleeptrack_SaaS.Models.Entities;

/// <summary>EXTENSION: une lecture d'article, sans donnée personnelle.</summary>
public class ArticleView
{
    public int Id { get; set; }
    public int ArticleId { get; set; }
    public Article? Article { get; set; }
    public DateTime ViewedAt { get; set; } = DateTime.UtcNow;
    /// <summary>Empreinte anonyme du visiteur (hachage), pour compter les lecteurs uniques.</summary>
    public string VisitorHash { get; set; } = string.Empty;
}
