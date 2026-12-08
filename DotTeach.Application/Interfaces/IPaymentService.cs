namespace DotTeach.Application.Interfaces;

public interface IPaymentService
{
    Task<(string PaymentIntentId, string ClientSecret)> CreatePaymentIntentAsync(
        decimal amount,
        int orderId,
        int userId,
        CancellationToken ct = default);

    Task HandleWebhookAsync(string jsonPayload, string stripeSignature, CancellationToken ct = default);
}
