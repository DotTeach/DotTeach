using DotTeach.Application.DTOs.Categories;

namespace DotTeach.Application.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default);
    Task<CategoryDto> CreateAsync(CategoryCreateDto request, CancellationToken ct = default);
    Task<CategoryDto> UpdateAsync(short id, CategoryUpdateDto request, CancellationToken ct = default);
    Task DeleteAsync(short id, CancellationToken ct = default);
}
