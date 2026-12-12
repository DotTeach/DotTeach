using DotTeach.Domain.Enums;

namespace DotTeach.Application.DTOs.Instructor;

public class InstructorCourseSummaryDto
{
    public int CourseID { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public CourseStatus Status { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int EnrollmentCount { get; set; }
    public decimal AverageRating { get; set; }

    public string? RejectionReason { get; set; }
}

public class InstructorEnrollmentDto
{
    public int EnrollmentID { get; set; }
    public int CourseID { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public int StudentID { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudentEmail { get; set; } = string.Empty;
    public DateTime EnrolledAt { get; set; }
    public EnrollmentStatus Status { get; set; }
    public decimal ProgressPercentage { get; set; }
}

public class InstructorDashboardStatsDto
{
    public int TotalCourses { get; set; }
    public int TotalEnrolledStudents { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalEarnings { get; set; }
    public decimal AverageRating { get; set; }

}
