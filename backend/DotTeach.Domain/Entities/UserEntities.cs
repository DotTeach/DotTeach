using DotTeach.Domain.Enums;

namespace DotTeach.Domain.Entities;

public abstract class User
{
    public int UserID { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string ProfileImage { get; set; } = string.Empty;
    public string Headline { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public UserRole UserRole { get; set; }
    public bool IsBlocked { get; set; }
    public bool IsSoftDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<LessonProgress> LessonProgresses { get; set; } = new List<LessonProgress>();
    public ICollection<QuizAttempt> QuizAttempts { get; set; } = new List<QuizAttempt>();
    public ICollection<Wishlist> Wishlists { get; set; } = new List<Wishlist>();
    public ICollection<UserBadge> UserBadges { get; set; } = new List<UserBadge>();
    public ICollection<LessonComment> LessonComments { get; set; } = new List<LessonComment>();
}

public class Student : User
{
    public short StreakCount { get; set; }
    public int TotalXP { get; set; }
}

public class Instructor : User
{
    public string BankDetails { get; set; } = string.Empty;
    public decimal InstructorSharePercentage { get; set; }

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public class Admin : User
{
    public string Department { get; set; } = string.Empty;
    public string AdminLevel { get; set; } = string.Empty;

    public ICollection<Course> ReviewedCourses { get; set; } = new List<Course>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}