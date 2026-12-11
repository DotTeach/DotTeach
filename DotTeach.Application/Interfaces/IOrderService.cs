using DotTeach.Application.DTOs.Orders;

namespace DotTeach.Application.Interfaces;

public interface IOrderService
{
    Task<OrderCreatedDto> CreateOrderAsync(int userId, CreateOrderDto request, CancellationToken ct = default);
    Task<IReadOnlyList<OrderHistoryDto>> GetMyOrdersAsync(int userId, CancellationToken ct = default);
}
