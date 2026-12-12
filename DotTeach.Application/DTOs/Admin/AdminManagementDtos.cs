using DotTeach.Domain.Enums;

namespace DotTeach.Application.DTOs.Admin;

public class AdminUserListItemDto
{
    public int UserID { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole UserRole { get; set; }
    public bool IsBlocked { get; set; }
    public bool IsSoftDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminUserDetailsDto : AdminUserListItemDto
{
    public string PhoneNumber { get; set; } = string.Empty;
    public string Headline { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public int EnrollmentCount { get; set; }
    public int CourseCount { get; set; }
}

public class AdminDashboardStatsDto
{
    public int TotalUsers { get; set; }
    public int TotalStudents { get; set; }
    public int TotalInstructors { get; set; }
    public int TotalCourses { get; set; }
    public int DraftCourses { get; set; }
    public int PendingCourses { get; set; }
    public int ApprovedCourses { get; set; }
    public int RejectedCourses { get; set; }
    public int TotalEnrollments { get; set; }
    public decimal TotalPlatformRevenue { get; set; }
}
