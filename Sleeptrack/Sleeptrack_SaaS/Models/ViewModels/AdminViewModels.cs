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
}

public class UserEditViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    [Required, RegularExpression("Administrator|User")]
    public string Role { get; set; } = "User";

    [Required, StringLength(64)]
    public string Timezone { get; set; } = "America/Toronto";

    [Required, DataType(DataType.Date)]
    public DateTime DateOfBirth { get; set; }

    [Range(4, 12)]
    public decimal TargetSleepHours { get; set; } = 8;

    [StringLength(200)]
    public string? Goal { get; set; }

    public int CreditBalance { get; set; }

    /// <summary>Ajustement manuel (+ ou −) du solde.</summary>
    [Range(-1000, 1000)]
    public int CreditAdjustment { get; set; }

    [StringLength(200)]
    public string? CreditReason { get; set; }

    public List<TransactionItemViewModel> RecentTransactions { get; set; } = new();
}
