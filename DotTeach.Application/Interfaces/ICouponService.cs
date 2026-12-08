using DotTeach.Application.DTOs.Coupons;

namespace DotTeach.Application.Interfaces;

public interface ICouponService
{
    Task<CouponDto> CreateCouponAsync(int userId, bool isAdmin, CreateCouponDto request, CancellationToken ct = default);
    Task<CouponValidationDto> ValidateCouponAsync(string code, int courseId, CancellationToken ct = default);
}
