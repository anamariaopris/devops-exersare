using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using StatusApi.Errors;
using StatusApi.Options;
using StatusApi.Services;

namespace StatusApi.Controllers;

[ApiController]
public class InstancesController(
    IHttpClientFactory clientFactory,
    ServiceChecker checker,
    IOptions<HttpOptions> http) : ControllerBase
{
    [HttpGet("/instances")]
    public async Task<IActionResult> Get([FromQuery] int times = 10, CancellationToken cancellationToken = default)
    {
        if (times < 1 || times > 50)
        {
            throw new BadRequestException("times must be between 1 and 50.");
        }

        var url = checker.UrlOf("greeting");
        var client = clientFactory.CreateClient(ServiceChecker.ClientName);
        var instances = new Dictionary<string, int>();

        for (var i = 0; i < times; i++)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(http.Value.TimeoutSeconds));
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"{url}/hello?name=status");
                request.Headers.ConnectionClose = true;
                using var response = await client.SendAsync(request, timeout.Token);
                response.EnsureSuccessStatusCode();
                using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(timeout.Token), cancellationToken: timeout.Token);
                var instance = body.RootElement.TryGetProperty("instance", out var value) ? value.GetString() ?? "unknown" : "unknown";
                instances[instance] = instances.GetValueOrDefault(instance) + 1;
            }
            catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or JsonException
                                              && !cancellationToken.IsCancellationRequested)
            {
                return Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    detail: $"greeting did not respond: {ServiceChecker.Describe(exception)}.");
            }
        }

        return Ok(new { times, instances });
    }
}
