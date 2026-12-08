namespace Sleeptrack_SaaS.Models.Entities;

public class Message
{
    public int Id { get; set; }

    public string MemberUserId { get; set; } = string.Empty;
    public ApplicationUser? MemberUser { get; set; }

    public string AuthorUserId { get; set; } = string.Empty;

    public bool FromAdmin { get; set; }

    public string Body { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ReadAt { get; set; }
}
