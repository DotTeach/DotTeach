using DotTeach.Domain.Enums;

namespace DotTeach.Domain.Entities;

public class Category
{
    public short CategoryID { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public short? ParentCategoryID { get; set; }

    public Category? ParentCategory { get; set; }
    public ICollection<Category> SubCategories { get; set; } = new List<Category>();
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public class Course
{
    public int CourseID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public DifficultyLevel DifficultyLevel { get; set; }
    public string Language { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
    public CourseStatus Status { get; set; } = CourseStatus.Draft;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PublishedAt { get; set; }
    public int? ReviewedBy { get; set; }
    public string? RejectionReason { get; set; }
    public short CategoryID { get; set; }
    public int InstructorID { get; set; }

    public Category Category { get; set; } = null!;
    public Instructor Instructor { get; set; } = null!;
    public Admin? Reviewer { get; set; }

    public ICollection<Section> Sections { get; set; } = new List<Section>();
    public ICollection<Coupon> Coupons { get; set; } = new List<Coupon>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<Wishlist> Wishlists { get; set; } = new List<Wishlist>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Quiz> Quizzes { get; set; } = new List<Quiz>();
}

public class Section
{
    public int SectionID { get; set; }
    public string Title { get; set; } = string.Empty;
    public short OrderIndex { get; set; }
    public int CourseID { get; set; }

    public Course Course { get; set; } = null!;
    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
    public ICollection<Quiz> Quizzes { get; set; } = new List<Quiz>();
}

public class Lesson
{
    public int LessonID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string VideoUrl { get; set; } = string.Empty;
    public int DurationInSeconds { get; set; }
    public bool IsFreePreview { get; set; }
    public short OrderIndex { get; set; }
    public int SectionID { get; set; }

    public Section Section { get; set; } = null!;
    public ICollection<LessonProgress> LessonProgresses { get; set; } = new List<LessonProgress>();
    public ICollection<LessonComment> LessonComments { get; set; } = new List<LessonComment>();
}