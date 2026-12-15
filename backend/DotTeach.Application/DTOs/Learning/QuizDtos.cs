using System.ComponentModel.DataAnnotations;

namespace DotTeach.Application.DTOs.Learning;

public class CreateQuizDto
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Range(0, 100)]
    public decimal PassingScore { get; set; } = 50;

    [Range(1, 10)]
    public byte MaxAttempts { get; set; } = 3;

    public int? SectionID { get; set; }
}

public class UpdateQuizDto
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Range(0, 100)]
    public decimal PassingScore { get; set; } = 50;

    [Range(1, 10)]
    public byte MaxAttempts { get; set; } = 3;

    public int? SectionID { get; set; }
}

public class QuizDto
{
    public int QuizID { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal PassingScore { get; set; }
    public byte MaxAttempts { get; set; }
    public int CourseID { get; set; }
    public int? SectionID { get; set; }
    public int QuestionCount { get; set; }
    public int UsedAttempts { get; set; }
    public List<QuestionDto> Questions { get; set; } = new();
}

public class CreateQuestionDto
{
    [Required]
    [MaxLength(1000)]
    public string QuestionText { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string OptionA { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string OptionB { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string OptionC { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string OptionD { get; set; } = string.Empty;

    [RegularExpression("^[A-D]$", ErrorMessage = "CorrectOption must be A, B, C or D.")]
    public string CorrectOption { get; set; } = string.Empty;

    [Range(1, 100)]
    public short Points { get; set; } = 1;
}

public class UpdateQuestionDto
{
    [Required]
    [MaxLength(1000)]
    public string QuestionText { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string OptionA { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string OptionB { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string OptionC { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    public string OptionD { get; set; } = string.Empty;

    [RegularExpression("^[A-D]$", ErrorMessage = "CorrectOption must be A, B, C or D.")]
    public string CorrectOption { get; set; } = string.Empty;

    [Range(1, 100)]
    public short Points { get; set; } = 1;
}

public class QuestionDto
{
    public int QuestionID { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string OptionA { get; set; } = string.Empty;
    public string OptionB { get; set; } = string.Empty;
    public string OptionC { get; set; } = string.Empty;
    public string OptionD { get; set; } = string.Empty;
    public short Points { get; set; }
    public string? CorrectOption { get; set; }
}

public class StartAttemptResponseDto
{
    public int AttemptID { get; set; }
    public int QuizID { get; set; }
    public byte AttemptNumber { get; set; }
    public byte MaxAttempts { get; set; }
    public List<QuestionDto> Questions { get; set; } = new();
}

public class SubmitAttemptDto
{
    [Required]
    public Dictionary<int, string> Answers { get; set; } = new();
}

public class AttemptResultDto
{
    public int AttemptID { get; set; }
    public int QuizID { get; set; }
    public byte AttemptNumber { get; set; }
    public decimal Score { get; set; }
    public bool IsPassed { get; set; }
    public int EarnedPoints { get; set; }
    public int TotalPoints { get; set; }
    public int XpAwarded { get; set; }
    public List<string> NewBadges { get; set; } = new();
}

public class AttemptSummaryDto
{
    public int AttemptID { get; set; }
    public int QuizID { get; set; }
    public string QuizTitle { get; set; } = string.Empty;
    public byte AttemptNumber { get; set; }
    public decimal Score { get; set; }
    public bool IsPassed { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
}
