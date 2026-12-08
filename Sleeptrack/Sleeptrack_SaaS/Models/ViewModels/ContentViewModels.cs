using System.ComponentModel.DataAnnotations;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models.ViewModels;

// ----- Articles (public)
public class ArticleListItemViewModel
{
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public string? CoverImageUrl { get; set; }
    public DateTime? PublishedAt { get; set; }
}

public class ArticleListViewModel
{
    public List<ArticleListItemViewModel> Items { get; set; } = new();
    public string? Search { get; set; }
    public string? Tag { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}

public class ArticleDetailsViewModel
{
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? CoverImageUrl { get; set; }
    public List<string> Tags { get; set; } = new();
    public DateTime? PublishedAt { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public int ReadingMinutes { get; set; }
    public List<ArticleListItemViewModel> Related { get; set; } = new();
}

// ----- Équipement (public)
public class EquipmentCardViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string Category { get; set; } = string.Empty;
    public string AffiliateUrl { get; set; } = string.Empty;
}

public class EquipmentListViewModel
{
    public List<EquipmentCardViewModel> Items { get; set; } = new();
    public List<string> Categories { get; set; } = new();
    public string? SelectedCategory { get; set; }
}

// ----- Formulaires admin
public class ArticleFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(160), RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$", ErrorMessage = "Lettres minuscules, chiffres et tirets seulement.")]
    public string Slug { get; set; } = string.Empty;

    public ArticleType Type { get; set; } = ArticleType.Article;

    [Required, StringLength(500)]
    public string Summary { get; set; } = string.Empty;

    [Required]
    public string Body { get; set; } = string.Empty;

    [Url, StringLength(500)]
    public string? CoverImageUrl { get; set; }

    [StringLength(200)]
    public string? Tags { get; set; }

    [DataType(DataType.Date)]
    public DateTime? PublishedAt { get; set; }

    public bool IsPublished { get; set; }
}

public class EquipmentFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Url, StringLength(500)]
    public string? ImageUrl { get; set; }

    [Required, Url, StringLength(1000)]
    public string AffiliateUrl { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Category { get; set; } = string.Empty;

    [Range(0, 9999)]
    public int DisplayOrder { get; set; }
}
