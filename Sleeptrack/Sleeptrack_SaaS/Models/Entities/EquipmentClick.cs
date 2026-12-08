namespace Sleeptrack_SaaS.Models.Entities;

// EXTENSION (US-76) : un clic sur un lien affilié.
public class EquipmentClick
{
    public int Id { get; set; }
    public int EquipmentId { get; set; }
    public Equipment? Equipment { get; set; }
    public DateTime ClickedAt { get; set; } = DateTime.UtcNow;
}
