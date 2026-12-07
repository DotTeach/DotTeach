using DotTeach.Domain.Enums;

namespace DotTeach.Domain.Entities;

public class Coupon
{
    public int CouponID { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal DiscountPercentage { get; set; }
    public decimal DiscountAmount { get; set; }
    public DateTime ExpiryDate { get; set; }
    public int MaxUses { get; set; }
    public int UsedCount { get; set; }
    public int? CourseID { get; set; }

    public Course? Course { get; set; }
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}

public class Order
{
    public int OrderID { get; set; }
    public int UserID { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;
    public string? StripePaymentIntentId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
    public int? CouponID { get; set; }

    public User User { get; set; } = null!;
    public Coupon? Coupon { get; set; }
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}

public class OrderItem
{
    public int OrderItemID { get; set; }
    public int OrderID { get; set; }
    public int CourseID { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal InstructorShare { get; set; }
    public decimal PlatformFee { get; set; }

    public Order Order { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public Enrollment? Enrollment { get; set; }
}

public class Wishlist
{
    public int UserID { get; set; }
    public int CourseID { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public Course Course { get; set; } = null!;
}

public class Enrollment
{
    public int EnrollmentID { get; set; }
    public int UserID { get; set; }
    public int CourseID { get; set; }
    public int OrderItemID { get; set; }
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Active;
    public DateTime? CompletedAt { get; set; }
    public byte? Rating { get; set; }
    public string? ReviewComment { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? CertificateCode { get; set; }
    public DateTime? CertificateIssuedAt { get; set; }

    public User User { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public OrderItem OrderItem { get; set; } = null!;
}