using System.ComponentModel.DataAnnotations;

namespace DotTeach.Application.DTOs.Categories;

public class CategoryCreateDto
{
    [Required, MaxLength(150)]
    public string CategoryName { get; set; } = string.Empty;

    public short? ParentCategoryID { get; set; }
}

public class CategoryUpdateDto
{
    [Required, MaxLength(150)]
    public string CategoryName { get; set; } = string.Empty;

    public short? ParentCategoryID { get; set; }
}

public class CategoryDto
{
    public short CategoryID { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public short? ParentCategoryID { get; set; }
    public IReadOnlyList<CategoryDto> SubCategories { get; set; } = Array.Empty<CategoryDto>();
}
