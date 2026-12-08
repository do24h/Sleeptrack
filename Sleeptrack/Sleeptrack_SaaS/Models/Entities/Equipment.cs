namespace Sleeptrack_SaaS.Models.Entities;

public class Equipment
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string AffiliateUrl { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }

    public Uri? GetAffiliateUri() =>
        Uri.TryCreate(AffiliateUrl, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http"
            ? uri
            : null;
}
