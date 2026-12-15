namespace DotTeach.Domain.Entities;

public class Badge
{
    public short BadgeID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IconUrl { get; set; } = string.Empty;
    public string CriteriaType { get; set; } = string.Empty;

    public ICollection<UserBadge> UserBadges { get; set; } = new List<UserBadge>();
}

public class UserBadge
{
    public int UserID { get; set; }
    public short BadgeID { get; set; }
    public DateTime AwardedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public Badge Badge { get; set; } = null!;
}

public class AuditLog
{
    public int AuditLogID { get; set; }
    public int UserID { get; set; }
    public string ActionDescription { get; set; } = string.Empty;
    public string TargetEntityType { get; set; } = string.Empty;
    public int TargetEntityId { get; set; }
    public string IPAddress { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Admin Admin { get; set; } = null!;
}