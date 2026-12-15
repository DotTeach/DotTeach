using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Engagement;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class WishlistService : IWishlistService
{
    private readonly IUnitOfWork _uow;

    public WishlistService(IUnitOfWork uow) => _uow = uow;

    public async Task<IReadOnlyList<WishlistItemDto>> GetAsync(int userId, CancellationToken ct = default) =>
        await _uow.Repository<Wishlist>().Query()
            .Where(w => w.UserID == userId)
            .OrderByDescending(w => w.AddedAt)
            .Select(w => new WishlistItemDto
            {
                CourseID = w.CourseID,
                Title = w.Course.Title,
                ThumbnailUrl = w.Course.ThumbnailUrl,
                Price = w.Course.Price,
                InstructorName = w.Course.Instructor.FullName,
                AddedAt = w.AddedAt
            })
            .ToListAsync(ct);

    public async Task<ServiceResult<ActionMessageDto>> AddAsync(int userId, int courseId, CancellationToken ct = default)
    {
        var courseOk = await _uow.Repository<Course>().AnyAsync(c => c.CourseID == courseId && c.Status == CourseStatus.Approved, ct);
        if (!courseOk)
            return ServiceResult<ActionMessageDto>.Fail(ResultStatus.NotFound, "Course not found.");

        var exists = await _uow.Repository<Wishlist>().AnyAsync(w => w.UserID == userId && w.CourseID == courseId, ct);
        if (exists)
            return ServiceResult<ActionMessageDto>.Ok(new ActionMessageDto("Course is already in your wishlist."));

        await _uow.Repository<Wishlist>().AddAsync(new Wishlist { UserID = userId, CourseID = courseId }, ct);
        await _uow.SaveChangesAsync(ct);
        return ServiceResult<ActionMessageDto>.Created(new ActionMessageDto("Added to wishlist."));
    }

    public async Task<ServiceResult<ActionMessageDto>> RemoveAsync(int userId, int courseId, CancellationToken ct = default)
    {
        var item = await _uow.Repository<Wishlist>().FirstOrDefaultAsync(w => w.UserID == userId && w.CourseID == courseId, ct);
        if (item is null)
            return ServiceResult<ActionMessageDto>.Fail(ResultStatus.NotFound, "Course is not in your wishlist.");

        _uow.Repository<Wishlist>().Remove(item);
        await _uow.SaveChangesAsync(ct);
        return ServiceResult<ActionMessageDto>.NoContent();
    }
}