using DotTeach.API.Extensions;
using DotTeach.Application.DTOs.Engagement;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/courses/{courseId:int}/reviews")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviews;

    public ReviewsController(IReviewService reviews) => _reviews = reviews;

    [HttpPost]
    [Authorize(Roles = "Student,Instructor")]
    public async Task<IActionResult> Create(int courseId, [FromBody] CreateReviewRequestDto request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _reviews.UpsertReviewAsync(userId.Value, courseId, request, ct));
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Get(int courseId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
        => this.ToActionResult(await _reviews.GetReviewsAsync(courseId, page, pageSize, ct));
}