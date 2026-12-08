using DotTeach.Application.Common.Models;
using DotTeach.Application.DTOs.Categories;
using DotTeach.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DotTeach.API.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryDto>>>> GetAll(CancellationToken ct)
    {
        var categories = await _categoryService.GetAllAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<CategoryDto>>.Ok(categories, "Categories retrieved successfully."));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Create(
        [FromBody] CategoryCreateDto request,
        CancellationToken ct)
    {
        var category = await _categoryService.CreateAsync(request, ct);
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<CategoryDto>.Ok(category, "Category created successfully."));
    }

    [HttpPut("{id:short}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Update(
        short id,
        [FromBody] CategoryUpdateDto request,
        CancellationToken ct)
    {
        var category = await _categoryService.UpdateAsync(id, request, ct);
        return Ok(ApiResponse<CategoryDto>.Ok(category, "Category updated successfully."));
    }

    [HttpDelete("{id:short}")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(short id, CancellationToken ct)
    {
        await _categoryService.DeleteAsync(id, ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Category deleted successfully."));
    }
}
