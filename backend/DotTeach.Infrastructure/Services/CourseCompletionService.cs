using DotTeach.Application.Common;
using DotTeach.Application.DTOs.Learning;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class CourseCompletionService : ICourseCompletionService
{
    private readonly IUnitOfWork _uow;
    private readonly IBadgeService _badges;

    public CourseCompletionService(IUnitOfWork uow, IBadgeService badges)
    {
        _uow = uow;
        _badges = badges;
    }

    public async Task<CourseCompletionResult> CheckAndCompleteAsync(int userId, int courseId, CancellationToken ct = default)
    {
        var result = new CourseCompletionResult();

        var enrollment = await _uow.Repository<Enrollment>()
            .FirstOrDefaultAsync(e => e.UserID == userId && e.CourseID == courseId, ct);
        if (enrollment is null || enrollment.Status != EnrollmentStatus.Active)
            return result;

        var totalLessons = await _uow.Repository<Lesson>().CountAsync(l => l.Section.CourseID == courseId, ct);
        if (totalLessons == 0) return result;

        var completedLessons = await _uow.Repository<LessonProgress>()
            .CountAsync(p => p.UserID == userId && p.IsCompleted && p.Lesson.Section.CourseID == courseId, ct);
        if (completedLessons < totalLessons) return result;

        string code;
        do
        {
            code = "DT-" + Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();
        } while (await _uow.Repository<Enrollment>().AnyAsync(e => e.CertificateCode == code, ct));

        var now = DateTime.UtcNow;
        enrollment.Status = EnrollmentStatus.Completed;
        enrollment.CompletedAt = now;
        enrollment.CertificateCode = code;
        enrollment.CertificateIssuedAt = now;
        _uow.Repository<Enrollment>().Update(enrollment);

        var student = await _uow.Repository<Student>().FirstOrDefaultAsync(s => s.UserID == userId, ct);
        if (student is not null)
        {
            student.TotalXP += GamificationRules.CourseCompletionXp;
            _uow.Repository<Student>().Update(student);
            result.XpAwarded = GamificationRules.CourseCompletionXp;
        }

        await _uow.SaveChangesAsync(ct); 

        result.NewBadgeTitles = await _badges.AwardEligibleBadgesAsync(userId, ct);
        await _uow.SaveChangesAsync(ct);

        result.CourseTitle = await _uow.Repository<Course>().Query()
            .Where(c => c.CourseID == courseId)
            .Select(c => c.Title)
            .FirstAsync(ct);
        result.Completed = true;
        result.CertificateCode = code;
        return result;
    }
}