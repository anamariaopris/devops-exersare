using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace StatusApi.Services;

public class ServicesHealthCheck(ServiceChecker checker) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var checks = await checker.CheckAllAsync(cancellationToken);
        var down = checks.Where(check => !check.Up).Select(check => check.Name).ToArray();
        return down.Length == 0
            ? HealthCheckResult.Healthy("All services are up.")
            : HealthCheckResult.Unhealthy($"Down: {string.Join(", ", down)}");
    }
}
