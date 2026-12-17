using System.Text.Json.Serialization;
using GreetingApi.Errors;
using GreetingApi.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace GreetingApi.Controllers;

public record HelloResponse(
    string Message,
    string App,
    string Language,
    string Instance,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Signature);

[ApiController]
public class HelloController(IOptions<AppOptions> options, ILogger<HelloController> logger) : ControllerBase
{
    [HttpGet("/hello")]
    public HelloResponse Hello([FromQuery] string? name)
    {
        var app = options.Value;
        var person = string.IsNullOrWhiteSpace(name) ? "world" : name.Trim();

        if (person.Length > app.MaxNameLength)
        {
            throw new BadRequestException($"name must have at most {app.MaxNameLength} characters.");
        }

        logger.LogInformation("Greeting {Name} in {Language}", person, app.Language);
        logger.LogDebug("Request from {RemoteIp}", HttpContext.Connection.RemoteIpAddress);

        var word = app.Language == "ro" && app.Greeting == AppOptions.DefaultGreeting ? "Salut" : app.Greeting;

        return new HelloResponse(
            $"{word}, {person}!",
            app.Name,
            app.Language,
            Environment.MachineName,
            string.IsNullOrEmpty(app.Signature) ? null : app.Signature);
    }
}
