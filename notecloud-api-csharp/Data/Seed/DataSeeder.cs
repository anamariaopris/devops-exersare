using Microsoft.EntityFrameworkCore;
using NoteCloud.Auth;
using NoteCloud.Categories;
using NoteCloud.Notes;
using NoteCloud.Security;
using NoteCloud.Users;

namespace NoteCloud.Data.Seed;

public class DataSeeder(AppDbContext db, ILogger<DataSeeder> logger)
{
    private static readonly Guid AdminId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid AnaId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid MihaiId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid WorkId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid PersonalId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid IdeasId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid TravelId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Seed skipped: database already has users.");
            return;
        }

        db.Users.AddRange(
            NewUser(AdminId, "Admin", "User", "admin@notecloud.local", "Admin123!", Permissions.All),
            NewUser(AnaId, "Ana", "Popescu", "ana@notecloud.local", "User123!", Permissions.UserDefaults),
            NewUser(MihaiId, "Mihai", "Ionescu", "mihai@notecloud.local", "User123!", Permissions.UserDefaults));

        db.Categories.AddRange(
            new Category { Id = WorkId, Name = "work" },
            new Category { Id = PersonalId, Name = "personal" },
            new Category { Id = IdeasId, Name = "ideas" },
            new Category { Id = TravelId, Name = "travel" });

        var now = DateTime.UtcNow;
        db.Notes.AddRange(
            NewNote("Plan pentru saptamana", "Finalizeaza API-ul, scrie teste, pregateste demo.", WorkId, AnaId, true, now.AddDays(-2)),
            NewNote("Lista cumparaturi", "Lapte, paine, cafea, legume.", PersonalId, AnaId, false, now.AddDays(-1)),
            NewNote("Idei proiect", "Aplicatie note cu tag-uri si cautare full-text.", IdeasId, MihaiId, true, now.AddDays(-3)),
            NewNote("Plan calatorie", "Bilete, cazare, itinerar pe zile.", TravelId, MihaiId, false, now.AddDays(-5)));

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded 3 users (admin@notecloud.local, ana@notecloud.local, mihai@notecloud.local), 4 categories, 4 notes.");
    }

    private static User NewUser(Guid id, string firstName, string lastName, string email, string password, string[] permissions)
    {
        var (hash, salt) = PasswordHasher.HashPassword(password);
        return new User
        {
            Id = id,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Permissions = [.. permissions],
            PasswordHash = hash,
            PasswordSalt = salt,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static Note NewNote(string title, string content, Guid categoryId, Guid userId, bool isFavorite, DateTime date) => new()
    {
        Title = title,
        Content = content,
        CategoryId = categoryId,
        UserId = userId,
        IsFavorite = isFavorite,
        Date = date
    };
}
