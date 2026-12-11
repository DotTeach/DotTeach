using DotTeach.Application.DTOs.Courses;

namespace DotTeach.Application.Interfaces;

public interface ICourseWorkflowService
{
    Task SubmitAsync(int instructorId, int courseId, CancellationToken ct = default);
    Task<IReadOnlyList<CourseReviewDto>> GetPendingAsync(CancellationToken ct = default);
    Task ApproveAsync(int adminId, int courseId, string? ipAddress, CancellationToken ct = default);
    Task RejectAsync(int adminId, int courseId, string rejectionReason, string? ipAddress, CancellationToken ct = default);
}
