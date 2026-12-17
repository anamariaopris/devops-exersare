using Microsoft.EntityFrameworkCore;
using NoteCloud.Data;
using NoteCloud.Errors;

namespace NoteCloud.Categories;

public class CategoryService(AppDbContext db)
{
    public async Task<CategoryListResponse> GetAllAsync(CancellationToken cancellationToken)
    {
        var categories = await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);
        return new CategoryListResponse(categories.Select(c => c.ToResponse()));
    }

    public async Task<CategoryResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        (await FindAsync(id, cancellationToken)).ToResponse();

    public async Task<CategoryResponse> CreateAsync(CategoryRequest request, CancellationToken cancellationToken)
    {
        var name = NormalizeName(request.Name);
        await EnsureNameIsFreeAsync(name, cancellationToken);
        var category = new Category { Name = name };
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return category.ToResponse();
    }

    public async Task<CategoryResponse> UpdateAsync(Guid id, CategoryUpdateRequest request, CancellationToken cancellationToken)
    {
        var category = await FindAsync(id, cancellationToken);
        if (request.Name is not null)
        {
            var name = NormalizeName(request.Name);
            if (name != category.Name)
            {
                await EnsureNameIsFreeAsync(name, cancellationToken);
                category.Name = name;
            }
        }
        await db.SaveChangesAsync(cancellationToken);
        return category.ToResponse();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var category = await FindAsync(id, cancellationToken);
        if (await db.Notes.AnyAsync(n => n.CategoryId == id, cancellationToken))
        {
            throw new ConflictException($"Category {category.Name} still has notes; reassign or delete them first");
        }
        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Category> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
        ?? throw new NotFoundException($"Category not found with id {id}");

    private async Task EnsureNameIsFreeAsync(string name, CancellationToken cancellationToken)
    {
        if (await db.Categories.AnyAsync(c => c.Name == name, cancellationToken))
        {
            throw new ConflictException($"Category already exists: {name}");
        }
    }

    private static string NormalizeName(string name) => name.Trim().ToLowerInvariant();
}
