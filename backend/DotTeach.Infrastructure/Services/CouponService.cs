using DotTeach.Application.DTOs.Coupons;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using DotTeach.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class CouponService : ICouponService
{
    private readonly IUnitOfWork _unitOfWork;

    public CouponService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<CouponDto> CreateCouponAsync(
        int userId,
        bool isAdmin,
        CreateCouponDto request,
        CancellationToken ct = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
            throw new BadRequestException("Coupon code is required.");

        var isPercentage = request.DiscountPercentage > 0
            && request.DiscountPercentage <= 100
            && request.DiscountAmount == 0;
        var isFixed = request.DiscountAmount > 0 && request.DiscountPercentage == 0;

        if (!isPercentage && !isFixed)
            throw new BadRequestException(
                "Specify either DiscountPercentage (between 0.01 and 100) or DiscountAmount (> 0), not both.");

        var expiryUtc = request.ExpiryDate.Kind == DateTimeKind.Utc
            ? request.ExpiryDate
            : request.ExpiryDate.ToUniversalTime();

        if (expiryUtc <= DateTime.UtcNow)
            throw new BadRequestException("ExpiryDate must be in the future.");

        if (request.MaxUses <= 0)
            throw new BadRequestException("MaxUses must be greater than 0.");

        var codeExists = await _unitOfWork.Repository<Coupon>()
            .AnyAsync(c => c.Code == code, ct);
        if (codeExists)
            throw new ConflictException($"Coupon code '{code}' already exists.");

        if (!isAdmin)
        {
            if (request.CourseId is null)
                throw new BadRequestException("Instructors must specify a CourseId for their coupon.");

            var course = await _unitOfWork.Repository<Course>()
                .FirstOrDefaultAsync(c => c.CourseID == request.CourseId.Value, ct);
            if (course is null)
                throw new NotFoundException(nameof(Course), request.CourseId.Value);

            if (course.InstructorID != userId)
                throw new ForbiddenException("You can only create coupons for your own courses.");
        }
        else if (request.CourseId.HasValue)
        {
            var courseExists = await _unitOfWork.Repository<Course>()
                .AnyAsync(c => c.CourseID == request.CourseId.Value, ct);
            if (!courseExists)
                throw new NotFoundException(nameof(Course), request.CourseId.Value);
        }

        var coupon = new Coupon
        {
            Code = code,
            DiscountPercentage = request.DiscountPercentage,
            DiscountAmount = request.DiscountAmount,
            ExpiryDate = expiryUtc,
            MaxUses = request.MaxUses,
            UsedCount = 0,
            CourseID = request.CourseId
        };

        await _unitOfWork.Repository<Coupon>().AddAsync(coupon, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return new CouponDto
        {
            CouponId = coupon.CouponID,
            Code = coupon.Code,
            DiscountPercentage = coupon.DiscountPercentage,
            DiscountAmount = coupon.DiscountAmount,
            ExpiryDate = coupon.ExpiryDate,
            MaxUses = coupon.MaxUses,
            UsedCount = coupon.UsedCount,
            CourseId = coupon.CourseID
        };
    }

    public async Task<CouponValidationDto> ValidateCouponAsync(
        string code,
        int courseId,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new BadRequestException("Coupon code is required.");

        var normalizedCode = code.Trim().ToUpperInvariant();

        var course = await _unitOfWork.Repository<Course>()
            .Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CourseID == courseId, ct);
        if (course is null)
            throw new NotFoundException(nameof(Course), courseId);

        if (course.Status != CourseStatus.Approved)
            throw new BadRequestException("Course is not available for purchase.");

        var coupon = await _unitOfWork.Repository<Coupon>()
            .Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Code == normalizedCode, ct);
        if (coupon is null)
            throw new NotFoundException($"Coupon '{normalizedCode}' was not found.");

        if (coupon.ExpiryDate <= DateTime.UtcNow)
            throw new BadRequestException("Coupon has expired.");

        if (coupon.UsedCount >= coupon.MaxUses)
            throw new BadRequestException("Coupon has reached its maximum usage limit.");

        if (coupon.CourseID.HasValue && coupon.CourseID.Value != courseId)
            throw new BadRequestException("This coupon is not valid for the selected course.");

        var discount = coupon.DiscountPercentage > 0
            ? Math.Round(course.Price * (coupon.DiscountPercentage / 100m), 2, MidpointRounding.AwayFromZero)
            : coupon.DiscountAmount;

        discount = Math.Min(discount, course.Price);

        return new CouponValidationDto
        {
            CouponId = coupon.CouponID,
            Code = coupon.Code,
            CourseId = course.CourseID,
            OriginalPrice = course.Price,
            DiscountAmount = discount,
            FinalPrice = course.Price - discount,
            IsValid = true
        };
    }

    public async Task<IReadOnlyList<CouponDto>> GetCouponsAsync(CancellationToken ct = default)
    {
        return await _unitOfWork.Repository<Coupon>()
            .Query()
            .AsNoTracking()
            .OrderByDescending(coupon => coupon.ExpiryDate)
            .Select(coupon => new CouponDto
            {
                CouponId = coupon.CouponID,
                Code = coupon.Code,
                DiscountPercentage = coupon.DiscountPercentage,
                DiscountAmount = coupon.DiscountAmount,
                ExpiryDate = coupon.ExpiryDate,
                MaxUses = coupon.MaxUses,
                UsedCount = coupon.UsedCount,
                CourseId = coupon.CourseID
            })
            .ToListAsync(ct);
    }

    public async Task<CouponDto> UpdateCouponAsync(
        int couponId,
        UpdateCouponDto request,
        CancellationToken ct = default)
    {
        var coupon = await _unitOfWork.Repository<Coupon>().GetByIdAsync(couponId);
        if (coupon is null)
            throw new NotFoundException(nameof(Coupon), couponId);

        var isPercentage = request.DiscountPercentage > 0
            && request.DiscountPercentage <= 100
            && request.DiscountAmount == 0;
        var isFixed = request.DiscountAmount > 0 && request.DiscountPercentage == 0;

        if (!isPercentage && !isFixed)
            throw new BadRequestException(
                "Specify either DiscountPercentage (between 0.01 and 100) or DiscountAmount (> 0), not both.");

        if (request.MaxUses < coupon.UsedCount)
            throw new BadRequestException("MaxUses cannot be lower than UsedCount.");

        if (request.CourseId.HasValue)
        {
            var courseExists = await _unitOfWork.Repository<Course>()
                .AnyAsync(course => course.CourseID == request.CourseId.Value, ct);
            if (!courseExists)
                throw new NotFoundException(nameof(Course), request.CourseId.Value);
        }

        coupon.DiscountPercentage = request.DiscountPercentage;
        coupon.DiscountAmount = request.DiscountAmount;
        coupon.ExpiryDate = request.ExpiryDate.Kind == DateTimeKind.Utc
            ? request.ExpiryDate
            : request.ExpiryDate.ToUniversalTime();
        coupon.MaxUses = request.MaxUses;
        coupon.CourseID = request.CourseId;

        _unitOfWork.Repository<Coupon>().Update(coupon);
        await _unitOfWork.SaveChangesAsync(ct);

        return new CouponDto
        {
            CouponId = coupon.CouponID,
            Code = coupon.Code,
            DiscountPercentage = coupon.DiscountPercentage,
            DiscountAmount = coupon.DiscountAmount,
            ExpiryDate = coupon.ExpiryDate,
            MaxUses = coupon.MaxUses,
            UsedCount = coupon.UsedCount,
            CourseId = coupon.CourseID
        };
    }

    public async Task DeleteCouponAsync(int couponId, CancellationToken ct = default)
    {
        var coupon = await _unitOfWork.Repository<Coupon>().GetByIdAsync(couponId);
        if (coupon is null)
            throw new NotFoundException(nameof(Coupon), couponId);

        var hasOrders = await _unitOfWork.Repository<Order>()
            .AnyAsync(order => order.CouponID == couponId, ct);
        if (coupon.UsedCount > 0 || hasOrders)
            throw new BadRequestException("Coupons that are linked to orders cannot be deleted.");

        _unitOfWork.Repository<Coupon>().Remove(coupon);
        await _unitOfWork.SaveChangesAsync(ct);
    }

}
