using System.ComponentModel.DataAnnotations;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class AdminStatViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Subtext { get; set; }
}

public class TopArticleViewModel
{
    public string Title { get; set; } = string.Empty;
    public int Views { get; set; }
    public int UniqueReaders { get; set; }
}

public class TopEquipmentViewModel
{
    public string Name { get; set; } = string.Empty;
    public int Clicks { get; set; }
}

public class ActivityItemViewModel
{
    public string Text { get; set; } = string.Empty;
    public DateTime At { get; set; }
}

public class AdminDashboardViewModel
{
    public int Users { get; set; }
    public int UsersThisWeek { get; set; }
    public int NightsLast30Days { get; set; }
    public int Reports { get; set; }
    public int ReportsThisMonth { get; set; }
    public int CreditsSpent { get; set; }
    public int CreditsInCirculation { get; set; }
    public decimal Revenue30Days { get; set; }
    public int Purchases30Days { get; set; }
    public List<int> SignupsPerDay { get; set; } = new();
    public List<int> ReportsPerWeek { get; set; } = new();
    public List<TopArticleViewModel> TopArticles { get; set; } = new();
    public List<TopEquipmentViewModel> TopEquipment { get; set; } = new();
    public List<ActivityItemViewModel> RecentActivity { get; set; } = new();
}

public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int CreditBalance { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsLocked { get; set; }
}

public class UserListViewModel
{
    public string? Search { get; init; }
    public string Filter { get; init; } = "all";
    public IReadOnlyList<UserListItemViewModel> Users { get; init; } = [];
}

public class AdminUserCreateViewModel
{
    [Required(ErrorMessage = "Validation.EmailRequired"), EmailAddress(ErrorMessage = "Validation.EmailInvalid")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Validation.PasswordRequired"), DataType(DataType.Password), MinLength(8, ErrorMessage = "Validation.PasswordMinLength")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Validation.ConfirmPasswordRequired"), DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Register.PasswordMismatch")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Admin.Users.InvalidRole")]
    public string Role { get; set; } = AppRoles.User;
}

public class UserEditViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Timezone { get; set; } = string.Empty;
    public decimal TargetSleepHours { get; set; }
    public string? Goal { get; set; }
    public DateTime CreatedAt { get; set; }

    public string Role { get; set; } = AppRoles.User;
    public int CreditBalance { get; set; }
    public bool IsLocked { get; set; }
    public bool CanManage { get; set; }
    public bool ConfirmDelete { get; set; }
    public DateTime? DeletionScheduledAtUtc { get; set; }
    public int DeletionDaysRemaining { get; set; }
}
