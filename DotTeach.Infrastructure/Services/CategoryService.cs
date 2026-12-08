using System.Text;
using DotTeach.Application.DTOs.Categories;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace DotTeach.Infrastructure.Services;

public class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _unitOfWork;

    public CategoryService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default)
    {
        var categories = await _unitOfWork.Repository<Category>()
            .Query()
            .AsNoTracking()
            .Include(c => c.SubCategories)
            .OrderBy(c => c.CategoryName)
            .ToListAsync(ct);

        CategoryDto Map(Category category)
        {
            var subCategories = category.SubCategories
                .OrderBy(c => c.CategoryName)
                .Select(Map)
                .ToList();

            return new CategoryDto
            {
                CategoryID = category.CategoryID,
                CategoryName = category.CategoryName,
                Slug = category.Slug,
                ParentCategoryID = category.ParentCategoryID,
                SubCategories = subCategories
            };
        }

        return categories
            .Where(c => c.ParentCategoryID is null)
            .Select(Map)
            .ToList();
    }

    public async Task<CategoryDto> CreateAsync(CategoryCreateDto request, CancellationToken ct = default)
    {
        var name = request.CategoryName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new BadRequestException("Category name is required.");

        await ValidateParentAsync(request.ParentCategoryID, ct);

        var baseSlug = CreateSlug(name);
        var slug = await EnsureUniqueSlugAsync(baseSlug, ct);
        var category = new Category
        {
            CategoryName = name,
            Slug = slug,
            ParentCategoryID = request.ParentCategoryID
        };

        await _unitOfWork.Repository<Category>().AddAsync(category, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return new CategoryDto
        {
            CategoryID = category.CategoryID,
            CategoryName = category.CategoryName,
            Slug = category.Slug,
            ParentCategoryID = category.ParentCategoryID
        };
    }

    public async Task<CategoryDto> UpdateAsync(short id, CategoryUpdateDto request, CancellationToken ct = default)
    {
        var category = await _unitOfWork.Repository<Category>().GetByIdAsync(id);
        if (category is null)
            throw new NotFoundException(nameof(Category), id);

        var name = request.CategoryName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new BadRequestException("Category name is required.");

        if (request.ParentCategoryID == id)
            throw new BadRequestException("A category cannot be its own parent.");

        await ValidateParentAsync(request.ParentCategoryID, ct);

        if (request.ParentCategoryID.HasValue)
        {
            var descendant = await IsDescendantOfAsync(request.ParentCategoryID.Value, id, ct);
            if (descendant)
                throw new BadRequestException("The selected parent category would create a hierarchy cycle.");
        }

        var nameChanged = !string.Equals(category.CategoryName, name, StringComparison.Ordinal);
        category.CategoryName = name;
        category.ParentCategoryID = request.ParentCategoryID;

        if (nameChanged)
        {
            var baseSlug = CreateSlug(name);
            category.Slug = await EnsureUniqueSlugAsync(baseSlug, ct, id);
        }

        _unitOfWork.Repository<Category>().Update(category);
        await _unitOfWork.SaveChangesAsync(ct);

        return new CategoryDto
        {
            CategoryID = category.CategoryID,
            CategoryName = category.CategoryName,
            Slug = category.Slug,
            ParentCategoryID = category.ParentCategoryID
        };
    }

    public async Task DeleteAsync(short id, CancellationToken ct = default)
    {
        var category = await _unitOfWork.Repository<Category>().GetByIdAsync(id);
        if (category is null)
            throw new NotFoundException(nameof(Category), id);

        var hasSubCategories = await _unitOfWork.Repository<Category>()
            .AnyAsync(c => c.ParentCategoryID == id, ct);
        if (hasSubCategories)
            throw new ConflictException("Category cannot be deleted because it has subcategories.");

        var hasCourses = await _unitOfWork.Repository<Course>()
            .AnyAsync(c => c.CategoryID == id, ct);
        if (hasCourses)
            throw new ConflictException("Category cannot be deleted because it has active courses.");

        _unitOfWork.Repository<Category>().Remove(category);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    private async Task ValidateParentAsync(short? parentId, CancellationToken ct)
    {
        if (!parentId.HasValue)
            return;

        var exists = await _unitOfWork.Repository<Category>()
            .AnyAsync(c => c.CategoryID == parentId.Value, ct);
        if (!exists)
            throw new NotFoundException(nameof(Category), parentId.Value);
    }

    private async Task<bool> IsDescendantOfAsync(short ancestorCandidateId, short rootId, CancellationToken ct)
    {
        var currentId = ancestorCandidateId;
        var visited = new HashSet<short>();

        while (visited.Add(currentId))
        {
            if (currentId == rootId)
                return true;

            var category = await _unitOfWork.Repository<Category>().GetByIdAsync(currentId);
            if (category?.ParentCategoryID is null)
                return false;
            currentId = category.ParentCategoryID.Value;
        }

        return false;
    }

    private async Task<string> EnsureUniqueSlugAsync(string baseSlug, CancellationToken ct, short? excludedId = null)
    {
        var slug = baseSlug;
        var suffix = 2;

        while (await _unitOfWork.Repository<Category>().AnyAsync(
            c => c.Slug == slug && (!excludedId.HasValue || c.CategoryID != excludedId.Value), ct))
        {
            slug = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return slug;
    }

    private static string CreateSlug(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        var builder = new StringBuilder(normalized.Length);
        var pendingSeparator = false;

        foreach (var character in normalized)
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                pendingSeparator = false;
            }
            else if (builder.Length > 0 && !pendingSeparator)
            {
                pendingSeparator = true;
                builder.Append('-');
            }
        }

        var slug = builder.ToString().Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? "category" : slug;
    }
}
