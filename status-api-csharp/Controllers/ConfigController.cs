using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using StatusApi.Options;

namespace StatusApi.Controllers;

[ApiController]
public class ConfigController(
    IOptions<ServicesOptions> services,
    IOptions<HttpOptions> http,
    IOptions<StatusOptions> status,
    IHostEnvironment environment,
    IConfiguration configuration) : ControllerBase
{
    [HttpGet("/config")]
    public object Get()
    {
        var show = status.Value.ShowUrls;
        string Url(string value) => show ? value : "(hidden)";

        return new
        {
            service = "status-api",
            environment = environment.EnvironmentName,
            instance = Environment.MachineName,
            listening = configuration["ASPNETCORE_HTTP_PORTS"] ?? configuration["ASPNETCORE_URLS"] ?? configuration["urls"],
            services = new
            {
                greeting = Url(services.Value.Greeting),
                notes = Url(services.Value.Notes),
                files = Url(services.Value.Files)
            },
            http = new { timeoutSeconds = http.Value.TimeoutSeconds, retries = http.Value.Retries },
            status = new { showUrls = show }
        };
    }
}
