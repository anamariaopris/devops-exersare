using FilesApi.Dtos;
using FilesApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace FilesApi.Controllers;

[ApiController]
[Route("api/files")]
public class FilesController(FileService service) : ControllerBase
{
    [HttpGet]
    public FileListResponse List() => service.List();

    [HttpGet("{name}")]
    public IActionResult Download(string name)
    {
        var (path, contentType) = service.Open(name);
        return PhysicalFile(path, contentType, Path.GetFileName(path));
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<UploadedFileResponse>> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        var (uploaded, replaced) = await service.SaveAsync(file, cancellationToken);
        if (replaced)
        {
            return Ok(uploaded);
        }

        return Created($"/api/files/{Uri.EscapeDataString(uploaded.Name)}", uploaded);
    }

    [HttpDelete("{name}")]
    public IActionResult Delete(string name)
    {
        service.Delete(name);
        return NoContent();
    }
}
