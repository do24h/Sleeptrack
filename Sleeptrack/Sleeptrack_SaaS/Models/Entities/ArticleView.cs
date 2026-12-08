namespace Sleeptrack_SaaS.Models.Entities;

// EXTENSION: une lecture d'article, sans donnée personnelle.
public class ArticleView
{
    public int Id { get; set; }
    public int ArticleId { get; set; }
    public Article? Article { get; set; }
    public DateTime ViewedAt { get; set; } = DateTime.UtcNow;
    // Empreinte anonyme du visiteur (hachage), pour compter les lecteurs uniques.
    public string VisitorHash { get; set; } = string.Empty;
}
