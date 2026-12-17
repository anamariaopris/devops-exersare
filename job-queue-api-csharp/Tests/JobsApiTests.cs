using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace job_queue_demo.Tests;

public class JobsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task HealthReady_Returns200()
    {
        // Act
        var response = await client.GetAsync("/health/ready");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task HealthLive_Returns200()
    {
        // Act
        var response = await client.GetAsync("/health/live");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Post_ValidJob_Returns202WithJobId()
    {
        // Act
        var response = await client.PostAsJsonAsync("/jobs", new JobRequest("report", "monthly"));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotEqual(Guid.Empty, body.GetProperty("jobId").GetGuid());
    }

    [Fact]
    public async Task Post_BlankType_Returns400()
    {
        // Act
        var response = await client.PostAsJsonAsync("/jobs", new JobRequest("   ", null));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_NoType_UsesDefaultType()
    {
        // Act
        var id = await Enqueue(null);
        var job = await client.GetFromJsonAsync<JobDto>($"/jobs/{id}");

        // Assert
        Assert.Equal("default", job!.Type);
    }

    [Fact]
    public async Task Get_EnqueuedJob_EventuallyCompleted()
    {
        // Arrange
        var id = await Enqueue("report");

        // Act
        var job = await WaitUntil(id, j => j.Status == JobStatus.Completed);

        // Assert
        Assert.Equal(JobStatus.Completed, job.Status);
    }

    [Fact]
    public async Task Get_UnknownId_Returns404Problem()
    {
        // Act
        var response = await client.GetAsync($"/jobs/{Guid.NewGuid()}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Post_TwoJobsOfTypeAAndOneOfTypeB_TypeBIsNotBlocked()
    {
        // Arrange
        var firstA = await Enqueue("A");
        var secondA = await Enqueue("A");
        var typeB = await Enqueue("B");

        // Act
        var firstADone = await WaitUntil(firstA, j => j.Status == JobStatus.Completed);
        var secondADone = await WaitUntil(secondA, j => j.Status == JobStatus.Completed);
        var typeBDone = await WaitUntil(typeB, j => j.Status == JobStatus.Completed);

        // Assert
        Assert.True(typeBDone.StartedAtUtc < firstADone.FinishedAtUtc);
        Assert.True(secondADone.StartedAtUtc >= firstADone.FinishedAtUtc);
    }

    private async Task<Guid> Enqueue(string? type)
    {
        var response = await client.PostAsJsonAsync("/jobs", new JobRequest(type, null));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("jobId").GetGuid();
    }

    private async Task<JobDto> WaitUntil(Guid id, Func<JobDto, bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        var job = await client.GetFromJsonAsync<JobDto>($"/jobs/{id}");

        while (!condition(job!) && DateTime.UtcNow < deadline)
        {
            await Task.Delay(50);
            job = await client.GetFromJsonAsync<JobDto>($"/jobs/{id}");
        }

        return job!;
    }
}
