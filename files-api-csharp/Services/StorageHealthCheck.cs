using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FilesApi.Services;

public class StorageHealthCheck(FileService files) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(files.CanWrite()
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy($"Storage folder '{files.RootPath}' is missing or not writable."));
}
