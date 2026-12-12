using DotTeach.API.Extensions;
using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Learning;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api")]
public class QuizzesController : ControllerBase
{
    private readonly IQuizService _quizzes;

    public QuizzesController(IQuizService quizzes) => _quizzes = quizzes;

    // ---------- Instructor management ----------

    [HttpPost("courses/{courseId:int}/quizzes")]
    [Authorize(Roles = "Instructor")]
    public async Task<ActionResult<ApiResponse<QuizDto>>> Create(int courseId, [FromBody] CreateQuizDto request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var quiz = await _quizzes.CreateQuizAsync(userId.Value, courseId, request, ct);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<QuizDto>.Ok(quiz, "Quiz created successfully."));
    }

    [HttpPut("quizzes/{id:int}")]
    [Authorize(Roles = "Instructor")]
    public async Task<ActionResult<ApiResponse<QuizDto>>> Update(int id, [FromBody] UpdateQuizDto request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var quiz = await _quizzes.UpdateQuizAsync(userId.Value, id, request, ct);
        return Ok(ApiResponse<QuizDto>.Ok(quiz, "Quiz updated successfully."));
    }

    [HttpDelete("quizzes/{id:int}")]
    [Authorize(Roles = "Instructor")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        await _quizzes.DeleteQuizAsync(userId.Value, id, ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Quiz deleted successfully."));
    }

    [HttpPost("quizzes/{quizId:int}/questions")]
    [Authorize(Roles = "Instructor")]
    public async Task<ActionResult<ApiResponse<QuestionDto>>> AddQuestion(int quizId, [FromBody] CreateQuestionDto request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var question = await _quizzes.AddQuestionAsync(userId.Value, quizId, request, ct);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<QuestionDto>.Ok(question, "Question added successfully."));
    }

    [HttpPut("questions/{id:int}")]
    [Authorize(Roles = "Instructor")]
    public async Task<ActionResult<ApiResponse<QuestionDto>>> UpdateQuestion(int id, [FromBody] UpdateQuestionDto request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var question = await _quizzes.UpdateQuestionAsync(userId.Value, id, request, ct);
        return Ok(ApiResponse<QuestionDto>.Ok(question, "Question updated successfully."));
    }

    [HttpDelete("questions/{id:int}")]
    [Authorize(Roles = "Instructor")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteQuestion(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        await _quizzes.DeleteQuestionAsync(userId.Value, id, ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Question deleted successfully."));
    }

    // ---------- Taking quizzes ----------

    [HttpGet("quizzes/{id:int}")]
    [Authorize(Roles = "Student,Instructor,Admin,SuperAdmin")]
    public async Task<ActionResult<ApiResponse<QuizDto>>> Get(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var quiz = await _quizzes.GetQuizForStudentAsync(userId.Value, id, ct);
        return Ok(ApiResponse<QuizDto>.Ok(quiz, "Quiz retrieved successfully."));
    }

    [HttpPost("quizzes/{id:int}/attempts")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<ApiResponse<StartAttemptResponseDto>>> StartAttempt(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var attempt = await _quizzes.StartAttemptAsync(userId.Value, id, ct);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<StartAttemptResponseDto>.Ok(attempt, "Attempt started successfully."));
    }

    [HttpPost("attempts/{id:int}/submit")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<ApiResponse<AttemptResultDto>>> SubmitAttempt(int id, [FromBody] SubmitAttemptDto request, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var result = await _quizzes.SubmitAttemptAsync(userId.Value, id, request, ct);
        return Ok(ApiResponse<AttemptResultDto>.Ok(result, "Attempt submitted successfully."));
    }

    [HttpGet("quizzes/{id:int}/attempts/my")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AttemptSummaryDto>>>> MyAttempts(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var attempts = await _quizzes.GetMyAttemptsAsync(userId.Value, id, ct);
        return Ok(ApiResponse<IReadOnlyList<AttemptSummaryDto>>.Ok(attempts, "Attempts retrieved successfully."));
    }
}
