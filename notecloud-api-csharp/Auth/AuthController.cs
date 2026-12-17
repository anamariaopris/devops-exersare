using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NoteCloud.Users;

namespace NoteCloud.Auth;

[ApiController]
[AllowAnonymous]
[Route("api/v1/auth")]
public class AuthController(AuthService authService, UserService userService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = await userService.CreateAsync(
            new UserRequest(request.FirstName, request.LastName, request.Email, request.Password, null), cancellationToken);
        return Created($"/api/v1/users/{user.Id}", user);
    }

    [HttpPost("login")]
    public Task<LoginResponse> Login(LoginRequest request, CancellationToken cancellationToken) =>
        authService.LoginAsync(request, cancellationToken);
}
