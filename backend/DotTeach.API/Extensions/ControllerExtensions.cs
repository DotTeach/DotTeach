using System.Security.Claims;
using DotTeach.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Extensions;

public static class ControllerExtensions
{
    public static int? GetUserId(this ClaimsPrincipal user)
    {
        var v = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return int.TryParse(v, out var id) ? id : null;
    }

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole("Admin") || user.IsInRole("SuperAdmin");

    public static IActionResult ToActionResult<T>(this ControllerBase c, ServiceResult<T> r) => r.Status switch
    {
        ResultStatus.Ok => c.Ok(r.Data),
        ResultStatus.Created => c.StatusCode(StatusCodes.Status201Created, r.Data),
        ResultStatus.NoContent => c.NoContent(),
        ResultStatus.BadRequest => c.BadRequest(new { message = r.Message }),
        ResultStatus.Forbidden => c.StatusCode(StatusCodes.Status403Forbidden, new { message = r.Message }),
        ResultStatus.NotFound => c.NotFound(new { message = r.Message }),
        ResultStatus.Conflict => c.Conflict(new { message = r.Message }),
        _ => c.StatusCode(StatusCodes.Status500InternalServerError)
    };
}