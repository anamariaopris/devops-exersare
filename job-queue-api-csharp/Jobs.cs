namespace job_queue_demo;

public record JobRequest(string? Type, string? Payload);

public record JobDto(
    Guid Id,
    string Type,
    JobStatus Status,
    DateTimeOffset EnqueuedAtUtc,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? FinishedAtUtc,
    string? Message);

public enum JobStatus { Queued, Running, Completed, Failed }

public sealed record JobWorkItem(Guid Id, string Type, string? Payload);
