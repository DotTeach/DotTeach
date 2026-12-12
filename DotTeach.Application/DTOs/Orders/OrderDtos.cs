using System.ComponentModel.DataAnnotations;

namespace DotTeach.Application.DTOs.Orders;

public class CreateOrderDto
{
    [Required]
    [MinLength(1, ErrorMessage = "At least one course must be selected.")]
    public List<int> CourseIds { get; set; } = new();

    [MaxLength(50)]
    public string? CouponCode { get; set; }
}

public class OrderCreatedDto
{
    public int OrderId { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string StripePaymentIntentId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public List<OrderItemDto> Items { get; set; } = new();
}

public class OrderHistoryDto
{
    public int OrderId { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string? CouponCode { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
}

public class OrderItemDto
{
    public int OrderItemId { get; set; }
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal InstructorShare { get; set; }
    public decimal PlatformFee { get; set; }
}

public class PaymentIntentResultDto
{
    public int OrderId { get; set; }
    public decimal Amount { get; set; }
    public string StripePaymentIntentId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
}
