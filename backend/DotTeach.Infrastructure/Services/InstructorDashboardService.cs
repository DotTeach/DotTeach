using DotTeach.Application.DTOs.Instructor;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class InstructorDashboardService : IInstructorDashboardService
{
    private readonly IUnitOfWork _unitOfWork;

    public InstructorDashboardService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<InstructorCourseSummaryDto>> GetMyCoursesAsync(
        int instructorId,
        CancellationToken ct = default)
    {
        return await _unitOfWork.Repository<Course>()
            .Query()
            .AsNoTracking()
            .Where(course => course.InstructorID == instructorId)
            .OrderByDescending(course => course.UpdatedAt)
            .Select(course => new InstructorCourseSummaryDto
            {
                CourseID = course.CourseID,
                Title = course.Title,
                Price = course.Price,
                Status = course.Status,
                RejectionReason = course.RejectionReason,
                CategoryName = course.Category.CategoryName,
                CreatedAt = course.CreatedAt,
                UpdatedAt = course.UpdatedAt,
                PublishedAt = course.PublishedAt,
                EnrollmentCount = course.Enrollments.Count(enrollment => enrollment.Status != EnrollmentStatus.Revoked),
                AverageRating = course.Enrollments
                    .Where(enrollment => enrollment.Rating.HasValue)
                    .Select(enrollment => (decimal?)enrollment.Rating!.Value)
                    .Average() ?? 0m
            })
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<InstructorEnrollmentDto>> GetMyEnrollmentsAsync(
        int instructorId,
        CancellationToken ct = default)
    {
        var enrollments = await _unitOfWork.Repository<Enrollment>()
            .Query()
            .AsNoTracking()
            .Where(enrollment => enrollment.Course.InstructorID == instructorId)
            .Select(enrollment => new
            {
                enrollment.EnrollmentID,
                enrollment.CourseID,
                CourseTitle = enrollment.Course.Title,
                StudentID = enrollment.UserID,
                StudentName = enrollment.User.FullName,
                StudentEmail = enrollment.User.Email,
                enrollment.EnrolledAt,
                enrollment.Status,
                TotalLessons = enrollment.Course.Sections.SelectMany(section => section.Lessons).Count(),
                CompletedLessons = enrollment.Course.Sections
                    .SelectMany(section => section.Lessons)
                    .Count(lesson => lesson.LessonProgresses.Any(progress =>
                        progress.UserID == enrollment.UserID && progress.IsCompleted))
            })
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .ToListAsync(ct);

        return enrollments.Select(enrollment => new InstructorEnrollmentDto
        {
            EnrollmentID = enrollment.EnrollmentID,
            CourseID = enrollment.CourseID,
            CourseTitle = enrollment.CourseTitle,
            StudentID = enrollment.StudentID,
            StudentName = enrollment.StudentName,
            StudentEmail = enrollment.StudentEmail,
            EnrolledAt = enrollment.EnrolledAt,
            Status = enrollment.Status,
            ProgressPercentage = enrollment.TotalLessons == 0
                ? 0m
                : Math.Round((decimal)enrollment.CompletedLessons / enrollment.TotalLessons * 100m, 2)
        }).ToList();
    }

    public async Task<InstructorDashboardStatsDto> GetStatsAsync(
        int instructorId,
        CancellationToken ct = default)
    {
        var totalCourses = await _unitOfWork.Repository<Course>()
            .CountAsync(course => course.InstructorID == instructorId, ct);

        var totalEnrolledStudents = await _unitOfWork.Repository<Enrollment>()
            .Query()
            .AsNoTracking()
            .Where(enrollment => enrollment.Course.InstructorID == instructorId
                && enrollment.Status != EnrollmentStatus.Revoked)
            .Select(enrollment => enrollment.UserID)
            .Distinct()
            .CountAsync(ct);

        var paidItems = await _unitOfWork.Repository<OrderItem>()
            .Query()
            .AsNoTracking()
            .Where(item => item.Course.InstructorID == instructorId
                && item.Order.PaymentStatus == PaymentStatus.Paid)
            .Select(item => new { item.UnitPrice, item.InstructorShare })
            .ToListAsync(ct);

        var averageRating = await _unitOfWork.Repository<Enrollment>()
            .Query()
            .AsNoTracking()
            .Where(enrollment => enrollment.Course.InstructorID == instructorId && enrollment.Rating.HasValue)
            .Select(enrollment => (decimal?)enrollment.Rating!.Value)
            .AverageAsync(ct) ?? 0m;

        return new InstructorDashboardStatsDto
        {
            TotalCourses = totalCourses,
            TotalEnrolledStudents = totalEnrolledStudents,
            TotalRevenue = paidItems.Sum(item => item.UnitPrice),
            TotalEarnings = paidItems.Sum(item => item.InstructorShare),
            AverageRating = Math.Round(averageRating, 2)
        };
    }
}
