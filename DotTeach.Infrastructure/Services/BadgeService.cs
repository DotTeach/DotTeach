using DotTeach.Application.DTOs.Learning;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class BadgeService : IBadgeService
{
    private readonly IUnitOfWork _uow;

    public BadgeService(IUnitOfWork uow) => _uow = uow;

    public async Task<List<string>> AwardEligibleBadgesAsync(int userId, CancellationToken ct = default)
    {
        var awarded = new List<string>();

        var student = await _uow.Repository<Student>().FirstOrDefaultAsync(s => s.UserID == userId, ct);
        if (student is null) return awarded; // الشارات للطلبة بس

        var ownedIds = await _uow.Repository<UserBadge>().Query()
            .Where(ub => ub.UserID == userId)
            .Select(ub => ub.BadgeID)
            .ToListAsync(ct);

        var candidates = await _uow.Repository<Badge>().Query()
            .Where(b => !ownedIds.Contains(b.BadgeID))
            .ToListAsync(ct);
        if (candidates.Count == 0) return awarded;

        var completedCourses = await _uow.Repository<Enrollment>()
            .CountAsync(e => e.UserID == userId && e.Status == EnrollmentStatus.Completed, ct);
        var passedQuiz = await _uow.Repository<QuizAttempt>().AnyAsync(a => a.UserID == userId && a.IsPassed, ct);
        var perfectQuiz = await _uow.Repository<QuizAttempt>().AnyAsync(a => a.UserID == userId && a.Score >= 100, ct);

        foreach (var badge in candidates)
        {
            var eligible = badge.CriteriaType switch
            {
                "CompleteFirstCourse" => completedCourses >= 1,
                "Complete5Courses" => completedCourses >= 5,
                "Streak7Days" => student.StreakCount >= 7,
                "Streak30Days" => student.StreakCount >= 30,
                "XP1000" => student.TotalXP >= 1000,
                "PassFirstQuiz" => passedQuiz,
                "PerfectQuizScore" => perfectQuiz,
                _ => false
            };
            if (!eligible) continue;

            await _uow.Repository<UserBadge>().AddAsync(new UserBadge { UserID = userId, BadgeID = badge.BadgeID }, ct);
            awarded.Add(badge.Title);
        }

        return awarded;
    }

    public async Task<IReadOnlyList<BadgeDto>> GetMyBadgesAsync(int userId, CancellationToken ct = default)
    {
        return await _uow.Repository<UserBadge>().Query()
            .Where(ub => ub.UserID == userId)
            .OrderByDescending(ub => ub.AwardedAt)
            .Select(ub => new BadgeDto
            {
                BadgeID = ub.BadgeID,
                Title = ub.Badge.Title,
                Description = ub.Badge.Description,
                IconUrl = ub.Badge.IconUrl,
                AwardedAt = ub.AwardedAt
            })
            .ToListAsync(ct);
    }
}