using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MySqlConnector;
using NotesApi.Options;

namespace NotesApi.Controllers;

[ApiController]
public class ConfigController(
    IConfiguration configuration,
    IHostEnvironment environment,
    IOptions<SeedOptions> seed,
    IOptions<FeaturesOptions> features,
    IOptions<PagingOptions> paging,
    IOptions<NoteLimitsOptions> limits) : ControllerBase
{
    [HttpGet("/config")]
    public object Get()
    {
        var connection = new MySqlConnectionStringBuilder(configuration.GetConnectionString("DefaultConnection")!);
        return new
        {
            service = "notes-api",
            environment = environment.EnvironmentName,
            instance = Environment.MachineName,
            listening = configuration["ASPNETCORE_HTTP_PORTS"] ?? configuration["ASPNETCORE_URLS"],
            database = new { server = connection.Server, database = connection.Database },
            seed = new { enabled = seed.Value.Enabled, count = seed.Value.Count },
            features = new { allowDelete = features.Value.AllowDelete },
            paging = new { defaultPageSize = paging.Value.DefaultPageSize, maxPageSize = paging.Value.MaxPageSize },
            notes = new { maxTitleLength = limits.Value.MaxTitleLength }
        };
    }
}
