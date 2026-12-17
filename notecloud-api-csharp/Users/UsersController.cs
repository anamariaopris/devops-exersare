using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NoteCloud.Security;

namespace NoteCloud.Users;

[ApiController]
[Route("api/v1/users")]
public class UsersController(UserService service) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.ReadUsers)]
    public Task<UserListResponse> GetAll(CancellationToken cancellationToken) =>
        service.GetAllAsync(cancellationToken);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.ReadUsers)]
    public Task<UserResponse> GetById(Guid id, CancellationToken cancellationToken) =>
        service.GetByIdAsync(id, cancellationToken);

    [HttpGet("by-email/{email}")]
    [Authorize(Policy = Permissions.ReadUsers)]
    public Task<UserResponse> GetByEmail(string email, CancellationToken cancellationToken) =>
        service.GetByEmailAsync(email, cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.WriteUsers)]
    public async Task<ActionResult<UserResponse>> Create(UserRequest request, CancellationToken cancellationToken)
    {
        var user = await service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, user);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.WriteUsers)]
    public Task<UserResponse> Update(Guid id, UserUpdateRequest request, CancellationToken cancellationToken) =>
        service.UpdateAsync(id, request, cancellationToken);

    [HttpPut("{id:guid}/permissions")]
    [Authorize(Policy = Permissions.WriteUsers)]
    public Task<UserResponse> UpdatePermissions(Guid id, UserPermissionsUpdateRequest request, CancellationToken cancellationToken) =>
        service.UpdatePermissionsAsync(id, request, cancellationToken);

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.WriteUsers)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(id, cancellationToken);
        return Ok(new { message = "Deleted" });
    }
}
