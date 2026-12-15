using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineMarket.API.Common;
using OnlineMarket.Application.DTOs.Categories;
using OnlineMarket.Application.Services;
using OnlineMarket.Domain.Enums;

namespace OnlineMarket.API.Controllers;

public class CategoriesController : ApiControllerBase
{
    private readonly ICategoryService _categories;
    public CategoriesController(ICategoryService categories) => _categories = categories;

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => FromResult(await _categories.ListAsync(ct));

    [HttpGet("tree")]
    public async Task<IActionResult> Tree(CancellationToken ct) => FromResult(await _categories.GetTreeAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => FromResult(await _categories.GetAsync(id, ct));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost]
    public async Task<IActionResult> Create(CreateCategoryDto dto, CancellationToken ct)
        => FromResult(await _categories.CreateAsync(dto, ct));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateCategoryDto dto, CancellationToken ct)
        => FromResult(await _categories.UpdateAsync(id, dto, ct));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => FromResult(await _categories.DeleteAsync(id, ct));
}
