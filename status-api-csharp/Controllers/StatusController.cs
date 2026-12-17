using Microsoft.AspNetCore.Mvc;
using StatusApi.Services;

namespace StatusApi.Controllers;

public record StatusResponse(bool AllUp, DateTimeOffset CheckedAt, IReadOnlyList<ServiceCheck> Services);

[ApiController]
public class StatusController(ServiceChecker checker) : ControllerBase
{
    [HttpGet("/status")]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var checks = await checker.CheckAllAsync(cancellationToken);
        var allUp = checks.All(check => check.Up);
        return StatusCode(
            allUp ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable,
            new StatusResponse(allUp, DateTimeOffset.UtcNow, checks));
    }

    [HttpGet("/status/{name}")]
    public async Task<ServiceCheck> GetOne(string name, CancellationToken cancellationToken) =>
        await checker.CheckAsync(name, cancellationToken);
}
