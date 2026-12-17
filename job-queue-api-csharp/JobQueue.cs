using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace job_queue_demo;

public sealed class InMemoryJobQueue
{
    private readonly Channel<JobWorkItem> _channel = Channel.CreateUnbounded<JobWorkItem>();
    private readonly ConcurrentDictionary<Guid, JobDto> _jobs = new();

    public async Task<Guid> EnqueueAsync(string type, string? payload, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        _jobs[id] = new JobDto(id, type, JobStatus.Queued, DateTimeOffset.UtcNow, null, null, null);
        await _channel.Writer.WriteAsync(new JobWorkItem(id, type, payload), ct);
        return id;
    }

    public async IAsyncEnumerable<JobWorkItem> DequeueAsync([EnumeratorCancellation] CancellationToken ct)
    {
        while (await _channel.Reader.WaitToReadAsync(ct))
        {
            while (_channel.Reader.TryRead(out var item))
            {
                yield return item;
            }
        }
    }

    public void MarkRunning(Guid id) =>
        Update(id, job => job with { Status = JobStatus.Running, StartedAtUtc = DateTimeOffset.UtcNow });

    public void MarkCompleted(Guid id, string message) =>
        Update(id, job => job with
        {
            Status = JobStatus.Completed,
            FinishedAtUtc = DateTimeOffset.UtcNow,
            Message = message
        });

    public void MarkFailed(Guid id, string message) =>
        Update(id, job => job with
        {
            Status = JobStatus.Failed,
            FinishedAtUtc = DateTimeOffset.UtcNow,
            Message = message
        });

    public IReadOnlyCollection<JobDto> GetAll() => _jobs.Values.OrderBy(j => j.EnqueuedAtUtc).ToArray();

    public bool TryGet(Guid id, out JobDto job) => _jobs.TryGetValue(id, out job!);

    private void Update(Guid id, Func<JobDto, JobDto> apply) =>
        _jobs.AddOrUpdate(
            id,
            _ => throw new InvalidOperationException($"Job {id} not found."),
            (_, current) => apply(current));
}
