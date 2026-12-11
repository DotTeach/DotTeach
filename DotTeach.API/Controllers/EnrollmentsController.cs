using DotTeach.API.Extensions;
using DotTeach.Application.Common.Models;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/enrollments")]
[Authorize]
public class EnrollmentsController : ControllerBase
{
    private readonly IProgressService _progress;
    private readonly ICertificateService _certificates;

    public EnrollmentsController(IProgressService progress, ICertificateService certificates)
    {
        _progress = progress;
        _certificates = certificates;
    }

    [HttpGet("my-courses")]
    public async Task<IActionResult> MyCourses(CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return Ok(await _progress.GetMyCoursesAsync(userId.Value, ct));
    }

    [HttpGet("{id:int}/certificate")]
    public async Task<IActionResult> Certificate(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var result = await _certificates.GenerateAsync(id, userId.Value, ct);
        if (result.Status != ResultStatus.Ok)
            return this.ToActionResult(result);

        return File(result.Data!.Content, "application/pdf", result.Data.FileName);
    }
}