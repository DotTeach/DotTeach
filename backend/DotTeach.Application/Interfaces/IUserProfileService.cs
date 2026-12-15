using DotTeach.Application.DTOs.Users;

namespace DotTeach.Application.Interfaces;

public interface IUserProfileService
{
    Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken ct = default);
    Task<UserProfileDto> UpdateProfileAsync(int userId, UpdateUserProfileDto request, CancellationToken ct = default);
    Task ChangePasswordAsync(int userId, ChangePasswordDto request, CancellationToken ct = default);
}
