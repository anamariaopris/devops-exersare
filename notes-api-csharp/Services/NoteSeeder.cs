using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NotesApi.Data;
using NotesApi.Models;
using NotesApi.Options;

namespace NotesApi.Services;

public class NoteSeeder(AppDbContext db, IOptions<SeedOptions> options, ILogger<NoteSeeder> logger)
{
    public async Task SeedAsync()
    {
        if (!options.Value.Enabled || await db.Notes.AnyAsync())
        {
            return;
        }

        var count = options.Value.Count;
        var now = DateTime.UtcNow;
        for (var i = 1; i <= count; i++)
        {
            db.Notes.Add(new Note { Title = $"Seed note {i}", Content = "Created by Seed__Enabled=true", CreatedAt = now });
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} notes.", count);
    }
}
