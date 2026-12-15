using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Courses;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using DotTeach.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class CourseCatalogService : ICourseCatalogService
{
    private readonly IUnitOfWork _unitOfWork;

    public CourseCatalogService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<CourseCatalogItemDto>> GetCatalogAsync(CourseCatalogFilterDto filter, CancellationToken ct = default)
    {
        if (filter.PageNumber < 1)
            throw new BadRequestException("PageNumber must be positive.");
        if (filter.PageSize is < 1 or > 100)
            throw new BadRequestException("PageSize must be between 1 and 100.");
        if (filter.MinPrice < 0 || filter.MaxPrice < 0)
            throw new BadRequestException("Price filters cannot be negative.");
        if (filter.MinPrice.HasValue && filter.MaxPrice.HasValue && filter.MinPrice > filter.MaxPrice)
            throw new BadRequestException("MinPrice cannot exceed MaxPrice.");
        if (filter.DifficultyLevel.HasValue && !Enum.IsDefined(filter.DifficultyLevel.Value))
            throw new BadRequestException("DifficultyLevel is invalid.");

        var query = _unitOfWork.Repository<Course>()
            .Query()
            .AsNoTracking()
            .Where(course => course.Status == CourseStatus.Approved);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var keyword = filter.Search.Trim();
            query = query.Where(course => course.Title.Contains(keyword) || course.Description.Contains(keyword));
        }

        if (filter.MinPrice.HasValue)
            query = query.Where(course => course.Price >= filter.MinPrice.Value);
        if (filter.MaxPrice.HasValue)
            query = query.Where(course => course.Price <= filter.MaxPrice.Value);
        if (filter.IsFree == true)
            query = query.Where(course => course.Price == 0);
        else if (filter.IsFree == false)
            query = query.Where(course => course.Price > 0);
        if (!string.IsNullOrWhiteSpace(filter.Language))
        {
            var language = filter.Language.Trim();
            query = query.Where(course => course.Language == language);
        }
        if (filter.DifficultyLevel.HasValue)
            query = query.Where(course => course.DifficultyLevel == filter.DifficultyLevel.Value);
        if (filter.CategoryID.HasValue)
            query = query.Where(course => course.CategoryID == filter.CategoryID.Value);

        var totalCount = await query.CountAsync(ct);
        var skip = (int)Math.Min((long)(filter.PageNumber - 1) * filter.PageSize, int.MaxValue);
        var items = await query
            .OrderByDescending(course => course.PublishedAt)
            .ThenBy(course => course.CourseID)
            .Skip(skip)
            .Take(filter.PageSize)
            .Select(course => new CourseCatalogItemDto
            {
                CourseID = course.CourseID,
                Title = course.Title,
                Description = course.Description,
                Price = course.Price,
                DifficultyLevel = course.DifficultyLevel,
                Language = course.Language,
                ThumbnailUrl = course.ThumbnailUrl,
                CategoryID = course.CategoryID,
                CategoryName = course.Category.CategoryName,
                InstructorID = course.InstructorID,
                InstructorName = course.Instructor.FullName,
                PublishedAt = course.PublishedAt ?? course.UpdatedAt
            })
            .ToListAsync(ct);

        return new PagedResult<CourseCatalogItemDto>
        {
            Items = items,
            Page = filter.PageNumber,
            PageSize = filter.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<CourseCatalogDetailsDto> GetDetailsAsync(int courseId, int? viewerUserId, bool isAdmin, CancellationToken ct = default)
    {
        var course = await _unitOfWork.Repository<Course>()
            .Query()
            .AsNoTracking()
            .Where(item => item.CourseID == courseId)
            .Include(item => item.Category)
            .Include(item => item.Instructor)
            .Include(item => item.Sections)
                .ThenInclude(section => section.Lessons)
            .FirstOrDefaultAsync(ct);

        if (course is null)
            throw new NotFoundException(nameof(Course), courseId);

        var isOwner = viewerUserId.HasValue && viewerUserId.Value == course.InstructorID;

        // Public users and students may only view approved courses. The owning instructor
        // and admins may view draft, pending, and rejected courses for management/review.
        if (course.Status != CourseStatus.Approved && !isOwner && !isAdmin)
            throw new NotFoundException(nameof(Course), courseId);

        var canViewAllLessons = isAdmin || isOwner;
        if (!canViewAllLessons && viewerUserId.HasValue)
        {
            canViewAllLessons = await _unitOfWork.Repository<Enrollment>()
                .AnyAsync(enrollment => enrollment.CourseID == courseId
                    && enrollment.UserID == viewerUserId.Value
                    && enrollment.Status != EnrollmentStatus.Revoked, ct);
        }

        return new CourseCatalogDetailsDto
        {
            CourseID = course.CourseID,
            Title = course.Title,
            Description = course.Description,
            Price = course.Price,
            DifficultyLevel = course.DifficultyLevel,
            Language = course.Language,
            ThumbnailUrl = course.ThumbnailUrl,
            CategoryID = course.CategoryID,
            CategoryName = course.Category.CategoryName,
            InstructorID = course.InstructorID,
            InstructorName = course.Instructor.FullName,
            PublishedAt = course.PublishedAt ?? course.UpdatedAt,
            Sections = course.Sections
                .OrderBy(section => section.OrderIndex)
                .ThenBy(section => section.SectionID)
                .Select(section => new CourseCatalogSectionDto
                {
                    SectionID = section.SectionID,
                    Title = section.Title,
                    OrderIndex = section.OrderIndex,
                    Lessons = section.Lessons
                        .OrderBy(lesson => lesson.OrderIndex)
                        .ThenBy(lesson => lesson.LessonID)
                        .Select(lesson => new CourseCatalogLessonDto
                        {
                            LessonID = lesson.LessonID,
                            Title = lesson.Title,
                            VideoUrl = lesson.IsFreePreview || canViewAllLessons ? lesson.VideoUrl : null,
                            DurationInSeconds = lesson.DurationInSeconds,
                            IsFreePreview = lesson.IsFreePreview,
                            OrderIndex = lesson.OrderIndex
                        })
                        .ToList()
                })
                .ToList()
        };
    }
}
