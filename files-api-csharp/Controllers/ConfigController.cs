using FilesApi.Options;
using FilesApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace FilesApi.Controllers;

[ApiController]
public class ConfigController(
    IConfiguration configuration,
    IHostEnvironment environment,
    IOptions<StorageOptions> storage,
    FileService files) : ControllerBase
{
    [HttpGet("/config")]
    public object Get() => new
    {
        service = "files-api",
        environment = environment.EnvironmentName,
        instance = Environment.MachineName,
        listening = configuration["ASPNETCORE_HTTP_PORTS"] ?? configuration["ASPNETCORE_URLS"],
        storage = new
        {
            path = files.RootPath,
            maxFileMb = storage.Value.MaxFileMb,
            allowedExtensions = storage.Value.EffectiveExtensions,
            overwrite = storage.Value.Overwrite,
            freeMb = files.FreeMb()
        }
    };
}
