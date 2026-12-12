using DotTeach.Application.DTOs.Admin;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using DotTeach.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class AdminManagementService : IAdminManagementService
{
    private readonly IUnitOfWork _unitOfWork;

    public AdminManagementService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<AdminUserListItemDto>> GetUsersAsync(
        UserRole? role = null,
        bool? isBlocked = null,
        string? search = null,
        CancellationToken ct = default)
    {
        var query = _unitOfWork.Repository<User>().Query().AsNoTracking();

        if (role.HasValue)
            query = query.Where(user => user.UserRole == role.Value);

        if (isBlocked.HasValue)
            query = query.Where(user => user.IsBlocked == isBlocked.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(user => user.FullName.ToLower().Contains(term)
                || user.Email.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(user => user.CreatedAt)
            .Select(user => new AdminUserListItemDto
            {
                UserID = user.UserID,
                FullName = user.FullName,
                Email = user.Email,
                UserRole = user.UserRole,
                IsBlocked = user.IsBlocked,
                IsSoftDeleted = user.IsSoftDeleted,
                CreatedAt = user.CreatedAt
            })
            .ToListAsync(ct);
    }

    public async Task<AdminUserDetailsDto> GetUserDetailsAsync(int userId, CancellationToken ct = default)
    {
        var user = await _unitOfWork.Repository<User>()
            .Query()
            .AsNoTracking()
            .Where(item => item.UserID == userId)
            .Select(item => new AdminUserDetailsDto
            {
                UserID = item.UserID,
                FullName = item.FullName,
                Email = item.Email,
                UserRole = item.UserRole,
                IsBlocked = item.IsBlocked,
                IsSoftDeleted = item.IsSoftDeleted,
                CreatedAt = item.CreatedAt,
                PhoneNumber = item.PhoneNumber,
                Headline = item.Headline,
                Bio = item.Bio,
                EnrollmentCount = item.Enrollments.Count(enrollment => enrollment.Status != EnrollmentStatus.Revoked),
                CourseCount = 0
            })
            .FirstOrDefaultAsync(ct);

        if (user is null)
            throw new NotFoundException(nameof(User), userId);

        if (user.UserRole == UserRole.Instructor)
        {
            user.CourseCount = await _unitOfWork.Repository<Course>()
                .CountAsync(course => course.InstructorID == userId, ct);
        }

        return user;
    }

    public async Task<AdminDashboardStatsDto> GetDashboardStatsAsync(CancellationToken ct = default)
    {
        var totalUsers = await _unitOfWork.Repository<User>().CountAsync(cancellationToken: ct);
        var totalStudents = await _unitOfWork.Repository<User>().CountAsync(user => user.UserRole == UserRole.Student, ct);
        var totalInstructors = await _unitOfWork.Repository<User>().CountAsync(user => user.UserRole == UserRole.Instructor, ct);

        var courses = await _unitOfWork.Repository<Course>()
            .Query()
            .AsNoTracking()
            .GroupBy(course => course.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(ct);

        var totalEnrollments = await _unitOfWork.Repository<Enrollment>()
            .CountAsync(enrollment => enrollment.Status != EnrollmentStatus.Revoked, ct);

        var totalPlatformRevenue = await _unitOfWork.Repository<OrderItem>()
            .Query()
            .AsNoTracking()
            .Where(item => item.Order.PaymentStatus == PaymentStatus.Paid)
            .Select(item => (decimal?)item.PlatformFee)
            .SumAsync(ct) ?? 0m;

        return new AdminDashboardStatsDto
        {
            TotalUsers = totalUsers,
            TotalStudents = totalStudents,
            TotalInstructors = totalInstructors,
            TotalCourses = courses.Sum(item => item.Count),
            DraftCourses = courses.FirstOrDefault(item => item.Status == CourseStatus.Draft)?.Count ?? 0,
            PendingCourses = courses.FirstOrDefault(item => item.Status == CourseStatus.Pending)?.Count ?? 0,
            ApprovedCourses = courses.FirstOrDefault(item => item.Status == CourseStatus.Approved)?.Count ?? 0,
            RejectedCourses = courses.FirstOrDefault(item => item.Status == CourseStatus.Rejected)?.Count ?? 0,
            TotalEnrollments = totalEnrollments,
            TotalPlatformRevenue = totalPlatformRevenue
        };
    }
}
