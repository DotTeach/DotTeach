using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Admin;
using DotTeach.Application.DTOs.Courses;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin,SuperAdmin")]
public class AdminModerationController : ControllerBase
{
    private readonly IAdminModerationService _service;
    private readonly ICourseWorkflowService _courseWorkflow;
    private readonly IAdminManagementService _management;

    public AdminModerationController(
        IAdminModerationService service,
        ICourseWorkflowService courseWorkflow,
        IAdminManagementService management)
    {
        _service = service;
        _courseWorkflow = courseWorkflow;
        _management = management;
    }

    [HttpGet("courses/pending")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CourseReviewDto>>>> GetPendingCourses(CancellationToken ct)
    {
        var courses = await _courseWorkflow.GetPendingAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<CourseReviewDto>>.Ok(courses, "Pending courses retrieved successfully."));
    }

    [HttpPut("courses/{id:int}/approve")]
    public async Task<ActionResult<ApiResponse<object>>> ApproveCourse(int id, CancellationToken ct)
    {
        var adminId = GetCurrentUserId();
        if (adminId is null)
            return Unauthorized(ApiResponse<object>.Fail("Unable to identify the authenticated administrator."));

        await _courseWorkflow.ApproveAsync(
            adminId.Value, id, HttpContext.Connection.RemoteIpAddress?.ToString(), ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Course approved successfully."));
    }

    [HttpPut("courses/{id:int}/reject")]
    public async Task<ActionResult<ApiResponse<object>>> RejectCourse(
        int id,
        [FromBody] CourseRejectionDto request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RejectionReason))
            return BadRequest(ApiResponse<object>.Fail("A rejection reason is required."));

        var adminId = GetCurrentUserId();
        if (adminId is null)
            return Unauthorized(ApiResponse<object>.Fail("Unable to identify the authenticated administrator."));

        await _courseWorkflow.RejectAsync(
            adminId.Value, id, request.RejectionReason, HttpContext.Connection.RemoteIpAddress?.ToString(), ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Course rejected successfully."));
    }

    [HttpPatch("users/{id:int}/block")]
    public async Task<IActionResult> Block(int id, [FromBody] BlockUserRequestDto request, CancellationToken ct)
    {
        var adminId = GetCurrentUserId();
        if (adminId is null) return Unauthorized();

        var outcome = await _service.SetBlockedAsync(
            adminId.Value, id, request.IsBlocked, HttpContext.Connection.RemoteIpAddress?.ToString(), ct);

        return outcome switch
        {
            BlockUserOutcome.Success => Ok(new { message = request.IsBlocked ? "User blocked." : "User unblocked." }),
            BlockUserOutcome.NoChange => Ok(new { message = "User is already in the requested state." }),
            BlockUserOutcome.NotFound => NotFound(new { message = "User not found." }),
            BlockUserOutcome.CannotBlockSelf => Conflict(new { message = "You cannot block yourself." }),
            BlockUserOutcome.CannotBlockAdmin => StatusCode(StatusCodes.Status403Forbidden, new { message = "Admin accounts cannot be blocked." }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] int? adminId = null, CancellationToken ct = default)
        => Ok(await _service.GetAuditLogsAsync(page, pageSize, adminId, ct));



    [HttpGet("users")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AdminUserListItemDto>>>> GetUsers(
        [FromQuery] UserRole? role = null,
        [FromQuery] bool? isBlocked = null,
        [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        var users = await _management.GetUsersAsync(role, isBlocked, search, ct);
        return Ok(ApiResponse<IReadOnlyList<AdminUserListItemDto>>.Ok(users, "Users retrieved successfully."));
    }

    [HttpGet("users/{id:int}")]
    public async Task<ActionResult<ApiResponse<AdminUserDetailsDto>>> GetUserDetails(int id, CancellationToken ct)
    {
        var user = await _management.GetUserDetailsAsync(id, ct);
        return Ok(ApiResponse<AdminUserDetailsDto>.Ok(user, "User details retrieved successfully."));
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<ApiResponse<AdminDashboardStatsDto>>> GetDashboard(CancellationToken ct)
    {
        var stats = await _management.GetDashboardStatsAsync(ct);
        return Ok(ApiResponse<AdminDashboardStatsDto>.Ok(stats, "Admin dashboard retrieved successfully."));
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(value, out var id) ? id : null;
    }
}