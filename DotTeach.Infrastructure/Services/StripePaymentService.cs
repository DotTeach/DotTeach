using DotTeach.Application.Common.Models;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using DotTeach.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Stripe;

namespace DotTeach.Infrastructure.Services;

public class StripePaymentService : IPaymentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly StripeSettings _stripeSettings;
    private readonly ILogger<StripePaymentService> _logger;

    public StripePaymentService(
        IUnitOfWork unitOfWork,
        StripeSettings stripeSettings,
        ILogger<StripePaymentService> logger)
    {
        _unitOfWork = unitOfWork;
        _stripeSettings = stripeSettings;
        _logger = logger;
    }

    public async Task<(string PaymentIntentId, string ClientSecret)> CreatePaymentIntentAsync(
        decimal amount,
        int orderId,
        int userId,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_stripeSettings.SecretKey))
            throw new InvalidOperationException("Stripe SecretKey is not configured.");

        var client = new StripeClient(_stripeSettings.SecretKey);
        var service = new PaymentIntentService(client);

        var options = new PaymentIntentCreateOptions
        {
            Amount = (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero),
            Currency = string.IsNullOrWhiteSpace(_stripeSettings.Currency)
                ? "usd"
                : _stripeSettings.Currency.Trim().ToLowerInvariant(),
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
            {
                Enabled = true
            },
            Metadata = new Dictionary<string, string>
            {
                ["orderId"] = orderId.ToString(),
                ["userId"] = userId.ToString()
            }
        };

        var paymentIntent = await service.CreateAsync(options, cancellationToken: ct);
        return (paymentIntent.Id, paymentIntent.ClientSecret);
    }

    public async Task HandleWebhookAsync(
        string jsonPayload,
        string stripeSignature,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_stripeSettings.WebhookSecret))
            throw new InvalidOperationException("Stripe WebhookSecret is not configured.");

        if (string.IsNullOrWhiteSpace(stripeSignature))
            throw new BadRequestException("Missing Stripe-Signature header.");

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(
                jsonPayload,
                stripeSignature,
                _stripeSettings.WebhookSecret,
                throwOnApiVersionMismatch: false);
        }
        catch (StripeException ex)
        {
            _logger.LogWarning(ex, "Stripe webhook signature verification failed.");
            throw new BadRequestException("Invalid Stripe webhook signature.");
        }

        if (stripeEvent.Type == EventTypes.PaymentIntentSucceeded)
        {
            if (stripeEvent.Data.Object is not PaymentIntent paymentIntent)
                return;

            await HandlePaymentSucceededAsync(paymentIntent.Id, ct);
        }
        else if (stripeEvent.Type == EventTypes.PaymentIntentPaymentFailed)
        {
            if (stripeEvent.Data.Object is not PaymentIntent paymentIntent)
                return;

            await HandlePaymentFailedAsync(paymentIntent.Id, ct);
        }
    }

    private async Task HandlePaymentSucceededAsync(string paymentIntentId, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var order = await _unitOfWork.Repository<Order>()
                .Query()
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.StripePaymentIntentId == paymentIntentId, ct);

            if (order is null)
            {
                _logger.LogWarning("Order not found for PaymentIntent {PaymentIntentId}.", paymentIntentId);
                await _unitOfWork.RollbackTransactionAsync(ct);
                return;
            }

            // Ignore duplicate webhook events if already marked Paid
            if (order.PaymentStatus == PaymentStatus.Paid)
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                return;
            }

            var now = DateTime.UtcNow;
            order.PaymentStatus = PaymentStatus.Paid;
            order.PaidAt = now;
            _unitOfWork.Repository<Order>().Update(order);

            if (order.CouponID.HasValue)
            {
                var coupon = await _unitOfWork.Repository<DotTeach.Domain.Entities.Coupon>()
                    .FirstOrDefaultAsync(c => c.CouponID == order.CouponID.Value, ct);

                if (coupon is not null && coupon.UsedCount < coupon.MaxUses)
                {
                    coupon.UsedCount += 1;
                    _unitOfWork.Repository<DotTeach.Domain.Entities.Coupon>().Update(coupon);
                }
            }

            foreach (var item in order.OrderItems)
            {
                var alreadyEnrolled = await _unitOfWork.Repository<Enrollment>()
                    .AnyAsync(e => e.UserID == order.UserID && e.CourseID == item.CourseID, ct);

                if (!alreadyEnrolled)
                {
                    var enrollment = new Enrollment
                    {
                        UserID = order.UserID,
                        CourseID = item.CourseID,
                        OrderItemID = item.OrderItemID,
                        EnrolledAt = now,
                        Status = EnrollmentStatus.Active
                    };

                    await _unitOfWork.Repository<Enrollment>().AddAsync(enrollment, ct);
                }
            }

            await _unitOfWork.CommitTransactionAsync(ct);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            throw;
        }
    }

    private async Task HandlePaymentFailedAsync(string paymentIntentId, CancellationToken ct)
    {
        var order = await _unitOfWork.Repository<Order>()
            .FirstOrDefaultAsync(o => o.StripePaymentIntentId == paymentIntentId, ct);

        if (order is not null && order.PaymentStatus == PaymentStatus.Pending)
        {
            order.PaymentStatus = PaymentStatus.Failed;
            _unitOfWork.Repository<Order>().Update(order);
            await _unitOfWork.SaveChangesAsync(ct);
        }
    }
}
