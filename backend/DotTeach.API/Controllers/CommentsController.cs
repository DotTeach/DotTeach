using DotTeach.API.Extensions;
using DotTeach.Application.DTOs.Engagement;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class CommentsController : ControllerBase
{
    private readonly ILessonCommentService _comments;

    public CommentsController(ILessonCommentService comments) => _comments = comments;

    [HttpPost("lessons/{lessonId:int}/comments")]
    public async Task<IActionResult> Add(int lessonId, [FromBody] CreateCommentRequestDto request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _comments.AddCommentAsync(userId.Value, User.IsAdmin(), lessonId, request, ct));
    }

    [HttpGet("lessons/{lessonId:int}/comments")]
    public async Task<IActionResult> Get(int lessonId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _comments.GetCommentsAsync(userId.Value, User.IsAdmin(), lessonId, ct));
    }

    [HttpPatch("comments/{id:int}/resolve")]
    [Authorize(Roles = "Instructor,Admin,SuperAdmin")]
    public async Task<IActionResult> Resolve(int id, [FromQuery] bool resolved = true, CancellationToken ct = default)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _comments.SetResolvedAsync(userId.Value, User.IsAdmin(), id, resolved, ct));
    }
}