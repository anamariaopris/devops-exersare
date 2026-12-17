using System.ComponentModel.DataAnnotations;
using NotesApi.Models;

namespace NotesApi.Dtos;

public record NoteRequest(
    [Required] string Title,
    [Required, MaxLength(10000)] string Content);

public record NoteResponse(int Id, string Title, string Content, DateTime CreatedAt, DateTime? UpdatedAt);

public record NotePageResponse(int Page, int PageSize, int Total, IEnumerable<NoteResponse> Items);

public static class NoteMappings
{
    public static NoteResponse ToResponse(this Note note) => new(
        note.Id,
        note.Title,
        note.Content,
        DateTime.SpecifyKind(note.CreatedAt, DateTimeKind.Utc),
        note.UpdatedAt is null ? null : DateTime.SpecifyKind(note.UpdatedAt.Value, DateTimeKind.Utc));
}
