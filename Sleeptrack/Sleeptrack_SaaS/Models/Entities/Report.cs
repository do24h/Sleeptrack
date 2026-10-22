namespace Sleeptrack_SaaS.Models.Entities
{
    public class Report
    {
        public int Id { get; set; }
        public string UserId { get; set; } = "";
        //public ApplicationUser User { get; set; } = null!;
        public DateOnly DateRangeStart { get; set; }
        public DateOnly DateRangeEnd { get; set; }
        public string ScoresJson { get; set; } = "{}";
        public string RecommendationsJson { get; set; } = "[]";
        public string? PdfPath { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
