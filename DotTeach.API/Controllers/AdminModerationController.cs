using System.Security.Claims;
using DotTeach.Application.DTOs.Admin;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin,SuperAdmin")]
public class AdminModerationController : ControllerBase
{
    private readonly IAdminModerationService _service;

    public AdminModerationController(IAdminModerationService service) => _service = service;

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

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(value, out var id) ? id : null;
    }
}