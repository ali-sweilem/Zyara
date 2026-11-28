using Zyara.Domain.Enums;

namespace Zyara.Domain.Entities
{
    /// <summary>A banned provider's excuse, sent to the admin who can lift the ban early.</summary>
    public class BanAppeal
    {
        public int Id { get; set; }
        public int ProviderId { get; set; }
        public Provider? Provider { get; set; }
        public string Message { get; set; } = string.Empty;
        public AppealStatus Status { get; set; } = AppealStatus.Pending;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReviewedAt { get; set; }
        public int? ReviewedByAdminId { get; set; }
        public string? AdminNote { get; set; }
    }
}
