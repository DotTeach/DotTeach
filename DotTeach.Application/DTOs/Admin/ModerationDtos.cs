namespace DotTeach.Application.DTOs.Admin;

public class BlockUserRequestDto
{
    public bool IsBlocked { get; set; }
}

public class AuditLogDto
{
    public int AuditLogID { get; set; }
    public int AdminID { get; set; }
    public string AdminName { get; set; } = string.Empty;
    public string AdminEmail { get; set; } = string.Empty;
    public bool AdminIsDeleted { get; set; }
    public string ActionDescription { get; set; } = string.Empty;
    public string TargetEntityType { get; set; } = string.Empty;
    public int TargetEntityId { get; set; }
    public string IPAddress { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}