using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Engagement;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class LessonCommentService : ILessonCommentService
{
    private readonly IUnitOfWork _uow;

    public LessonCommentService(IUnitOfWork uow) => _uow = uow;

    private sealed record LessonInfo(int LessonID, int CourseID, int InstructorID);

    private async Task<LessonInfo?> GetLessonAsync(int lessonId, CancellationToken ct) =>
        await _uow.Repository<Lesson>().Query()
            .Where(l => l.LessonID == lessonId)
            .Select(l => new LessonInfo(l.LessonID, l.Section.CourseID, l.Section.Course.InstructorID))
            .FirstOrDefaultAsync(ct);

    private async Task<bool> CanAccessAsync(int userId, bool isAdmin, LessonInfo lesson, CancellationToken ct)
    {
        if (isAdmin || lesson.InstructorID == userId) return true;
        return await _uow.Repository<Enrollment>().AnyAsync(e =>
            e.UserID == userId && e.CourseID == lesson.CourseID &&
            (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed), ct);
    }

    public async Task<ServiceResult<LessonCommentDto>> AddCommentAsync(int userId, bool isAdmin, int lessonId, CreateCommentRequestDto request, CancellationToken ct = default)
    {
        var lesson = await GetLessonAsync(lessonId, ct);
        if (lesson is null)
            return ServiceResult<LessonCommentDto>.Fail(ResultStatus.NotFound, "Lesson not found.");
        if (!await CanAccessAsync(userId, isAdmin, lesson, ct))
            return ServiceResult<LessonCommentDto>.Fail(ResultStatus.Forbidden, "You must be enrolled in this course to comment.");

        if (request.ParentCommentID is int parentId)
        {
            var parentLessonId = await _uow.Repository<LessonComment>().Query()
                .Where(c => c.CommentID == parentId)
                .Select(c => (int?)c.LessonID)
                .FirstOrDefaultAsync(ct);
            if (parentLessonId != lessonId)
                return ServiceResult<LessonCommentDto>.Fail(ResultStatus.BadRequest, "Parent comment not found on this lesson.");
        }

        var comment = new LessonComment
        {
            LessonID = lessonId,
            UserID = userId,
            ParentCommentID = request.ParentCommentID,
            CommentText = request.CommentText.Trim()
        };
        await _uow.Repository<LessonComment>().AddAsync(comment, ct);
        await _uow.SaveChangesAsync(ct);

        var user = await _uow.Repository<User>().Query()
            .Where(u => u.UserID == userId)
            .Select(u => new { u.FullName, u.UserRole })
            .FirstAsync(ct);

        return ServiceResult<LessonCommentDto>.Created(new LessonCommentDto
        {
            CommentID = comment.CommentID,
            LessonID = lessonId,
            UserID = userId,
            UserName = user.FullName,
            UserRole = user.UserRole.ToString(),
            ParentCommentID = comment.ParentCommentID,
            CommentText = comment.CommentText,
            IsResolved = false,
            CreatedAt = comment.CreatedAt
        });
    }

    public async Task<ServiceResult<List<LessonCommentDto>>> GetCommentsAsync(int userId, bool isAdmin, int lessonId, CancellationToken ct = default)
    {
        var lesson = await GetLessonAsync(lessonId, ct);
        if (lesson is null)
            return ServiceResult<List<LessonCommentDto>>.Fail(ResultStatus.NotFound, "Lesson not found.");
        if (!await CanAccessAsync(userId, isAdmin, lesson, ct))
            return ServiceResult<List<LessonCommentDto>>.Fail(ResultStatus.Forbidden, "You must be enrolled in this course to view comments.");

        var rows = await _uow.Repository<LessonComment>().Query()
            .Where(c => c.LessonID == lessonId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new
            {
                c.CommentID,
                c.LessonID,
                c.UserID,
                UserName = c.User.FullName,
                Role = c.User.UserRole,
                c.ParentCommentID,
                c.CommentText,
                c.IsResolved,
                c.CreatedAt
            })
            .ToListAsync(ct);

        var all = rows.Select(r => new LessonCommentDto
        {
            CommentID = r.CommentID,
            LessonID = r.LessonID,
            UserID = r.UserID,
            UserName = r.UserName,
            UserRole = r.Role.ToString(),
            ParentCommentID = r.ParentCommentID,
            CommentText = r.CommentText,
            IsResolved = r.IsResolved,
            CreatedAt = r.CreatedAt
        }).ToList();

        var byId = all.ToDictionary(c => c.CommentID);
        var roots = new List<LessonCommentDto>();
        foreach (var c in all)
        {
            if (c.ParentCommentID is int pid && byId.TryGetValue(pid, out var parent))
                parent.Replies.Add(c);
            else
                roots.Add(c);
        }

        roots.Reverse(); 
        return ServiceResult<List<LessonCommentDto>>.Ok(roots);
    }

    public async Task<ServiceResult<ResolveCommentResultDto>> SetResolvedAsync(int userId, bool isAdmin, int commentId, bool resolved, CancellationToken ct = default)
    {
        var comment = await _uow.Repository<LessonComment>().FirstOrDefaultAsync(c => c.CommentID == commentId, ct);
        if (comment is null)
            return ServiceResult<ResolveCommentResultDto>.Fail(ResultStatus.NotFound, "Comment not found.");

        var instructorId = await _uow.Repository<Lesson>().Query()
            .Where(l => l.LessonID == comment.LessonID)
            .Select(l => l.Section.Course.InstructorID)
            .FirstOrDefaultAsync(ct);

        if (!isAdmin && instructorId != userId)
            return ServiceResult<ResolveCommentResultDto>.Fail(ResultStatus.Forbidden, "Only the course instructor can resolve questions.");

        comment.IsResolved = resolved;
        comment.UpdatedAt = DateTime.UtcNow;
        _uow.Repository<LessonComment>().Update(comment);
        await _uow.SaveChangesAsync(ct);

        return ServiceResult<ResolveCommentResultDto>.Ok(new ResolveCommentResultDto { CommentID = commentId, IsResolved = resolved });
    }
}