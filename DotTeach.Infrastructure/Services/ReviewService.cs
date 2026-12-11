using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Engagement;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class ReviewService : IReviewService
{
    private readonly IUnitOfWork _uow;

    public ReviewService(IUnitOfWork uow) => _uow = uow;

    public async Task<ServiceResult<ReviewDto>> UpsertReviewAsync(int userId, int courseId, CreateReviewRequestDto request, CancellationToken ct = default)
    {
        var enrollment = await _uow.Repository<Enrollment>().FirstOrDefaultAsync(e =>
            e.UserID == userId && e.CourseID == courseId && e.Status != EnrollmentStatus.Revoked, ct);
        if (enrollment is null)
            return ServiceResult<ReviewDto>.Fail(ResultStatus.Forbidden, "Only enrolled students can review this course.");

        var isUpdate = enrollment.ReviewedAt is not null;
        enrollment.Rating = (byte)request.Rating;
        enrollment.ReviewComment = request.ReviewComment?.Trim();
        enrollment.ReviewedAt = DateTime.UtcNow;
        _uow.Repository<Enrollment>().Update(enrollment);
        await _uow.SaveChangesAsync(ct);

        var user = await _uow.Repository<User>().Query()
            .Where(u => u.UserID == userId)
            .Select(u => new { u.FullName, u.ProfileImage })
            .FirstAsync(ct);

        var dto = new ReviewDto
        {
            UserName = user.FullName,
            ProfileImage = user.ProfileImage,
            Rating = request.Rating,
            ReviewComment = enrollment.ReviewComment,
            ReviewedAt = enrollment.ReviewedAt
        };
        return isUpdate ? ServiceResult<ReviewDto>.Ok(dto) : ServiceResult<ReviewDto>.Created(dto);
    }

    public async Task<ServiceResult<CourseReviewsResponseDto>> GetReviewsAsync(int courseId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var exists = await _uow.Repository<Course>().AnyAsync(c => c.CourseID == courseId && c.Status == CourseStatus.Approved, ct);
        if (!exists)
            return ServiceResult<CourseReviewsResponseDto>.Fail(ResultStatus.NotFound, "Course not found.");

        var query = _uow.Repository<Enrollment>().Query()
            .Where(e => e.CourseID == courseId && e.Rating != null);

        var total = await query.CountAsync(ct);
        var avg = await query.AverageAsync(e => (double?)e.Rating, ct) ?? 0;

        var items = await query
            .OrderByDescending(e => e.ReviewedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new ReviewDto
            {
                UserName = e.User.FullName,
                ProfileImage = e.User.ProfileImage,
                Rating = (int)(e.Rating ?? 0),
                ReviewComment = e.ReviewComment,
                ReviewedAt = e.ReviewedAt
            })
            .ToListAsync(ct);

        return ServiceResult<CourseReviewsResponseDto>.Ok(new CourseReviewsResponseDto
        {
            AverageRating = Math.Round(avg, 2),
            Reviews = new PagedResult<ReviewDto> { Items = items, Page = page, PageSize = pageSize, TotalCount = total }
        });
    }
}