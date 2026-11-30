using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class EquipmentCatalogViewModel
{
    public string? Category { get; init; }
    public IReadOnlyList<string> Categories { get; init; } = [];
    public IReadOnlyList<Equipment> Items { get; init; } = [];
}
