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



    [HttpGet]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CouponDto>>>> GetCoupons(CancellationToken ct)
    {
        var coupons = await _couponService.GetCouponsAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<CouponDto>>.Ok(coupons, "Coupons retrieved successfully."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<ApiResponse<CouponDto>>> UpdateCoupon(
        int id,
        [FromBody] UpdateCouponDto request,
        CancellationToken ct)
    {
        var coupon = await _couponService.UpdateCouponAsync(id, request, ct);
        return Ok(ApiResponse<CouponDto>.Ok(coupon, "Coupon updated successfully."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteCoupon(int id, CancellationToken ct)
    {
        await _couponService.DeleteCouponAsync(id, ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Coupon deleted successfully."));
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(value, out var id) ? id : null;
    }
}
