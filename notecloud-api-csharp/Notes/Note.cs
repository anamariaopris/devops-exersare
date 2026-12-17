using NoteCloud.Categories;
using NoteCloud.Users;

namespace NoteCloud.Notes;

public class Note
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsFavorite { get; set; }
    public DateTime Date { get; set; }
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
}
