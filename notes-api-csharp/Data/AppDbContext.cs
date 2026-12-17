using Microsoft.EntityFrameworkCore;
using NotesApi.Models;

namespace NotesApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Note> Notes => Set<Note>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Note>(entity =>
        {
            entity.ToTable("note");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(255);
            entity.Property(e => e.Content).HasColumnName("content").HasColumnType("text");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasPrecision(6);
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at").HasPrecision(6);
        });
    }
}
