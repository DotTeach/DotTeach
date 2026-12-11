using DotTeach.Application.Common;
using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Learning;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotTeach.Infrastructure.Services;

public class ProgressService : IProgressService
{
    private readonly IUnitOfWork _uow;
    private readonly ICourseCompletionService _completion;
    private readonly IEmailService _email;
    private readonly ILogger<ProgressService> _logger;

    public ProgressService(IUnitOfWork uow, ICourseCompletionService completion, IEmailService email, ILogger<ProgressService> logger)
    {
        _uow = uow;
        _completion = completion;
        _email = email;
        _logger = logger;
    }

    public async Task<ServiceResult<ProgressResponseDto>> UpdateProgressAsync(int userId, int lessonId, UpdateProgressRequestDto request, CancellationToken ct = default)
    {
        var lesson = await _uow.Repository<Lesson>().Query()
            .Where(l => l.LessonID == lessonId)
            .Select(l => new { l.LessonID, l.Section.CourseID })
            .FirstOrDefaultAsync(ct);
        if (lesson is null)
            return ServiceResult<ProgressResponseDto>.Fail(ResultStatus.NotFound, "Lesson not found.");

        var enrolled = await _uow.Repository<Enrollment>().AnyAsync(e =>
            e.UserID == userId && e.CourseID == lesson.CourseID &&
            (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed), ct);
        if (!enrolled)
            return ServiceResult<ProgressResponseDto>.Fail(ResultStatus.Forbidden, "You are not enrolled in this course.");

        CourseCompletionResult? completion = null;
        var response = new ProgressResponseDto { LessonID = lessonId };

        await _uow.BeginTransactionAsync(ct);
        try
        {
            var now = DateTime.UtcNow;
            var student = await _uow.Repository<Student>().FirstOrDefaultAsync(s => s.UserID == userId, ct);

            var lastActivity = await _uow.Repository<LessonProgress>().Query()
                .Where(p => p.UserID == userId)
                .MaxAsync(p => (DateTime?)p.LastAccessedAt, ct);

            var progress = await _uow.Repository<LessonProgress>()
                .FirstOrDefaultAsync(p => p.UserID == userId && p.LessonID == lessonId, ct);

            var isNew = progress is null;
            if (isNew)
            {
                progress = new LessonProgress { UserID = userId, LessonID = lessonId };
                await _uow.Repository<LessonProgress>().AddAsync(progress, ct);
            }

            progress!.LastVideoPositionSeconds = request.LastVideoPositionSeconds;
            progress.LastAccessedAt = now;

            var newlyCompleted = request.IsCompleted && !progress.IsCompleted;
            if (newlyCompleted) progress.IsCompleted = true;
            if (!isNew) _uow.Repository<LessonProgress>().Update(progress);

            if (student is not null)
            {
                var today = now.Date;
                if (lastActivity is null || lastActivity.Value.Date < today.AddDays(-1))
                    student.StreakCount = 1;
                else if (lastActivity.Value.Date == today.AddDays(-1))
                    student.StreakCount++;
                else if (student.StreakCount == 0)
                    student.StreakCount = 1;

                if (newlyCompleted)
                {
                    student.TotalXP += GamificationRules.LessonCompletionXp;
                    response.XpAwarded = GamificationRules.LessonCompletionXp;
                }
                _uow.Repository<Student>().Update(student);
            }

            await _uow.SaveChangesAsync(ct);

            if (newlyCompleted)
                completion = await _completion.CheckAndCompleteAsync(userId, lesson.CourseID, ct);

            await _uow.CommitTransactionAsync(ct);

            response.IsCompleted = progress.IsCompleted;
            response.LastVideoPositionSeconds = progress.LastVideoPositionSeconds;
            response.TotalXP = student?.TotalXP;
            response.StreakCount = student?.StreakCount;
        }
        catch
        {
            await _uow.RollbackTransactionAsync(ct);
            throw;
        }

        if (completion is { Completed: true })
        {
            response.CourseCompleted = true;
            response.CertificateCode = completion.CertificateCode;
            response.XpAwarded += completion.XpAwarded;
            response.NewBadges = completion.NewBadgeTitles;
            await NotifyAsync(userId, completion, ct);
        }

        return ServiceResult<ProgressResponseDto>.Ok(response);
    }

    private async Task NotifyAsync(int userId, CourseCompletionResult completion, CancellationToken ct)
    {
        try
        {
            var user = await _uow.Repository<User>().FirstOrDefaultAsync(u => u.UserID == userId, ct);
            if (user is null) return;

            await _email.SendCertificateIssuedAsync(user.Email, user.FullName, completion.CourseTitle, completion.CertificateCode ?? string.Empty);
            foreach (var badge in completion.NewBadgeTitles)
                await _email.SendBadgeAwardedAsync(user.Email, user.FullName, badge);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send completion notifications for user {UserId}", userId);
        }
    }

    public async Task<IReadOnlyList<MyCourseDto>> GetMyCoursesAsync(int userId, CancellationToken ct = default)
    {
        var rows = await _uow.Repository<Enrollment>().Query()
            .Where(e => e.UserID == userId && e.Status != EnrollmentStatus.Revoked)
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new
            {
                e.EnrollmentID,
                e.CourseID,
                e.Course.Title,
                e.Course.ThumbnailUrl,
                InstructorName = e.Course.Instructor.FullName,
                e.Status,
                e.EnrolledAt,
                e.CompletedAt,
                e.CertificateCode,
                TotalLessons = e.Course.Sections.SelectMany(s => s.Lessons).Count(),
                CompletedLessons = e.Course.Sections.SelectMany(s => s.Lessons)
                    .SelectMany(l => l.LessonProgresses)
                    .Count(lp => lp.UserID == userId && lp.IsCompleted)
            })
            .ToListAsync(ct);

        return rows.Select(r => new MyCourseDto
        {
            EnrollmentID = r.EnrollmentID,
            CourseID = r.CourseID,
            Title = r.Title,
            ThumbnailUrl = r.ThumbnailUrl,
            InstructorName = r.InstructorName,
            Status = r.Status.ToString(),
            EnrolledAt = r.EnrolledAt,
            CompletedAt = r.CompletedAt,
            CertificateCode = r.CertificateCode,
            TotalLessons = r.TotalLessons,
            CompletedLessons = r.CompletedLessons,
            ProgressPercent = r.TotalLessons == 0 ? 0 : Math.Round(100.0 * r.CompletedLessons / r.TotalLessons, 1)
        }).ToList();
    }
}