using Microsoft.EntityFrameworkCore;
using NoteCloud.Data;
using NoteCloud.Errors;

namespace NoteCloud.Auth;

public class AuthService(AppDbContext db, JwtTokenGenerator tokenGenerator)
{
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt))
        {
            throw new UnauthorizedException("Invalid email or password");
        }

        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var (token, expiresAt) = tokenGenerator.Generate(user);
        return new LoginResponse(token, expiresAt, user.Permissions);
    }
}
