using DotTeach.Application.DTOs.Instructor;

namespace DotTeach.Application.Interfaces;

public interface IInstructorDashboardService
{
    Task<IReadOnlyList<InstructorCourseSummaryDto>> GetMyCoursesAsync(int instructorId, CancellationToken ct = default);
    Task<IReadOnlyList<InstructorEnrollmentDto>> GetMyEnrollmentsAsync(int instructorId, CancellationToken ct = default);
    Task<InstructorDashboardStatsDto> GetStatsAsync(int instructorId, CancellationToken ct = default);
}
