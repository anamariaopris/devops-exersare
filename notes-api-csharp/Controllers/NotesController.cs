using Microsoft.AspNetCore.Mvc;
using NotesApi.Dtos;
using NotesApi.Services;

namespace NotesApi.Controllers;

[ApiController]
[Route("api/notes")]
public class NotesController(NoteService service) : ControllerBase
{
    [HttpGet]
    public Task<NotePageResponse> GetPage(
        [FromQuery] int page = 1, [FromQuery] int? pageSize = null, CancellationToken cancellationToken = default) =>
        service.GetPageAsync(page, pageSize, cancellationToken);

    [HttpGet("{id:int}")]
    public Task<NoteResponse> GetById(int id, CancellationToken cancellationToken) =>
        service.GetByIdAsync(id, cancellationToken);

    [HttpPost]
    public async Task<ActionResult<NoteResponse>> Create(NoteRequest request, CancellationToken cancellationToken)
    {
        var note = await service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = note.Id }, note);
    }

    [HttpPut("{id:int}")]
    public Task<NoteResponse> Update(int id, NoteRequest request, CancellationToken cancellationToken) =>
        service.UpdateAsync(id, request, cancellationToken);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await service.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
