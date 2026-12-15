using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Learning;

namespace DotTeach.Application.Interfaces;

public interface IProgressService
{
    Task<ServiceResult<ProgressResponseDto>> UpdateProgressAsync(int userId, int lessonId, UpdateProgressRequestDto request, CancellationToken ct = default);
    Task<IReadOnlyList<MyCourseDto>> GetMyCoursesAsync(int userId, CancellationToken ct = default);
}

public interface ICourseCompletionService
{
    Task<CourseCompletionResult> CheckAndCompleteAsync(int userId, int courseId, CancellationToken ct = default);
}

public interface IBadgeService
{
    Task<List<string>> AwardEligibleBadgesAsync(int userId, CancellationToken ct = default);
    Task<IReadOnlyList<BadgeDto>> GetMyBadgesAsync(int userId, CancellationToken ct = default);
}

public interface ICertificateService
{
    Task<ServiceResult<CertificateFileDto>> GenerateAsync(int enrollmentId, int userId, CancellationToken ct = default);
}