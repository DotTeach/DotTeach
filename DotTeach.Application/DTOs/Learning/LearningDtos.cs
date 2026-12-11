using System.ComponentModel.DataAnnotations;

namespace DotTeach.Application.DTOs.Learning;

public class UpdateProgressRequestDto
{
    [Range(0, int.MaxValue)] public int LastVideoPositionSeconds { get; set; }
    public bool IsCompleted { get; set; }
}

public class ProgressResponseDto
{
    public int LessonID { get; set; }
    public bool IsCompleted { get; set; }
    public int LastVideoPositionSeconds { get; set; }
    public int XpAwarded { get; set; }
    public int? TotalXP { get; set; }
    public short? StreakCount { get; set; }
    public bool CourseCompleted { get; set; }
    public string? CertificateCode { get; set; }
    public List<string> NewBadges { get; set; } = new();
}

public class MyCourseDto
{
    public int EnrollmentID { get; set; }
    public int CourseID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
    public string InstructorName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime EnrolledAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? CertificateCode { get; set; }
    public int TotalLessons { get; set; }
    public int CompletedLessons { get; set; }
    public double ProgressPercent { get; set; }
}

public class BadgeDto
{
    public short BadgeID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IconUrl { get; set; } = string.Empty;
    public DateTime AwardedAt { get; set; }
}

public class CourseCompletionResult
{
    public bool Completed { get; set; }
    public string? CertificateCode { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public int XpAwarded { get; set; }
    public List<string> NewBadgeTitles { get; set; } = new();
}

public class CertificateFileDto
{
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public string FileName { get; set; } = string.Empty;
}