using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using NoteCloud.Data;
using NoteCloud.Errors;
using NoteCloud.Security;

namespace NoteCloud.Notes;

public class NoteService(AppDbContext db)
{
    public async Task<NoteListResponse> GetAllAsync(ClaimsPrincipal user, Guid? categoryId, CancellationToken cancellationToken)
    {
        var query = VisibleNotes(user, Permissions.ReadAnyNote);
        if (categoryId is not null) query = query.Where(n => n.CategoryId == categoryId);
        var notes = await query.AsNoTracking().OrderByDescending(n => n.Date).ToListAsync(cancellationToken);
        return new NoteListResponse(notes.Select(n => n.ToResponse()));
    }

    public async Task<NoteResponse> GetByIdAsync(ClaimsPrincipal user, Guid id, CancellationToken cancellationToken) =>
        (await FindAsync(user, id, Permissions.ReadAnyNote, cancellationToken)).ToResponse();

    public async Task<NoteResponse> CreateAsync(ClaimsPrincipal user, NoteRequest request, CancellationToken cancellationToken)
    {
        var categoryId = request.CategoryId!.Value;
        await EnsureCategoryExistsAsync(categoryId, cancellationToken);

        var note = new Note
        {
            Title = request.Title.Trim(),
            Content = request.Content.Trim(),
            CategoryId = categoryId,
            IsFavorite = request.IsFavorite,
            Date = request.Date ?? DateTime.UtcNow,
            UserId = user.GetUserId()
        };
        if (await db.Notes.AnyAsync(n => n.Title == note.Title && n.CategoryId == note.CategoryId
                && n.Date == note.Date && n.UserId == note.UserId, cancellationToken))
        {
            throw new ConflictException($"Note already exists: {note.Title}");
        }

        db.Notes.Add(note);
        await db.SaveChangesAsync(cancellationToken);
        return note.ToResponse();
    }

    public async Task<NoteResponse> UpdateAsync(ClaimsPrincipal user, Guid id, NoteUpdateRequest request, CancellationToken cancellationToken)
    {
        var note = await FindAsync(user, id, Permissions.WriteAnyNote, cancellationToken);
        if (request.CategoryId is { } categoryId)
        {
            await EnsureCategoryExistsAsync(categoryId, cancellationToken);
            note.CategoryId = categoryId;
        }
        note.Title = request.Title?.Trim() ?? note.Title;
        note.Content = request.Content?.Trim() ?? note.Content;
        note.IsFavorite = request.IsFavorite ?? note.IsFavorite;
        note.Date = request.Date ?? note.Date;

        await db.SaveChangesAsync(cancellationToken);
        return note.ToResponse();
    }

    public async Task DeleteAsync(ClaimsPrincipal user, Guid id, CancellationToken cancellationToken)
    {
        var note = await FindAsync(user, id, Permissions.WriteAnyNote, cancellationToken);
        db.Notes.Remove(note);
        await db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<Note> VisibleNotes(ClaimsPrincipal user, string anyNotePermission)
    {
        if (user.HasPermission(anyNotePermission))
        {
            return db.Notes;
        }

        var userId = user.GetUserId();
        return db.Notes.Where(n => n.UserId == userId);
    }

    private async Task<Note> FindAsync(ClaimsPrincipal user, Guid id, string anyNotePermission, CancellationToken cancellationToken) =>
        await VisibleNotes(user, anyNotePermission).FirstOrDefaultAsync(n => n.Id == id, cancellationToken)
        ?? throw new NotFoundException($"Note not found with id {id}");

    private async Task EnsureCategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId, cancellationToken))
        {
            throw new NotFoundException($"Category not found with id {categoryId}");
        }
    }
}
