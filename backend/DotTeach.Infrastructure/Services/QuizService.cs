using DotTeach.Application.Common;
using DotTeach.Application.DTOs.Learning;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using DotTeach.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class QuizService : IQuizService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBadgeService _badges;

    public QuizService(IUnitOfWork unitOfWork, IBadgeService badges)
    {
        _unitOfWork = unitOfWork;
        _badges = badges;
    }

    // ---------- Instructor management ----------

    public async Task<QuizDto> CreateQuizAsync(int instructorId, int courseId, CreateQuizDto request, CancellationToken ct = default)
    {
        var course = await GetOwnedCourseAsync(instructorId, courseId, ct);

        if (request.SectionID.HasValue)
            await EnsureSectionBelongsToCourseAsync(courseId, request.SectionID.Value, ct);

        if (request.PassingScore < 0 || request.PassingScore > 100)
            throw new BadRequestException("PassingScore must be between 0 and 100.");

        var quiz = new Quiz
        {
            Title = request.Title.Trim(),
            PassingScore = request.PassingScore,
            MaxAttempts = request.MaxAttempts,
            CourseID = course.CourseID,
            SectionID = request.SectionID
        };

        await _unitOfWork.Repository<Quiz>().AddAsync(quiz, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(quiz, includeAnswers: true);
    }

    public async Task<QuizDto> UpdateQuizAsync(int instructorId, int quizId, UpdateQuizDto request, CancellationToken ct = default)
    {
        var quiz = await GetOwnedQuizAsync(instructorId, quizId, ct);

        if (request.SectionID.HasValue)
            await EnsureSectionBelongsToCourseAsync(quiz.CourseID, request.SectionID.Value, ct);

        quiz.Title = request.Title.Trim();
        quiz.PassingScore = request.PassingScore;
        quiz.MaxAttempts = request.MaxAttempts;
        quiz.SectionID = request.SectionID;

        _unitOfWork.Repository<Quiz>().Update(quiz);
        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(quiz, includeAnswers: true);
    }

    public async Task DeleteQuizAsync(int instructorId, int quizId, CancellationToken ct = default)
    {
        var quiz = await GetOwnedQuizAsync(instructorId, quizId, ct);
        _unitOfWork.Repository<Quiz>().Remove(quiz);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<QuestionDto> AddQuestionAsync(int instructorId, int quizId, CreateQuestionDto request, CancellationToken ct = default)
    {
        var quiz = await GetOwnedQuizAsync(instructorId, quizId, ct);

        var question = new Question
        {
            QuizID = quiz.QuizID,
            QuestionText = request.QuestionText.Trim(),
            OptionA = request.OptionA.Trim(),
            OptionB = request.OptionB.Trim(),
            OptionC = request.OptionC.Trim(),
            OptionD = request.OptionD.Trim(),
            CorrectOption = request.CorrectOption.Trim().ToUpperInvariant(),
            Points = request.Points
        };

        await _unitOfWork.Repository<Question>().AddAsync(question, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(question, includeAnswer: true);
    }

    public async Task<QuestionDto> UpdateQuestionAsync(int instructorId, int questionId, UpdateQuestionDto request, CancellationToken ct = default)
    {
        var question = await GetOwnedQuestionAsync(instructorId, questionId, ct);

        question.QuestionText = request.QuestionText.Trim();
        question.OptionA = request.OptionA.Trim();
        question.OptionB = request.OptionB.Trim();
        question.OptionC = request.OptionC.Trim();
        question.OptionD = request.OptionD.Trim();
        question.CorrectOption = request.CorrectOption.Trim().ToUpperInvariant();
        question.Points = request.Points;

        _unitOfWork.Repository<Question>().Update(question);
        await _unitOfWork.SaveChangesAsync(ct);
        return ToDto(question, includeAnswer: true);
    }

    public async Task DeleteQuestionAsync(int instructorId, int questionId, CancellationToken ct = default)
    {
        var question = await GetOwnedQuestionAsync(instructorId, questionId, ct);
        _unitOfWork.Repository<Question>().Remove(question);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    // ---------- Taking quizzes ----------

    public async Task<QuizDto> GetQuizForStudentAsync(int userId, int quizId, CancellationToken ct = default)
    {
        var quiz = await _unitOfWork.Repository<Quiz>()
            .Query()
            .AsNoTracking()
            .Include(q => q.Course)
            .Include(q => q.Questions)
            .FirstOrDefaultAsync(q => q.QuizID == quizId, ct)
            ?? throw new NotFoundException(nameof(Quiz), quizId);

        var isOwner = quiz.Course.InstructorID == userId;
        var isEnrolled = await _unitOfWork.Repository<Enrollment>()
            .AnyAsync(e => e.UserID == userId && e.CourseID == quiz.CourseID && e.Status != EnrollmentStatus.Revoked, ct);

        if (!isOwner && !isEnrolled)
            throw new ForbiddenException("You must be enrolled in the course to view this quiz.");

        return ToDto(quiz, includeAnswers: isOwner);
    }

    public async Task<StartAttemptResponseDto> StartAttemptAsync(int userId, int quizId, CancellationToken ct = default)
    {
        var quiz = await _unitOfWork.Repository<Quiz>()
            .Query()
            .AsNoTracking()
            .Include(q => q.Questions)
            .FirstOrDefaultAsync(q => q.QuizID == quizId, ct)
            ?? throw new NotFoundException(nameof(Quiz), quizId);

        var isEnrolled = await _unitOfWork.Repository<Enrollment>()
            .AnyAsync(e => e.UserID == userId && e.CourseID == quiz.CourseID && e.Status != EnrollmentStatus.Revoked, ct);
        if (!isEnrolled)
            throw new ForbiddenException("You must be enrolled in the course to take this quiz.");

        if (quiz.Questions.Count == 0)
            throw new BadRequestException("This quiz has no questions yet.");

        var usedAttempts = await _unitOfWork.Repository<QuizAttempt>()
            .CountAsync(a => a.UserID == userId && a.QuizID == quizId, ct);
        if (usedAttempts >= quiz.MaxAttempts)
            throw new ConflictException($"You have used all {quiz.MaxAttempts} attempts for this quiz.");

        var attempt = new QuizAttempt
        {
            UserID = userId,
            QuizID = quizId,
            AttemptNumber = (byte)(usedAttempts + 1),
            StartedAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<QuizAttempt>().AddAsync(attempt, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return new StartAttemptResponseDto
        {
            AttemptID = attempt.AttemptID,
            QuizID = quizId,
            AttemptNumber = attempt.AttemptNumber,
            MaxAttempts = quiz.MaxAttempts,
            Questions = quiz.Questions
                .OrderBy(q => q.QuestionID)
                .Select(q => ToDto(q, includeAnswer: false))
                .ToList()
        };
    }

    public async Task<AttemptResultDto> SubmitAttemptAsync(int userId, int attemptId, SubmitAttemptDto request, CancellationToken ct = default)
    {
        var attempt = await _unitOfWork.Repository<QuizAttempt>()
            .Query()
            .Include(a => a.Quiz)
            .ThenInclude(q => q.Questions)
            .FirstOrDefaultAsync(a => a.AttemptID == attemptId, ct)
            ?? throw new NotFoundException(nameof(QuizAttempt), attemptId);

        if (attempt.UserID != userId)
            throw new ForbiddenException("You can only submit your own attempts.");

        if (attempt.SubmittedAt is not null)
            throw new ConflictException("This attempt has already been submitted.");

        var earned = 0;
        var total = 0;
        foreach (var question in attempt.Quiz.Questions)
        {
            total += question.Points;
            if (request.Answers.TryGetValue(question.QuestionID, out var answer) &&
                string.Equals(answer.Trim(), question.CorrectOption, StringComparison.OrdinalIgnoreCase))
            {
                earned += question.Points;
            }
        }

        var score = total == 0
            ? 0m
            : Math.Round(earned * 100m / total, 2, MidpointRounding.AwayFromZero);
        var isPassed = score >= attempt.Quiz.PassingScore;

        attempt.Score = score;
        attempt.IsPassed = isPassed;
        attempt.SubmittedAt = DateTime.UtcNow;

        var xpAwarded = 0;
        List<string> newBadges = new();
        if (isPassed)
        {
            var student = await _unitOfWork.Repository<Student>()
                .FirstOrDefaultAsync(s => s.UserID == userId, ct);
            if (student is not null)
            {
                student.TotalXP += GamificationRules.QuizPassXp;
                xpAwarded = GamificationRules.QuizPassXp;
                _unitOfWork.Repository<Student>().Update(student);
            }
            newBadges = await _badges.AwardEligibleBadgesAsync(userId, ct);
        }

        _unitOfWork.Repository<QuizAttempt>().Update(attempt);
        await _unitOfWork.SaveChangesAsync(ct);

        return new AttemptResultDto
        {
            AttemptID = attempt.AttemptID,
            QuizID = attempt.QuizID,
            AttemptNumber = attempt.AttemptNumber,
            Score = score,
            IsPassed = isPassed,
            EarnedPoints = earned,
            TotalPoints = total,
            XpAwarded = xpAwarded,
            NewBadges = newBadges
        };
    }

    public async Task<IReadOnlyList<AttemptSummaryDto>> GetMyAttemptsAsync(int userId, int quizId, CancellationToken ct = default)
    {
        var quizExists = await _unitOfWork.Repository<Quiz>().AnyAsync(q => q.QuizID == quizId, ct);
        if (!quizExists)
            throw new NotFoundException(nameof(Quiz), quizId);

        return await _unitOfWork.Repository<QuizAttempt>()
            .Query()
            .AsNoTracking()
            .Where(a => a.UserID == userId && a.QuizID == quizId)
            .OrderByDescending(a => a.AttemptNumber)
            .Select(a => new AttemptSummaryDto
            {
                AttemptID = a.AttemptID,
                QuizID = a.QuizID,
                QuizTitle = a.Quiz.Title,
                AttemptNumber = a.AttemptNumber,
                Score = a.Score,
                IsPassed = a.IsPassed,
                StartedAt = a.StartedAt,
                SubmittedAt = a.SubmittedAt
            })
            .ToListAsync(ct);
    }

    // ---------- Helpers ----------

    private async Task<Course> GetOwnedCourseAsync(int instructorId, int courseId, CancellationToken ct)
    {
        var course = await _unitOfWork.Repository<Course>()
            .FirstOrDefaultAsync(c => c.CourseID == courseId, ct)
            ?? throw new NotFoundException(nameof(Course), courseId);

        if (course.InstructorID != instructorId)
            throw new ForbiddenException("You can only manage quizzes in your own courses.");

        return course;
    }

    private async Task<Quiz> GetOwnedQuizAsync(int instructorId, int quizId, CancellationToken ct)
    {
        var quiz = await _unitOfWork.Repository<Quiz>()
            .Query()
            .Include(q => q.Course)
            .FirstOrDefaultAsync(q => q.QuizID == quizId, ct)
            ?? throw new NotFoundException(nameof(Quiz), quizId);

        if (quiz.Course.InstructorID != instructorId)
            throw new ForbiddenException("You can only manage quizzes in your own courses.");

        return quiz;
    }

    private async Task<Question> GetOwnedQuestionAsync(int instructorId, int questionId, CancellationToken ct)
    {
        var question = await _unitOfWork.Repository<Question>()
            .Query()
            .Include(q => q.Quiz)
            .ThenInclude(qz => qz.Course)
            .FirstOrDefaultAsync(q => q.QuestionID == questionId, ct)
            ?? throw new NotFoundException(nameof(Question), questionId);

        if (question.Quiz.Course.InstructorID != instructorId)
            throw new ForbiddenException("You can only manage questions in your own courses.");

        return question;
    }

    private async Task EnsureSectionBelongsToCourseAsync(int courseId, int sectionId, CancellationToken ct)
    {
        var belongs = await _unitOfWork.Repository<Section>()
            .AnyAsync(s => s.SectionID == sectionId && s.CourseID == courseId, ct);
        if (!belongs)
            throw new BadRequestException($"Section ({sectionId}) does not belong to course ({courseId}).");
    }

    private static QuizDto ToDto(Quiz quiz, bool includeAnswers) => new()
    {
        QuizID = quiz.QuizID,
        Title = quiz.Title,
        PassingScore = quiz.PassingScore,
        MaxAttempts = quiz.MaxAttempts,
        CourseID = quiz.CourseID,
        SectionID = quiz.SectionID,
        QuestionCount = quiz.Questions?.Count ?? 0,
        Questions = (quiz.Questions ?? Enumerable.Empty<Question>())
            .OrderBy(q => q.QuestionID)
            .Select(q => ToDto(q, includeAnswers))
            .ToList()
    };

    private static QuestionDto ToDto(Question question, bool includeAnswer) => new()
    {
        QuestionID = question.QuestionID,
        QuestionText = question.QuestionText,
        OptionA = question.OptionA,
        OptionB = question.OptionB,
        OptionC = question.OptionC,
        OptionD = question.OptionD,
        Points = question.Points,
        CorrectOption = includeAnswer ? question.CorrectOption : null
    };
}
