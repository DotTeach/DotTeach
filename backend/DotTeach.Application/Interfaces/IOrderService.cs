using DotTeach.Application.DTOs.Orders;

namespace DotTeach.Application.Interfaces;

public interface IOrderService
{
    Task<OrderCreatedDto> CreateOrderAsync(int userId, CreateOrderDto request, CancellationToken ct = default);
    Task<IReadOnlyList<OrderHistoryDto>> GetMyOrdersAsync(int userId, CancellationToken ct = default);
    Task<OrderHistoryDto> GetOrderByIdAsync(int userId, int orderId, CancellationToken ct = default);
    Task<PaymentIntentResultDto> CreatePaymentIntentForOrderAsync(int userId, int orderId, CancellationToken ct = default);
}
