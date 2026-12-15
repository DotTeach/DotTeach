using System.ComponentModel.DataAnnotations;
using DotTeach.Domain.Enums;

namespace DotTeach.Application.DTOs.Courses;

public class CourseCreateDto
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(10000)]
    public string Description { get; set; } = string.Empty;

    [Range(0, 10000000)]
    public decimal Price { get; set; }

    [EnumDataType(typeof(DifficultyLevel))]
    public DifficultyLevel DifficultyLevel { get; set; }

    [Required, MaxLength(100)]
    public string Language { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string ThumbnailUrl { get; set; } = string.Empty;

    [Range(1, short.MaxValue)]
    public short CategoryID { get; set; }
}

public class CourseUpdateDto : CourseCreateDto
{
}

public class CourseDto
{
    public int CourseID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public DifficultyLevel DifficultyLevel { get; set; }
    public string Language { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
    public CourseStatus Status { get; set; }
    public short CategoryID { get; set; }
    public int InstructorID { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class SectionCreateDto
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Range(1, short.MaxValue)]
    public short OrderIndex { get; set; }
}

public class SectionUpdateDto : SectionCreateDto
{
}

public class SectionDto
{
    public int SectionID { get; set; }
    public string Title { get; set; } = string.Empty;
    public short OrderIndex { get; set; }
    public int CourseID { get; set; }
}

public class LessonCreateDto
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(1000)]
    public string VideoUrl { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int DurationInSeconds { get; set; }

    public bool IsFreePreview { get; set; }

    [Range(1, short.MaxValue)]
    public short OrderIndex { get; set; }
}

public class LessonUpdateDto : LessonCreateDto
{
}

public class LessonDto
{
    public int LessonID { get; set; }
    public string Title { get; set; } = string.Empty;
    public string VideoUrl { get; set; } = string.Empty;
    public int DurationInSeconds { get; set; }
    public bool IsFreePreview { get; set; }
    public short OrderIndex { get; set; }
    public int SectionID { get; set; }
}
