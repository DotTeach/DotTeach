using System.Security.Claims;
using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Courses;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/courses")]
[Authorize(Roles = "Instructor")]
public class CoursesController : ControllerBase
{
    private readonly ICourseBuilderService _courseBuilder;

    public CoursesController(ICourseBuilderService courseBuilder)
    {
        _courseBuilder = courseBuilder;
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<CourseDto>>> CreateCourse(
        [FromBody] CourseCreateDto request,
        CancellationToken ct)
    {
        var instructorId = GetCurrentInstructorId();
        if (instructorId is null)
            return Unauthorized(ApiResponse<CourseDto>.Fail("Unable to identify the authenticated instructor."));

        var course = await _courseBuilder.CreateCourseAsync(instructorId.Value, request, ct);
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<CourseDto>.Ok(course, "Course created successfully."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<CourseDto>>> UpdateCourse(
        int id,
        [FromBody] CourseUpdateDto request,
        CancellationToken ct)
    {
        var instructorId = GetCurrentInstructorId();
        if (instructorId is null)
            return Unauthorized(ApiResponse<CourseDto>.Fail("Unable to identify the authenticated instructor."));

        var course = await _courseBuilder.UpdateCourseAsync(instructorId.Value, id, request, ct);
        return Ok(ApiResponse<CourseDto>.Ok(course, "Course updated successfully."));
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteCourse(int id, CancellationToken ct)
    {
        var instructorId = GetCurrentInstructorId();
        if (instructorId is null)
            return Unauthorized(ApiResponse<object>.Fail("Unable to identify the authenticated instructor."));

        await _courseBuilder.DeleteCourseAsync(instructorId.Value, id, ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Course deleted successfully."));
    }

    [HttpPost("{id:int}/sections")]
    public async Task<ActionResult<ApiResponse<SectionDto>>> AddSection(
        int id,
        [FromBody] SectionCreateDto request,
        CancellationToken ct)
    {
        var instructorId = GetCurrentInstructorId();
        if (instructorId is null)
            return Unauthorized(ApiResponse<SectionDto>.Fail("Unable to identify the authenticated instructor."));

        var section = await _courseBuilder.AddSectionAsync(instructorId.Value, id, request, ct);
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<SectionDto>.Ok(section, "Section created successfully."));
    }

    [HttpPut("/api/sections/{id:int}")]
    public async Task<ActionResult<ApiResponse<SectionDto>>> UpdateSection(
        int id,
        [FromBody] SectionUpdateDto request,
        CancellationToken ct)
    {
        var instructorId = GetCurrentInstructorId();
        if (instructorId is null)
            return Unauthorized(ApiResponse<SectionDto>.Fail("Unable to identify the authenticated instructor."));

        var section = await _courseBuilder.UpdateSectionAsync(instructorId.Value, id, request, ct);
        return Ok(ApiResponse<SectionDto>.Ok(section, "Section updated successfully."));
    }

    [HttpDelete("/api/sections/{id:int}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteSection(int id, CancellationToken ct)
    {
        var instructorId = GetCurrentInstructorId();
        if (instructorId is null)
            return Unauthorized(ApiResponse<object>.Fail("Unable to identify the authenticated instructor."));

        await _courseBuilder.DeleteSectionAsync(instructorId.Value, id, ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Section deleted successfully."));
    }

    [HttpPost("/api/sections/{id:int}/lessons")]
    public async Task<ActionResult<ApiResponse<LessonDto>>> AddLesson(
        int id,
        [FromBody] LessonCreateDto request,
        CancellationToken ct)
    {
        var instructorId = GetCurrentInstructorId();
        if (instructorId is null)
            return Unauthorized(ApiResponse<LessonDto>.Fail("Unable to identify the authenticated instructor."));

        var lesson = await _courseBuilder.AddLessonAsync(instructorId.Value, id, request, ct);
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<LessonDto>.Ok(lesson, "Lesson created successfully."));
    }

    [HttpPut("/api/lessons/{id:int}")]
    public async Task<ActionResult<ApiResponse<LessonDto>>> UpdateLesson(
        int id,
        [FromBody] LessonUpdateDto request,
        CancellationToken ct)
    {
        var instructorId = GetCurrentInstructorId();
        if (instructorId is null)
            return Unauthorized(ApiResponse<LessonDto>.Fail("Unable to identify the authenticated instructor."));

        var lesson = await _courseBuilder.UpdateLessonAsync(instructorId.Value, id, request, ct);
        return Ok(ApiResponse<LessonDto>.Ok(lesson, "Lesson updated successfully."));
    }

    [HttpDelete("/api/lessons/{id:int}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteLesson(int id, CancellationToken ct)
    {
        var instructorId = GetCurrentInstructorId();
        if (instructorId is null)
            return Unauthorized(ApiResponse<object>.Fail("Unable to identify the authenticated instructor."));

        await _courseBuilder.DeleteLessonAsync(instructorId.Value, id, ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Lesson deleted successfully."));
    }

    private int? GetCurrentInstructorId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(value, out var instructorId) ? instructorId : null;
    }
}
