using System.Collections.Concurrent;

namespace job_queue_demo;

public sealed class JobWorker(InMemoryJobQueue queue, IConfiguration configuration, ILogger<JobWorker> logger)
    : BackgroundService
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _typeLocks = new(StringComparer.OrdinalIgnoreCase);
    private readonly TimeSpan _duration = TimeSpan.FromMilliseconds(configuration.GetValue("Jobs:DurationMs", 2000));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var work in queue.DequeueAsync(stoppingToken))
        {
            _ = Task.Run(() => RunAsync(work, stoppingToken), stoppingToken);
        }
    }

    private async Task RunAsync(JobWorkItem work, CancellationToken stoppingToken)
    {
        var gate = _typeLocks.GetOrAdd(work.Type, _ => new SemaphoreSlim(1, 1));

        try
        {
            await gate.WaitAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        try
        {
            queue.MarkRunning(work.Id);
            logger.LogInformation("Started job {JobId} type {Type}", work.Id, work.Type);

            await Task.Delay(_duration, stoppingToken);

            queue.MarkCompleted(work.Id, "done");
            logger.LogInformation("Completed job {JobId}", work.Id);
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Job {JobId} interrupted by shutdown", work.Id);
        }
        catch (Exception ex)
        {
            queue.MarkFailed(work.Id, ex.Message);
            logger.LogError(ex, "Failed job {JobId}", work.Id);
        }
        finally
        {
            gate.Release();
        }
    }
}
