using System.Security.Claims;
using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Instructor;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/instructor")]
[Authorize(Roles = "Instructor")]
public class InstructorDashboardController : ControllerBase
{
    private readonly IInstructorDashboardService _dashboard;

    public InstructorDashboardController(IInstructorDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    [HttpGet("my-courses")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InstructorCourseSummaryDto>>>> GetMyCourses(CancellationToken ct)
    {
        var instructorId = GetCurrentUserId();
        if (instructorId is null)
            return Unauthorized(ApiResponse<IReadOnlyList<InstructorCourseSummaryDto>>.Fail("Unable to identify the authenticated instructor."));

        var courses = await _dashboard.GetMyCoursesAsync(instructorId.Value, ct);
        return Ok(ApiResponse<IReadOnlyList<InstructorCourseSummaryDto>>.Ok(courses, "Instructor courses retrieved successfully."));
    }

    [HttpGet("my-students")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InstructorEnrollmentDto>>>> GetMyStudents(CancellationToken ct)
    {
        var instructorId = GetCurrentUserId();
        if (instructorId is null)
            return Unauthorized(ApiResponse<IReadOnlyList<InstructorEnrollmentDto>>.Fail("Unable to identify the authenticated instructor."));

        var enrollments = await _dashboard.GetMyEnrollmentsAsync(instructorId.Value, ct);
        return Ok(ApiResponse<IReadOnlyList<InstructorEnrollmentDto>>.Ok(enrollments, "Instructor enrollments retrieved successfully."));
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<ApiResponse<InstructorDashboardStatsDto>>> GetDashboard(CancellationToken ct)
    {
        var instructorId = GetCurrentUserId();
        if (instructorId is null)
            return Unauthorized(ApiResponse<InstructorDashboardStatsDto>.Fail("Unable to identify the authenticated instructor."));

        var stats = await _dashboard.GetStatsAsync(instructorId.Value, ct);
        return Ok(ApiResponse<InstructorDashboardStatsDto>.Ok(stats, "Instructor dashboard retrieved successfully."));
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(value, out var userId) ? userId : null;
    }
}
