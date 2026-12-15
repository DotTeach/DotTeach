using System.ComponentModel.DataAnnotations;
using DotTeach.Domain.Enums;

namespace DotTeach.Application.DTOs.Courses;

public class CourseRejectionDto
{
    [Required, MaxLength(2000)]
    public string RejectionReason { get; set; } = string.Empty;
}

public class CourseReviewDto
{
    public int CourseID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public DifficultyLevel DifficultyLevel { get; set; }
    public string Language { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
    public short CategoryID { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int InstructorID { get; set; }
    public string InstructorName { get; set; } = string.Empty;
    public string InstructorEmail { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
}

public class CourseCatalogItemDto
{
    public int CourseID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public DifficultyLevel DifficultyLevel { get; set; }
    public string Language { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
    public short CategoryID { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int InstructorID { get; set; }
    public string InstructorName { get; set; } = string.Empty;
    public DateTime PublishedAt { get; set; }
}

public class CourseCatalogDetailsDto : CourseCatalogItemDto
{
    public IReadOnlyList<CourseCatalogSectionDto> Sections { get; set; } = Array.Empty<CourseCatalogSectionDto>();
}

public class CourseCatalogSectionDto
{
    public int SectionID { get; set; }
    public string Title { get; set; } = string.Empty;
    public short OrderIndex { get; set; }
    public IReadOnlyList<CourseCatalogLessonDto> Lessons { get; set; } = Array.Empty<CourseCatalogLessonDto>();
}

public class CourseCatalogLessonDto
{
    public int LessonID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? VideoUrl { get; set; }
    public int DurationInSeconds { get; set; }
    public bool IsFreePreview { get; set; }
    public short OrderIndex { get; set; }
}

public class CourseCatalogFilterDto
{
    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    [MaxLength(200)]
    public string? Search { get; set; }

    [Range(0, 10000000)]
    public decimal? MinPrice { get; set; }

    [Range(0, 10000000)]
    public decimal? MaxPrice { get; set; }

    public bool? IsFree { get; set; }

    [MaxLength(100)]
    public string? Language { get; set; }

    [EnumDataType(typeof(DifficultyLevel))]
    public DifficultyLevel? DifficultyLevel { get; set; }

    [Range(1, short.MaxValue)]
    public short? CategoryID { get; set; }
}
