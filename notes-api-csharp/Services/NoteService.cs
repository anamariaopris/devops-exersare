using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NotesApi.Data;
using NotesApi.Dtos;
using NotesApi.Errors;
using NotesApi.Models;
using NotesApi.Options;

namespace NotesApi.Services;

public class NoteService(
    AppDbContext db,
    IOptions<PagingOptions> paging,
    IOptions<NoteLimitsOptions> limits,
    IOptions<FeaturesOptions> features)
{
    public async Task<NotePageResponse> GetPageAsync(int page, int? pageSize, CancellationToken cancellationToken)
    {
        var size = pageSize ?? paging.Value.DefaultPageSize;
        if (page < 1)
        {
            throw new BadRequestException("page must be at least 1.");
        }

        if (size < 1)
        {
            throw new BadRequestException("pageSize must be at least 1.");
        }

        if (size > paging.Value.MaxPageSize)
        {
            throw new BadRequestException($"pageSize must be at most {paging.Value.MaxPageSize}.");
        }

        var total = await db.Notes.CountAsync(cancellationToken);
        var notes = await db.Notes.AsNoTracking()
            .OrderBy(n => n.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);
        return new NotePageResponse(page, size, total, notes.Select(n => n.ToResponse()));
    }

    public async Task<NoteResponse> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var note = await db.Notes.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id, cancellationToken)
            ?? throw NotFound(id);
        return note.ToResponse();
    }

    public async Task<NoteResponse> CreateAsync(NoteRequest request, CancellationToken cancellationToken)
    {
        EnsureTitleLength(request.Title);
        var note = new Note { Title = request.Title, Content = request.Content, CreatedAt = DateTime.UtcNow };
        db.Notes.Add(note);
        await db.SaveChangesAsync(cancellationToken);
        return note.ToResponse();
    }

    public async Task<NoteResponse> UpdateAsync(int id, NoteRequest request, CancellationToken cancellationToken)
    {
        EnsureTitleLength(request.Title);
        var note = await db.Notes.FirstOrDefaultAsync(n => n.Id == id, cancellationToken) ?? throw NotFound(id);
        note.Title = request.Title;
        note.Content = request.Content;
        note.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return note.ToResponse();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        if (!features.Value.AllowDelete)
        {
            throw new ForbiddenException("Deleting notes is disabled (Features:AllowDelete=false).");
        }

        var note = await db.Notes.FirstOrDefaultAsync(n => n.Id == id, cancellationToken) ?? throw NotFound(id);
        db.Notes.Remove(note);
        await db.SaveChangesAsync(cancellationToken);
    }

    private void EnsureTitleLength(string title)
    {
        if (title.Length > limits.Value.MaxTitleLength)
        {
            throw new BadRequestException($"title must have at most {limits.Value.MaxTitleLength} characters.");
        }
    }

    private static NotFoundException NotFound(int id) => new($"Note {id} not found.");
}
