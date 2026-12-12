using DotTeach.Application.DTOs.Orders;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using DotTeach.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class OrderService : IOrderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentService _paymentService;

    public OrderService(IUnitOfWork unitOfWork, IPaymentService paymentService)
    {
        _unitOfWork = unitOfWork;
        _paymentService = paymentService;
    }

    public async Task<OrderCreatedDto> CreateOrderAsync(
        int userId,
        CreateOrderDto request,
        CancellationToken ct = default)
    {
        if (request.CourseIds is null || request.CourseIds.Count == 0)
            throw new BadRequestException("At least one course must be selected.");

        var courseIds = request.CourseIds.Distinct().ToList();

        var user = await _unitOfWork.Repository<User>()
            .Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserID == userId, ct);
        if (user is null)
            throw new UnauthorizedException("Authenticated user not found.");

        if (user.UserRole is UserRole.Admin or UserRole.SuperAdmin)
            throw new ForbiddenException("Administrators are not allowed to purchase courses.");

        var courses = await _unitOfWork.Repository<Course>()
            .Query()
            .Include(c => c.Instructor)
            .Where(c => courseIds.Contains(c.CourseID))
            .ToListAsync(ct);

        if (courses.Count != courseIds.Count)
        {
            var foundIds = courses.Select(c => c.CourseID).ToHashSet();
            var missingId = courseIds.First(id => !foundIds.Contains(id));
            throw new NotFoundException(nameof(Course), missingId);
        }

        foreach (var course in courses)
        {
            if (course.Status != CourseStatus.Approved)
                throw new BadRequestException($"Course '{course.Title}' is not available for purchase.");

            if (course.InstructorID == userId)
                throw new BadRequestException("Instructors cannot purchase their own courses.");
        }

        var alreadyEnrolled = await _unitOfWork.Repository<Enrollment>()
            .AnyAsync(e => e.UserID == userId && courseIds.Contains(e.CourseID), ct);
        if (alreadyEnrolled)
            throw new ConflictException("You are already enrolled in one or more of the selected courses.");

        var totalAmount = courses.Sum(c => c.Price);
        Coupon? coupon = null;
        var discountAmount = 0m;

        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var code = request.CouponCode.Trim().ToUpperInvariant();
            coupon = await _unitOfWork.Repository<Coupon>()
                .FirstOrDefaultAsync(c => c.Code == code, ct);

            if (coupon is null)
                throw new NotFoundException($"Coupon '{code}' was not found.");

            if (coupon.ExpiryDate <= DateTime.UtcNow)
                throw new BadRequestException("Coupon has expired.");

            if (coupon.UsedCount >= coupon.MaxUses)
                throw new BadRequestException("Coupon has reached its maximum usage limit.");

            if (coupon.CourseID.HasValue)
            {
                var targetCourse = courses.FirstOrDefault(c => c.CourseID == coupon.CourseID.Value);
                if (targetCourse is null)
                    throw new BadRequestException("This coupon is not valid for any of the selected courses.");

                discountAmount = coupon.DiscountPercentage > 0
                    ? Math.Round(targetCourse.Price * (coupon.DiscountPercentage / 100m), 2, MidpointRounding.AwayFromZero)
                    : coupon.DiscountAmount;

                discountAmount = Math.Min(discountAmount, targetCourse.Price);
            }
            else
            {
                discountAmount = coupon.DiscountPercentage > 0
                    ? Math.Round(totalAmount * (coupon.DiscountPercentage / 100m), 2, MidpointRounding.AwayFromZero)
                    : coupon.DiscountAmount;

                discountAmount = Math.Min(discountAmount, totalAmount);
            }
        }

        var finalAmount = totalAmount - discountAmount;
        if (finalAmount < 0)
            finalAmount = 0m;

        var isFreeOrder = finalAmount == 0m;
        var now = DateTime.UtcNow;

        var order = new Order
        {
            UserID = userId,
            TotalAmount = totalAmount,
            DiscountAmount = discountAmount,
            PaymentStatus = isFreeOrder ? PaymentStatus.Paid : PaymentStatus.Pending,
            CreatedAt = now,
            PaidAt = isFreeOrder ? now : null,
            CouponID = coupon?.CouponID,
            OrderItems = courses.Select(course =>
            {
                var unitPrice = course.Price;
                var sharePct = course.Instructor?.InstructorSharePercentage ?? 70.00m;
                var instructorShare = Math.Round(unitPrice * (sharePct / 100m), 2, MidpointRounding.AwayFromZero);
                var platformFee = unitPrice - instructorShare;

                return new OrderItem
                {
                    CourseID = course.CourseID,
                    UnitPrice = unitPrice,
                    InstructorShare = instructorShare,
                    PlatformFee = platformFee
                };
            }).ToList()
        };

        await _unitOfWork.BeginTransactionAsync(ct);
        string? clientSecret = null;
        try
        {
            await _unitOfWork.Repository<Order>().AddAsync(order, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            if (isFreeOrder)
            {
                if (coupon is not null)
                {
                    coupon.UsedCount += 1;
                    _unitOfWork.Repository<Coupon>().Update(coupon);
                }

                foreach (var item in order.OrderItems)
                {
                    var enrollment = new Enrollment
                    {
                        UserID = userId,
                        CourseID = item.CourseID,
                        OrderItemID = item.OrderItemID,
                        EnrolledAt = now,
                        Status = EnrollmentStatus.Active
                    };

                    await _unitOfWork.Repository<Enrollment>().AddAsync(enrollment, ct);
                }
            }
            else
            {
                var (paymentIntentId, secret) = await _paymentService.CreatePaymentIntentAsync(
                    finalAmount, order.OrderID, userId, ct);

                order.StripePaymentIntentId = paymentIntentId;
                _unitOfWork.Repository<Order>().Update(order);
                clientSecret = secret;
            }

            await _unitOfWork.CommitTransactionAsync(ct);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            throw;
        }

        var courseTitleById = courses.ToDictionary(c => c.CourseID, c => c.Title);

        return new OrderCreatedDto
        {
            OrderId = order.OrderID,
            TotalAmount = order.TotalAmount,
            DiscountAmount = order.DiscountAmount,
            FinalAmount = finalAmount,
            PaymentStatus = order.PaymentStatus.ToString(),
            StripePaymentIntentId = order.StripePaymentIntentId ?? string.Empty,
            ClientSecret = clientSecret ?? string.Empty,
            Items = order.OrderItems.Select(item => new OrderItemDto
            {
                OrderItemId = item.OrderItemID,
                CourseId = item.CourseID,
                CourseTitle = courseTitleById.GetValueOrDefault(item.CourseID, string.Empty),
                UnitPrice = item.UnitPrice,
                InstructorShare = item.InstructorShare,
                PlatformFee = item.PlatformFee
            }).ToList()
        };
    }

    public async Task<IReadOnlyList<OrderHistoryDto>> GetMyOrdersAsync(
        int userId,
        CancellationToken ct = default)
    {
        return await _unitOfWork.Repository<Order>()
            .Query()
            .AsNoTracking()
            .Where(o => o.UserID == userId)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderHistoryDto
            {
                OrderId = o.OrderID,
                TotalAmount = o.TotalAmount,
                DiscountAmount = o.DiscountAmount,
                FinalAmount = o.FinalAmount,
                PaymentStatus = o.PaymentStatus.ToString(),
                CouponCode = o.Coupon != null ? o.Coupon.Code : null,
                CreatedAt = o.CreatedAt,
                PaidAt = o.PaidAt,
                Items = o.OrderItems.Select(item => new OrderItemDto
                {
                    OrderItemId = item.OrderItemID,
                    CourseId = item.CourseID,
                    CourseTitle = item.Course.Title,
                    UnitPrice = item.UnitPrice,
                    InstructorShare = item.InstructorShare,
                    PlatformFee = item.PlatformFee
                }).ToList()
            })
            .ToListAsync(ct);
    }

    public async Task<OrderHistoryDto> GetOrderByIdAsync(
        int userId,
        int orderId,
        CancellationToken ct = default)
    {
        var order = await _unitOfWork.Repository<Order>()
            .Query()
            .AsNoTracking()
            .Include(o => o.Coupon)
            .Include(o => o.OrderItems)
            .ThenInclude(item => item.Course)
            .FirstOrDefaultAsync(o => o.OrderID == orderId && o.UserID == userId, ct)
            ?? throw new NotFoundException(nameof(Order), orderId);

        return new OrderHistoryDto
        {
            OrderId = order.OrderID,
            TotalAmount = order.TotalAmount,
            DiscountAmount = order.DiscountAmount,
            FinalAmount = order.FinalAmount,
            PaymentStatus = order.PaymentStatus.ToString(),
            CouponCode = order.Coupon?.Code,
            CreatedAt = order.CreatedAt,
            PaidAt = order.PaidAt,
            Items = order.OrderItems.Select(item => new OrderItemDto
            {
                OrderItemId = item.OrderItemID,
                CourseId = item.CourseID,
                CourseTitle = item.Course.Title,
                UnitPrice = item.UnitPrice,
                InstructorShare = item.InstructorShare,
                PlatformFee = item.PlatformFee
            }).ToList()
        };
    }

    public async Task<PaymentIntentResultDto> CreatePaymentIntentForOrderAsync(
        int userId,
        int orderId,
        CancellationToken ct = default)
    {
        var order = await _unitOfWork.Repository<Order>()
            .Query()
            .FirstOrDefaultAsync(o => o.OrderID == orderId && o.UserID == userId, ct)
            ?? throw new NotFoundException(nameof(Order), orderId);

        if (order.PaymentStatus == PaymentStatus.Paid)
            throw new ConflictException("This order has already been paid.");

        var (paymentIntentId, clientSecret) = await _paymentService.CreatePaymentIntentAsync(
            order.FinalAmount, order.OrderID, userId, ct);

        order.StripePaymentIntentId = paymentIntentId;
        _unitOfWork.Repository<Order>().Update(order);
        await _unitOfWork.SaveChangesAsync(ct);

        return new PaymentIntentResultDto
        {
            OrderId = order.OrderID,
            Amount = order.FinalAmount,
            StripePaymentIntentId = paymentIntentId,
            ClientSecret = clientSecret
        };
    }
}
