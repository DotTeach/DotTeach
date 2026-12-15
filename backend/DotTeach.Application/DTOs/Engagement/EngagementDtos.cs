using System.ComponentModel.DataAnnotations;
using DotTeach.Application.Common.Models;

namespace DotTeach.Application.DTOs.Engagement;

public class CreateReviewRequestDto
{
    [Range(1, 5)] public int Rating { get; set; }
    [MaxLength(2000)] public string? ReviewComment { get; set; }
}

public class ReviewDto
{
    public string UserName { get; set; } = string.Empty;
    public string ProfileImage { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? ReviewComment { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public class CourseReviewsResponseDto
{
    public double AverageRating { get; set; }
    public PagedResult<ReviewDto> Reviews { get; set; } = new();
}

public class CreateCommentRequestDto
{
    [Required, MaxLength(4000)] public string CommentText { get; set; } = string.Empty;
    public int? ParentCommentID { get; set; }
}

public class LessonCommentDto
{
    public int CommentID { get; set; }
    public int LessonID { get; set; }
    public int UserID { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserRole { get; set; } = string.Empty;
    public int? ParentCommentID { get; set; }
    public string CommentText { get; set; } = string.Empty;
    public bool IsResolved { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<LessonCommentDto> Replies { get; set; } = new();
}

public class ResolveCommentResultDto
{
    public int CommentID { get; set; }
    public bool IsResolved { get; set; }
}

public class WishlistItemDto
{
    public int CourseID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string InstructorName { get; set; } = string.Empty;
    public DateTime AddedAt { get; set; }
}

public class ActionMessageDto
{
    public string Message { get; set; } = string.Empty;
    public ActionMessageDto() { }
    public ActionMessageDto(string message) => Message = message;
}