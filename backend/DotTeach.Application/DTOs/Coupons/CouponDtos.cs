using System.ComponentModel.DataAnnotations;

namespace DotTeach.Application.DTOs.Coupons;

public class CreateCouponDto
{
    [Required]
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    [Range(0, 100)]
    public decimal DiscountPercentage { get; set; }

    [Range(0, double.MaxValue)]
    public decimal DiscountAmount { get; set; }

    [Required]
    public DateTime ExpiryDate { get; set; }

    [Range(1, int.MaxValue)]
    public int MaxUses { get; set; }

    public int? CourseId { get; set; }
}


public class UpdateCouponDto
{
    [Range(0, 100)]
    public decimal DiscountPercentage { get; set; }

    [Range(0, double.MaxValue)]
    public decimal DiscountAmount { get; set; }

    [Required]
    public DateTime ExpiryDate { get; set; }

    [Range(1, int.MaxValue)]
    public int MaxUses { get; set; }

    public int? CourseId { get; set; }
}

public class CouponDto
{
    public int CouponId { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal DiscountPercentage { get; set; }
    public decimal DiscountAmount { get; set; }
    public DateTime ExpiryDate { get; set; }
    public int MaxUses { get; set; }
    public int UsedCount { get; set; }
    public int? CourseId { get; set; }
}

public class CouponValidationDto
{
    public int CouponId { get; set; }
    public string Code { get; set; } = string.Empty;
    public int CourseId { get; set; }
    public decimal OriginalPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalPrice { get; set; }
    public bool IsValid { get; set; }
}
