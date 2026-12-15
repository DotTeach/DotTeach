using System.Security.Claims;
using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Users;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserProfileService _profileService;

    public UsersController(IUserProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet("profile")]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> GetProfile(CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(ApiResponse<UserProfileDto>.Fail("Unable to identify the authenticated user."));

        var profile = await _profileService.GetProfileAsync(userId.Value, ct);
        return Ok(ApiResponse<UserProfileDto>.Ok(profile, "Profile retrieved successfully."));
    }

    [HttpPut("profile")]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> UpdateProfile(
        [FromBody] UpdateUserProfileDto request,
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(ApiResponse<UserProfileDto>.Fail("Unable to identify the authenticated user."));

        var profile = await _profileService.UpdateProfileAsync(userId.Value, request, ct);
        return Ok(ApiResponse<UserProfileDto>.Ok(profile, "Profile updated successfully."));
    }

    [HttpPut("change-password")]
    public async Task<ActionResult<ApiResponse<object>>> ChangePassword(
        [FromBody] ChangePasswordDto request,
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(ApiResponse<object>.Fail("Unable to identify the authenticated user."));

        await _profileService.ChangePasswordAsync(userId.Value, request, ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Password changed successfully."));
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(value, out var userId) ? userId : null;
    }
}
