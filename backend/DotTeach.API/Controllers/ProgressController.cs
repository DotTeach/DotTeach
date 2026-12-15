using DotTeach.API.Extensions;
using DotTeach.Application.DTOs.Learning;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = "Student,Instructor")]
public class ProgressController : ControllerBase
{
    private readonly IProgressService _progress;

    public ProgressController(IProgressService progress) => _progress = progress;

    [HttpPut("lessons/{id:int}/progress")]
    public async Task<IActionResult> UpdateProgress(int id, [FromBody] UpdateProgressRequestDto request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _progress.UpdateProgressAsync(userId.Value, id, request, ct));
    }
}