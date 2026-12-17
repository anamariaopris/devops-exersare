using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NoteCloud.Security;

namespace NoteCloud.Categories;

[ApiController]
[Route("api/v1/categories")]
public class CategoriesController(CategoryService service) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.ReadCategory)]
    public Task<CategoryListResponse> GetAll(CancellationToken cancellationToken) =>
        service.GetAllAsync(cancellationToken);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.ReadCategory)]
    public Task<CategoryResponse> GetById(Guid id, CancellationToken cancellationToken) =>
        service.GetByIdAsync(id, cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.WriteCategory)]
    public async Task<ActionResult<CategoryResponse>> Create(CategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, category);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.WriteCategory)]
    public Task<CategoryResponse> Update(Guid id, CategoryUpdateRequest request, CancellationToken cancellationToken) =>
        service.UpdateAsync(id, request, cancellationToken);

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.WriteCategory)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(id, cancellationToken);
        return Ok(new { message = "Deleted" });
    }
}
