using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NoteCloud.Categories;
using NoteCloud.Notes;
using NoteCloud.Users;

namespace NoteCloud.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Note> Notes => Set<Note>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.FirstName).HasColumnName("firstName").HasMaxLength(50);
            entity.Property(e => e.LastName).HasColumnName("lastName").HasMaxLength(50);
            entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(100);
            entity.Property(e => e.Permissions).HasColumnName("permissions").HasColumnType("json")
                .HasConversion(
                    value => JsonSerializer.Serialize(value, JsonSerializerOptions.Default),
                    value => JsonSerializer.Deserialize<List<string>>(value, JsonSerializerOptions.Default) ?? new List<string>(),
                    new ValueComparer<List<string>>(
                        (left, right) => left!.SequenceEqual(right!),
                        value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
                        value => value.ToList()));
            entity.Property(e => e.PasswordHash).HasColumnName("passwordHash").HasMaxLength(255);
            entity.Property(e => e.PasswordSalt).HasColumnName("passwordSalt").HasMaxLength(255);
            entity.Property(e => e.CreatedAt).HasColumnName("createdAt");
            entity.Property(e => e.UpdatedAt).HasColumnName("updatedAt");
            entity.Property(e => e.LastLoginAt).HasColumnName("lastLoginAt");
            entity.HasIndex(e => e.Email).IsUnique();
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("categories");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(100);
            entity.HasIndex(e => e.Name).IsUnique();
        });

        modelBuilder.Entity<Note>(entity =>
        {
            entity.ToTable("notes");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(255);
            entity.Property(e => e.Content).HasColumnName("content").HasMaxLength(5000);
            entity.Property(e => e.IsFavorite).HasColumnName("isFavorite");
            entity.Property(e => e.Date).HasColumnName("date");
            entity.Property(e => e.CategoryId).HasColumnName("categoryId");
            entity.Property(e => e.UserId).HasColumnName("userId");
            entity.HasOne(e => e.User).WithMany(u => u.Notes).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Category).WithMany(c => c.Notes).HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
