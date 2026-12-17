using GreetingApi.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace GreetingApi.Controllers;

[ApiController]
public class ConfigController(IOptions<AppOptions> options, IHostEnvironment environment, IConfiguration configuration)
    : ControllerBase
{
    [HttpGet("/config")]
    public object Get()
    {
        var app = options.Value;
        return new
        {
            service = "greeting-api",
            environment = environment.EnvironmentName,
            instance = Environment.MachineName,
            listening = configuration["ASPNETCORE_HTTP_PORTS"] ?? configuration["ASPNETCORE_URLS"] ?? configuration["urls"],
            app = new
            {
                name = app.Name,
                greeting = app.Greeting,
                language = app.Language,
                maxNameLength = app.MaxNameLength,
                signature = app.Signature
            }
        };
    }
}
