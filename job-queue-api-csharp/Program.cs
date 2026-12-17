using job_queue_demo;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<InMemoryJobQueue>();
builder.Services.AddHostedService<JobWorker>();

var app = builder.Build();

var forwardedHeaders = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedPrefix };
forwardedHeaders.KnownNetworks.Clear();
forwardedHeaders.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeaders);

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSwagger();
app.UseSwaggerUI();

app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

app.MapPost("/jobs", async (JobRequest request, InMemoryJobQueue queue, CancellationToken ct) =>
{
    var type = request.Type ?? "default";
    if (string.IsNullOrWhiteSpace(type) || type.Length > 50)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["type"] = ["Type must be 1-50 characters when provided."]
        });
    }

    var id = await queue.EnqueueAsync(type, request.Payload, ct);
    return Results.Accepted($"/jobs/{id}", new { jobId = id, statusUrl = $"/jobs/{id}" });
});

app.MapGet("/jobs", (InMemoryJobQueue queue) => queue.GetAll());

app.MapGet("/jobs/{id:guid}", (Guid id, InMemoryJobQueue queue) =>
    queue.TryGet(id, out var job)
        ? Results.Ok(job)
        : Results.Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Job {id} not found."));

app.Run();

public partial class Program;
