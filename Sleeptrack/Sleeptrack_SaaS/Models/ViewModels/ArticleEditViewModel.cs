using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class ArticleEditViewModel
{
    [BindNever]
    public int? Id { get; set; }

    [Required(ErrorMessage = "Admin.Articles.TitleRequired")]
    [StringLength(200, ErrorMessage = "Admin.Content.MaxLength")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Admin.Articles.SlugRequired")]
    [StringLength(160, ErrorMessage = "Admin.Content.MaxLength")]
    [RegularExpression("[a-z0-9]+(-[a-z0-9]+)*", ErrorMessage = "Admin.Articles.InvalidSlug")]
    public string Slug { get; set; } = string.Empty;

    [EnumDataType(typeof(ArticleType), ErrorMessage = "Admin.Articles.InvalidType")]
    public ArticleType Type { get; set; }

    [Required(ErrorMessage = "Admin.Articles.SummaryRequired")]
    [StringLength(500, ErrorMessage = "Admin.Content.MaxLength")]
    public string Summary { get; set; } = string.Empty;

    [Required(ErrorMessage = "Admin.Articles.BodyRequired")]
    public string Body { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Admin.Content.MaxLength")]
    public string? CoverImageUrl { get; set; }

    public Microsoft.AspNetCore.Http.IFormFile? CoverImageFile { get; set; }

    [BindNever]
    public string? CurrentCoverImageUrl { get; set; }

    [BindNever]
    public DateTime? PublishedAt { get; set; }

    [BindNever]
    public string? AuthorEmail { get; set; }

    [BindNever]
    public int ViewsLast30Days { get; set; }

    [BindNever]
    public int UniqueReadersLast30Days { get; set; }

    [StringLength(200, ErrorMessage = "Admin.Content.MaxLength")]
    public string? Tags { get; set; }

    public bool IsPublished { get; set; }
    public bool ConfirmDelete { get; set; }
}
