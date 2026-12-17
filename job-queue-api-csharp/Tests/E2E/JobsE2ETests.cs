using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace job_queue_demo.Tests.E2E;

[Trait("Category", "E2E")]
public class JobsE2ETests
{
    private readonly HttpClient client = new()
    {
        BaseAddress = new Uri(Environment.GetEnvironmentVariable("E2E_BASE_URL") ?? "http://localhost:8107")
    };

    [E2EFact]
    public async Task HealthReady_ReturnsHealthy()
    {
        // Act
        var response = await client.GetAsync("/health/ready");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [E2EFact]
    public async Task Swagger_IsServed()
    {
        // Act
        var response = await client.GetAsync("/swagger/v1/swagger.json");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [E2EFact]
    public async Task Job_EnqueueAndPoll_CompletesOverHttp()
    {
        // Act
        var accepted = await client.PostAsJsonAsync("/jobs", new JobRequest("report", "monthly"));
        var body = await accepted.Content.ReadFromJsonAsync<JsonElement>();
        var job = await WaitForCompleted(body.GetProperty("jobId").GetGuid());

        // Assert
        Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
        Assert.Equal(2, (int)job.Status);
        Assert.NotNull(job.FinishedAtUtc);
    }

    [E2EFact]
    public async Task MissingJob_ReturnsProblemDetails()
    {
        // Act
        var response = await client.GetAsync($"/jobs/{Guid.NewGuid()}");
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(404, problem!.Status);
    }

    private async Task<JobDto> WaitForCompleted(Guid id)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        var job = await client.GetFromJsonAsync<JobDto>($"/jobs/{id}");

        while (job!.Status != JobStatus.Completed && DateTime.UtcNow < deadline)
        {
            await Task.Delay(100);
            job = await client.GetFromJsonAsync<JobDto>($"/jobs/{id}");
        }

        return job;
    }
}
