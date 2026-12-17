using System.ComponentModel.DataAnnotations;

namespace NoteCloud.Notes;

public record NoteRequest(
    [Required, MaxLength(255)] string Title,
    [Required, MaxLength(5000)] string Content,
    [Required] Guid? CategoryId,
    bool IsFavorite,
    DateTime? Date);

public record NoteUpdateRequest(
    [MinLength(1), MaxLength(255)] string? Title,
    [MinLength(1), MaxLength(5000)] string? Content,
    Guid? CategoryId,
    bool? IsFavorite,
    DateTime? Date);

public record NoteResponse(
    Guid Id,
    string Title,
    string Content,
    Guid CategoryId,
    bool IsFavorite,
    DateTime Date,
    Guid UserId);

public record NoteListResponse(IEnumerable<NoteResponse> Notes);

public static class NoteMappings
{
    public static NoteResponse ToResponse(this Note note) => new(
        note.Id, note.Title, note.Content, note.CategoryId, note.IsFavorite, note.Date, note.UserId);
}
