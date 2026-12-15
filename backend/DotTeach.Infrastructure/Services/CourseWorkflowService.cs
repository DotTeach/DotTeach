using DotTeach.Application.DTOs.Courses;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using DotTeach.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class CourseWorkflowService : ICourseWorkflowService
{
    private readonly IUnitOfWork _unitOfWork;

    public CourseWorkflowService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task SubmitAsync(int instructorId, int courseId, CancellationToken ct = default)
    {
        var course = await GetOwnedCourseAsync(instructorId, courseId, ct);
        if (course.Status is not (CourseStatus.Draft or CourseStatus.Rejected))
            throw new ConflictException("Only draft or rejected courses can be submitted for review.");

        var hasSection = await _unitOfWork.Repository<Section>()
            .AnyAsync(section => section.CourseID == courseId, ct);
        var hasLesson = await _unitOfWork.Repository<Lesson>()
            .AnyAsync(lesson => lesson.Section.CourseID == courseId, ct);
        if (!hasSection || !hasLesson)
            throw new BadRequestException("A course must contain at least one section and one lesson before submission.");

        course.Status = CourseStatus.Pending;
        course.UpdatedAt = DateTime.UtcNow;
        course.RejectionReason = null;
        _unitOfWork.Repository<Course>().Update(course);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<CourseReviewDto>> GetPendingAsync(CancellationToken ct = default)
    {
        return await _unitOfWork.Repository<Course>()
            .Query()
            .AsNoTracking()
            .Where(course => course.Status == CourseStatus.Pending)
            .OrderBy(course => course.UpdatedAt)
            .ThenBy(course => course.CourseID)
            .Select(course => new CourseReviewDto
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
                InstructorEmail = course.Instructor.Email,
                SubmittedAt = course.UpdatedAt
            })
            .ToListAsync(ct);
    }

    public Task ApproveAsync(int adminId, int courseId, string? ipAddress, CancellationToken ct = default) =>
        ReviewAsync(adminId, courseId, null, ipAddress, ct);

    public Task RejectAsync(int adminId, int courseId, string rejectionReason, string? ipAddress, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(rejectionReason))
            throw new BadRequestException("A rejection reason is required.");

        return ReviewAsync(adminId, courseId, rejectionReason.Trim(), ipAddress, ct);
    }

    private async Task ReviewAsync(int adminId, int courseId, string? rejectionReason, string? ipAddress, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var adminExists = await _unitOfWork.Repository<Admin>()
                .AnyAsync(admin => admin.UserID == adminId, ct);
            if (!adminExists)
                throw new ForbiddenException("The authenticated account is not an administrator.");

            var course = await _unitOfWork.Repository<Course>()
                .FirstOrDefaultAsync(item => item.CourseID == courseId, ct);
            if (course is null)
                throw new NotFoundException(nameof(Course), courseId);
            if (course.Status != CourseStatus.Pending)
                throw new ConflictException("Only pending courses can be approved or rejected.");

            var approved = rejectionReason is null;
            var now = DateTime.UtcNow;
            course.Status = approved ? CourseStatus.Approved : CourseStatus.Rejected;
            course.ReviewedBy = adminId;
            course.PublishedAt = approved ? now : null;
            course.RejectionReason = rejectionReason;
            course.UpdatedAt = now;
            _unitOfWork.Repository<Course>().Update(course);

            await _unitOfWork.Repository<AuditLog>().AddAsync(new AuditLog
            {
                UserID = adminId,
                ActionDescription = approved
                    ? $"Approved course #{course.CourseID}"
                    : $"Rejected course #{course.CourseID}: {rejectionReason}",
                TargetEntityType = nameof(Course),
                TargetEntityId = course.CourseID,
                IPAddress = string.IsNullOrWhiteSpace(ipAddress) ? "unknown" : ipAddress
            }, ct);

            await _unitOfWork.CommitTransactionAsync(ct);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<Course> GetOwnedCourseAsync(int instructorId, int courseId, CancellationToken ct)
    {
        var course = await _unitOfWork.Repository<Course>()
            .FirstOrDefaultAsync(item => item.CourseID == courseId, ct);
        if (course is null)
            throw new NotFoundException(nameof(Course), courseId);
        if (course.InstructorID != instructorId)
            throw new ForbiddenException("You do not own this course.");
        return course;
    }
}
