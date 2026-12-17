using System.ComponentModel.DataAnnotations;

namespace NoteCloud.Users;

public record UserRequest(
    [Required, MaxLength(50)] string FirstName,
    [Required, MaxLength(50)] string LastName,
    [Required, EmailAddress, MaxLength(100)] string Email,
    [Required, MinLength(6)] string Password,
    List<string>? Permissions);

public record UserUpdateRequest(
    [MinLength(1), MaxLength(50)] string? FirstName,
    [MinLength(1), MaxLength(50)] string? LastName,
    [EmailAddress, MaxLength(100)] string? Email,
    [MinLength(6)] string? Password,
    List<string>? Permissions);

public record UserPermissionsUpdateRequest([Required] List<string> Permissions);

public record UserResponse(
    Guid Id,
    string Email,
    string FullName,
    List<string> Permissions,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? LastLoginAt);

public record UserListResponse(IEnumerable<UserResponse> Users);

public static class UserMappings
{
    public static UserResponse ToResponse(this User user) => new(
        user.Id, user.Email, $"{user.FirstName} {user.LastName}", user.Permissions,
        user.CreatedAt, user.UpdatedAt, user.LastLoginAt);
}
