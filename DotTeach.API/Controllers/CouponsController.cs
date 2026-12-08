using System.Security.Claims;
using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Coupons;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/coupons")]
public class CouponsController : ControllerBase
{
    private readonly ICouponService _couponService;

    public CouponsController(ICouponService couponService)
    {
        _couponService = couponService;
    }

    [HttpPost]
    [Authorize(Roles = "Admin,SuperAdmin,Instructor")]
    public async Task<ActionResult<ApiResponse<CouponDto>>> CreateCoupon(
        [FromBody] CreateCouponDto request,
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(ApiResponse<CouponDto>.Fail("Unable to identify the authenticated user."));

        var isAdmin = User.IsInRole("Admin") || User.IsInRole("SuperAdmin");
        var coupon = await _couponService.CreateCouponAsync(userId.Value, isAdmin, request, ct);

        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<CouponDto>.Ok(coupon, "Coupon created successfully."));
    }

    [HttpGet("validate")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<CouponValidationDto>>> ValidateCoupon(
        [FromQuery] string code,
        [FromQuery] int courseId,
        CancellationToken ct)
    {
        var result = await _couponService.ValidateCouponAsync(code, courseId, ct);
        return Ok(ApiResponse<CouponValidationDto>.Ok(result, "Coupon is valid."));
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(value, out var id) ? id : null;
    }
}
