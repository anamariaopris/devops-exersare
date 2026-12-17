using System.Diagnostics;
using System.Net.Sockets;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using StatusApi.Errors;
using StatusApi.Options;

namespace StatusApi.Services;

public record ServiceCheck(
    string Name,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Url,
    bool Up,
    int? StatusCode,
    long Ms,
    int Attempts,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Error);

public class ServiceChecker(
    IHttpClientFactory clientFactory,
    IOptions<ServicesOptions> services,
    IOptions<HttpOptions> http,
    IOptions<StatusOptions> status)
{
    public const string ClientName = "services";
    public static readonly string[] Names = ["greeting", "notes", "files"];

    public string? UrlOf(string name) => name switch
    {
        "greeting" => services.Value.Greeting.TrimEnd('/'),
        "notes" => services.Value.Notes.TrimEnd('/'),
        "files" => services.Value.Files.TrimEnd('/'),
        _ => null
    };

    public async Task<ServiceCheck> CheckAsync(string name, CancellationToken cancellationToken)
    {
        var url = UrlOf(name) ?? throw new NotFoundException($"Unknown service '{name}'. Use greeting, notes or files.");
        var client = clientFactory.CreateClient(ClientName);
        var stopwatch = Stopwatch.StartNew();
        var attempts = 0;
        var up = false;
        int? statusCode = null;
        string? error = null;

        for (var attempt = 0; attempt <= http.Value.Retries && !up; attempt++)
        {
            attempts++;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(http.Value.TimeoutSeconds));
            try
            {
                using var response = await client.GetAsync($"{url}/health/ready", timeout.Token);
                statusCode = (int)response.StatusCode;
                up = response.IsSuccessStatusCode;
                error = up ? null : $"unhealthy (HTTP {statusCode})";
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                statusCode = null;
                error = "timeout";
            }
            catch (HttpRequestException exception)
            {
                statusCode = null;
                error = Describe(exception);
            }
        }

        return new ServiceCheck(name, status.Value.ShowUrls ? url : null, up, statusCode, stopwatch.ElapsedMilliseconds, attempts, error);
    }

    public async Task<IReadOnlyList<ServiceCheck>> CheckAllAsync(CancellationToken cancellationToken) =>
        await Task.WhenAll(Names.Select(name => CheckAsync(name, cancellationToken)));

    public static string Describe(Exception exception) => exception switch
    {
        OperationCanceledException => "timeout",
        HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError } => "name not resolved",
        HttpRequestException { InnerException: SocketException { SocketErrorCode: SocketError.ConnectionRefused } } => "connection refused",
        HttpRequestException { HttpRequestError: HttpRequestError.ConnectionError } => "connection failed",
        _ => "request failed"
    };
}
