using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NoteCloud.Security;

namespace NoteCloud.Notes;

[ApiController]
[Route("api/v1/notes")]
public class NotesController(NoteService service) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.ReadNote)]
    public Task<NoteListResponse> GetAll([FromQuery] Guid? categoryId, CancellationToken cancellationToken) =>
        service.GetAllAsync(User, categoryId, cancellationToken);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.ReadNote)]
    public Task<NoteResponse> GetById(Guid id, CancellationToken cancellationToken) =>
        service.GetByIdAsync(User, id, cancellationToken);

    [HttpPost]
    [Authorize(Policy = Permissions.WriteNote)]
    public async Task<ActionResult<NoteResponse>> Create(NoteRequest request, CancellationToken cancellationToken)
    {
        var note = await service.CreateAsync(User, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = note.Id }, note);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.WriteNote)]
    public Task<NoteResponse> Update(Guid id, NoteUpdateRequest request, CancellationToken cancellationToken) =>
        service.UpdateAsync(User, id, request, cancellationToken);

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.WriteNote)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(User, id, cancellationToken);
        return Ok(new { message = "Deleted" });
    }
}
