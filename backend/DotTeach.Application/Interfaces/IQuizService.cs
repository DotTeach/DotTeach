using DotTeach.Application.DTOs.Learning;

namespace DotTeach.Application.Interfaces;

public interface IQuizService
{
    // Instructor management
    Task<QuizDto> CreateQuizAsync(int instructorId, int courseId, CreateQuizDto request, CancellationToken ct = default);
    Task<QuizDto> UpdateQuizAsync(int instructorId, int quizId, UpdateQuizDto request, CancellationToken ct = default);
    Task DeleteQuizAsync(int instructorId, int quizId, CancellationToken ct = default);
    Task<QuestionDto> AddQuestionAsync(int instructorId, int quizId, CreateQuestionDto request, CancellationToken ct = default);
    Task<QuestionDto> UpdateQuestionAsync(int instructorId, int questionId, UpdateQuestionDto request, CancellationToken ct = default);
    Task DeleteQuestionAsync(int instructorId, int questionId, CancellationToken ct = default);

    // Taking quizzes
    Task<QuizDto> GetQuizForStudentAsync(int userId, int quizId, CancellationToken ct = default);
    Task<StartAttemptResponseDto> StartAttemptAsync(int userId, int quizId, CancellationToken ct = default);
    Task<AttemptResultDto> SubmitAttemptAsync(int userId, int attemptId, SubmitAttemptDto request, CancellationToken ct = default);
    Task<IReadOnlyList<AttemptSummaryDto>> GetMyAttemptsAsync(int userId, int quizId, CancellationToken ct = default);
}
