namespace DotTeach.Domain.Entities;

public class LessonProgress
{
    public int UserID { get; set; }
    public int LessonID { get; set; }
    public bool IsCompleted { get; set; }
    public int LastVideoPositionSeconds { get; set; }
    public DateTime LastAccessedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public Lesson Lesson { get; set; } = null!;
}

public class Quiz
{
    public int QuizID { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal PassingScore { get; set; }
    public byte MaxAttempts { get; set; } = 3;
    public int CourseID { get; set; }
    public int? SectionID { get; set; }

    public Course Course { get; set; } = null!;
    public Section? Section { get; set; }
    public ICollection<Question> Questions { get; set; } = new List<Question>();
    public ICollection<QuizAttempt> QuizAttempts { get; set; } = new List<QuizAttempt>();
}

public class Question
{
    public int QuestionID { get; set; }
    public int QuizID { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string OptionA { get; set; } = string.Empty;
    public string OptionB { get; set; } = string.Empty;
    public string OptionC { get; set; } = string.Empty;
    public string OptionD { get; set; } = string.Empty;
    public string CorrectOption { get; set; } = string.Empty;
    public short Points { get; set; } = 1;

    public Quiz Quiz { get; set; } = null!;
}

public class QuizAttempt
{
    public int AttemptID { get; set; }
    public int UserID { get; set; }
    public int QuizID { get; set; }
    public byte AttemptNumber { get; set; }
    public decimal Score { get; set; }
    public bool IsPassed { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAt { get; set; }

    public User User { get; set; } = null!;
    public Quiz Quiz { get; set; } = null!;
}

public class LessonComment
{
    public int CommentID { get; set; }
    public int LessonID { get; set; }
    public int UserID { get; set; }
    public int? ParentCommentID { get; set; }
    public string CommentText { get; set; } = string.Empty;
    public bool IsResolved { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Lesson Lesson { get; set; } = null!;
    public User User { get; set; } = null!;
    public LessonComment? ParentComment { get; set; }
    public ICollection<LessonComment> Replies { get; set; } = new List<LessonComment>();
}