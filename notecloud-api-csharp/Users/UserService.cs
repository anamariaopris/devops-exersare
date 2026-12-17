using Microsoft.EntityFrameworkCore;
using NoteCloud.Auth;
using NoteCloud.Data;
using NoteCloud.Errors;
using NoteCloud.Security;

namespace NoteCloud.Users;

public class UserService(AppDbContext db)
{
    public async Task<UserListResponse> GetAllAsync(CancellationToken cancellationToken)
    {
        var users = await db.Users.AsNoTracking().OrderByDescending(u => u.CreatedAt).ToListAsync(cancellationToken);
        return new UserListResponse(users.Select(u => u.ToResponse()));
    }

    public async Task<UserResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        (await FindAsync(id, cancellationToken)).ToResponse();

    public async Task<UserResponse> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var normalized = NormalizeEmail(email);
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == normalized, cancellationToken)
            ?? throw new NotFoundException($"User not found with email {normalized}");
        return user.ToResponse();
    }

    public async Task<UserResponse> CreateAsync(UserRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        await EnsureEmailIsFreeAsync(email, cancellationToken);

        var permissions = NormalizePermissions(request.Permissions);
        var (hash, salt) = PasswordHasher.HashPassword(request.Password);
        var user = new User
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            Permissions = permissions.Count > 0 ? permissions : [.. Permissions.UserDefaults],
            PasswordHash = hash,
            PasswordSalt = salt,
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        return user.ToResponse();
    }

    public async Task<UserResponse> UpdateAsync(Guid id, UserUpdateRequest request, CancellationToken cancellationToken)
    {
        var user = await FindAsync(id, cancellationToken);

        if (request.Email is not null)
        {
            var email = NormalizeEmail(request.Email);
            if (email != user.Email)
            {
                await EnsureEmailIsFreeAsync(email, cancellationToken);
                user.Email = email;
            }
        }
        if (request.Password is not null)
        {
            (user.PasswordHash, user.PasswordSalt) = PasswordHasher.HashPassword(request.Password);
        }
        user.FirstName = request.FirstName?.Trim() ?? user.FirstName;
        user.LastName = request.LastName?.Trim() ?? user.LastName;
        user.Permissions = request.Permissions is null ? user.Permissions : NormalizePermissions(request.Permissions);
        user.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return user.ToResponse();
    }

    public async Task<UserResponse> UpdatePermissionsAsync(Guid id, UserPermissionsUpdateRequest request, CancellationToken cancellationToken)
    {
        var user = await FindAsync(id, cancellationToken);
        user.Permissions = NormalizePermissions(request.Permissions);
        user.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return user.ToResponse();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await FindAsync(id, cancellationToken);
        db.Users.Remove(user);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<User> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
        ?? throw new NotFoundException($"User not found with id {id}");

    private async Task EnsureEmailIsFreeAsync(string email, CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            throw new ConflictException($"Email already in use: {email}");
        }
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static List<string> NormalizePermissions(IEnumerable<string>? permissions) =>
        (permissions ?? [])
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();
}
