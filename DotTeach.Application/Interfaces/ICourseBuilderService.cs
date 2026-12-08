using DotTeach.Application.DTOs.Courses;

namespace DotTeach.Application.Interfaces;

public interface ICourseBuilderService
{
    Task<CourseDto> CreateCourseAsync(int instructorId, CourseCreateDto request, CancellationToken ct = default);
    Task<CourseDto> UpdateCourseAsync(int instructorId, int courseId, CourseUpdateDto request, CancellationToken ct = default);
    Task DeleteCourseAsync(int instructorId, int courseId, CancellationToken ct = default);
    Task<SectionDto> AddSectionAsync(int instructorId, int courseId, SectionCreateDto request, CancellationToken ct = default);
    Task<SectionDto> UpdateSectionAsync(int instructorId, int sectionId, SectionUpdateDto request, CancellationToken ct = default);
    Task DeleteSectionAsync(int instructorId, int sectionId, CancellationToken ct = default);
    Task<LessonDto> AddLessonAsync(int instructorId, int sectionId, LessonCreateDto request, CancellationToken ct = default);
    Task<LessonDto> UpdateLessonAsync(int instructorId, int lessonId, LessonUpdateDto request, CancellationToken ct = default);
    Task DeleteLessonAsync(int instructorId, int lessonId, CancellationToken ct = default);
}
