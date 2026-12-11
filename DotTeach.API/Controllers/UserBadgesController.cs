using DotTeach.API.Extensions;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Student")]
public class UserBadgesController : ControllerBase
{
    private readonly IBadgeService _badges;

    public UserBadgesController(IBadgeService badges) => _badges = badges;

    [HttpGet("my-badges")]
    public async Task<IActionResult> MyBadges(CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return Ok(await _badges.GetMyBadgesAsync(userId.Value, ct));
    }
}