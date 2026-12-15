using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Admin;

namespace DotTeach.Application.Interfaces;

public enum BlockUserOutcome
{
    Success,
    NoChange,
    NotFound,
    CannotBlockSelf,
    CannotBlockAdmin
}

public interface IAdminModerationService
{
    Task<BlockUserOutcome> SetBlockedAsync(int adminId, int targetUserId, bool isBlocked, string? ipAddress, CancellationToken ct = default);
    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(int page, int pageSize, int? adminId, CancellationToken ct = default);
}