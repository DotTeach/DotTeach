using DotTeach.Application.DTOs.Admin;
using DotTeach.Domain.Enums;

namespace DotTeach.Application.Interfaces;

public interface IAdminManagementService
{
    Task<IReadOnlyList<AdminUserListItemDto>> GetUsersAsync(UserRole? role = null, bool? isBlocked = null, string? search = null, CancellationToken ct = default);
    Task<AdminUserDetailsDto> GetUserDetailsAsync(int userId, CancellationToken ct = default);
    Task<AdminDashboardStatsDto> GetDashboardStatsAsync(CancellationToken ct = default);
}
