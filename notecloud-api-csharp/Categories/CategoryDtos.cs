using System.ComponentModel.DataAnnotations;

namespace NoteCloud.Categories;

public record CategoryRequest([Required, MaxLength(100)] string Name);

public record CategoryUpdateRequest([MinLength(1), MaxLength(100)] string? Name);

public record CategoryResponse(Guid Id, string Name);

public record CategoryListResponse(IEnumerable<CategoryResponse> Categories);

public static class CategoryMappings
{
    public static CategoryResponse ToResponse(this Category category) => new(category.Id, category.Name);
}
