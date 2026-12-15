using DotTeach.API.Extensions;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/wishlist")]
[Authorize]
public class WishlistController : ControllerBase
{
    private readonly IWishlistService _wishlist;

    public WishlistController(IWishlistService wishlist) => _wishlist = wishlist;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return Ok(await _wishlist.GetAsync(userId.Value, ct));
    }

    [HttpPost("{courseId:int}")]
    public async Task<IActionResult> Add(int courseId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _wishlist.AddAsync(userId.Value, courseId, ct));
    }

    [HttpDelete("{courseId:int}")]
    public async Task<IActionResult> Remove(int courseId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        return this.ToActionResult(await _wishlist.RemoveAsync(userId.Value, courseId, ct));
    }
}