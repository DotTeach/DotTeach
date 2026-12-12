using System.Security.Claims;
using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Orders;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpPost]
    [Authorize(Roles = "Student,Instructor")]
    public async Task<ActionResult<ApiResponse<OrderCreatedDto>>> CreateOrder(
        [FromBody] CreateOrderDto request,
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(ApiResponse<OrderCreatedDto>.Fail("Unable to identify the authenticated user."));

        var order = await _orderService.CreateOrderAsync(userId.Value, request, ct);
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<OrderCreatedDto>.Ok(order, "Order created successfully."));
    }

    [HttpGet("my-orders")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OrderHistoryDto>>>> GetMyOrders(CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(ApiResponse<IReadOnlyList<OrderHistoryDto>>.Fail("Unable to identify the authenticated user."));

        var orders = await _orderService.GetMyOrdersAsync(userId.Value, ct);
        return Ok(ApiResponse<IReadOnlyList<OrderHistoryDto>>.Ok(orders, "Orders retrieved successfully."));
    }

    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<OrderHistoryDto>>> GetOrderById(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(ApiResponse<OrderHistoryDto>.Fail("Unable to identify the authenticated user."));

        var order = await _orderService.GetOrderByIdAsync(userId.Value, id, ct);
        return Ok(ApiResponse<OrderHistoryDto>.Ok(order, "Order retrieved successfully."));
    }

    [HttpPost("{id:int}/create-payment-intent")]
    [Authorize(Roles = "Student,Instructor")]
    public async Task<ActionResult<ApiResponse<PaymentIntentResultDto>>> CreatePaymentIntent(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(ApiResponse<PaymentIntentResultDto>.Fail("Unable to identify the authenticated user."));

        var result = await _orderService.CreatePaymentIntentForOrderAsync(userId.Value, id, ct);
        return Ok(ApiResponse<PaymentIntentResultDto>.Ok(result, "Payment intent created successfully."));
    }

    private int? GetCurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(value, out var id) ? id : null;
    }
}
