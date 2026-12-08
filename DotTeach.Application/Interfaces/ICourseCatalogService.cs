using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Courses;

namespace DotTeach.Application.Interfaces;

public interface ICourseCatalogService
{
    Task<PagedResult<CourseCatalogItemDto>> GetCatalogAsync(CourseCatalogFilterDto filter, CancellationToken ct = default);
    Task<CourseCatalogDetailsDto> GetDetailsAsync(int courseId, int? viewerUserId, bool isAdmin, CancellationToken ct = default);
}
