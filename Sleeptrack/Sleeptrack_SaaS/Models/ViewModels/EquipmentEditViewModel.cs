using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class EquipmentEditViewModel
{
    [BindNever]
    public int? Id { get; set; }

    [Required(ErrorMessage = "Admin.Content.Required")]
    [StringLength(150, ErrorMessage = "Admin.Content.MaxLength")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Admin.Content.Required")]
    [StringLength(1000, ErrorMessage = "Admin.Content.MaxLength")]
    public string Description { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Admin.Content.MaxLength")]
    [Url(ErrorMessage = "Admin.Content.InvalidUrl")]
    [RegularExpression("[Hh][Tt][Tt][Pp][Ss]?://[^\\s]+", ErrorMessage = "Admin.Content.InvalidUrl")]
    public string? ImageUrl { get; set; }

    public Microsoft.AspNetCore.Http.IFormFile? ImageFile { get; set; }

    [BindNever]
    public string? CurrentImageUrl { get; set; }

    [Required(ErrorMessage = "Admin.Content.Required")]
    [StringLength(1000, ErrorMessage = "Admin.Content.MaxLength")]
    [Url(ErrorMessage = "Admin.Content.InvalidUrl")]
    [RegularExpression("[Hh][Tt][Tt][Pp][Ss]?://[^\\s]+", ErrorMessage = "Admin.Content.InvalidUrl")]
    public string AffiliateUrl { get; set; } = string.Empty;

    [Required(ErrorMessage = "Admin.Content.Required")]
    [StringLength(60, ErrorMessage = "Admin.Content.MaxLength")]
    public string Category { get; set; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "Admin.Equipment.InvalidOrder")]
    public int DisplayOrder { get; set; }

    public bool ConfirmDelete { get; set; }
}
