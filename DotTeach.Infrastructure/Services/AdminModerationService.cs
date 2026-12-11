using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Admin;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class AdminModerationService : IAdminModerationService
{
    private readonly IUnitOfWork _uow;

    public AdminModerationService(IUnitOfWork uow) => _uow = uow;

    public async Task<BlockUserOutcome> SetBlockedAsync(int adminId, int targetUserId, bool isBlocked, string? ipAddress, CancellationToken ct = default)
    {
        if (adminId == targetUserId)
            return BlockUserOutcome.CannotBlockSelf;

        var target = await _uow.Repository<User>().FirstOrDefaultAsync(u => u.UserID == targetUserId, ct);
        if (target is null)
            return BlockUserOutcome.NotFound;

        if (target.UserRole is UserRole.Admin or UserRole.SuperAdmin)
            return BlockUserOutcome.CannotBlockAdmin;

        if (target.IsBlocked == isBlocked)
            return BlockUserOutcome.NoChange;

        target.IsBlocked = isBlocked;
        _uow.Repository<User>().Update(target);

        await _uow.Repository<AuditLog>().AddAsync(new AuditLog
        {
            UserID = adminId,
            ActionDescription = isBlocked ? $"Blocked user #{target.UserID}" : $"Unblocked user #{target.UserID}",
            TargetEntityType = nameof(User),
            TargetEntityId = target.UserID,
            IPAddress = string.IsNullOrWhiteSpace(ipAddress) ? "unknown" : ipAddress
        }, ct);

        await _uow.SaveChangesAsync(ct);
        return BlockUserOutcome.Success;
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(int page, int pageSize, int? adminId, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _uow.Repository<AuditLog>().Query().IgnoreQueryFilters().AsNoTracking();
        if (adminId.HasValue)
            query = query.Where(a => a.UserID == adminId.Value);

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.AuditLogID)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogDto
            {
                AuditLogID = a.AuditLogID,
                AdminID = a.UserID,
                AdminName = a.Admin.FullName,
                AdminEmail = a.Admin.Email,
                AdminIsDeleted = a.Admin.IsSoftDeleted,
                ActionDescription = a.ActionDescription,
                TargetEntityType = a.TargetEntityType,
                TargetEntityId = a.TargetEntityId,
                IPAddress = a.IPAddress,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(ct);

        return new PagedResult<AuditLogDto> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }
}