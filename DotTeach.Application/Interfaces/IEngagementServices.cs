using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Engagement;

namespace DotTeach.Application.Interfaces;

public interface IReviewService
{
    Task<ServiceResult<ReviewDto>> UpsertReviewAsync(int userId, int courseId, CreateReviewRequestDto request, CancellationToken ct = default);
    Task<ServiceResult<CourseReviewsResponseDto>> GetReviewsAsync(int courseId, int page, int pageSize, CancellationToken ct = default);
}

public interface ILessonCommentService
{
    Task<ServiceResult<LessonCommentDto>> AddCommentAsync(int userId, bool isAdmin, int lessonId, CreateCommentRequestDto request, CancellationToken ct = default);
    Task<ServiceResult<List<LessonCommentDto>>> GetCommentsAsync(int userId, bool isAdmin, int lessonId, CancellationToken ct = default);
    Task<ServiceResult<ResolveCommentResultDto>> SetResolvedAsync(int userId, bool isAdmin, int commentId, bool resolved, CancellationToken ct = default);
}

public interface IWishlistService
{
    Task<IReadOnlyList<WishlistItemDto>> GetAsync(int userId, CancellationToken ct = default);
    Task<ServiceResult<ActionMessageDto>> AddAsync(int userId, int courseId, CancellationToken ct = default);
    Task<ServiceResult<ActionMessageDto>> RemoveAsync(int userId, int courseId, CancellationToken ct = default);
}