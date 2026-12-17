using System.Net;
using System.Text.Json;

namespace StatusApi.Tests;

public class StatusApiTests
{
    private static async Task<JsonElement> ReadJson(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    [Fact]
    public async Task Status_WhenFilesIsDown_Returns503WithFullBody()
    {
        // Arrange
        using var factory = new ApiFactory(ApiFactory.AllServices);
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/status");
        var json = await ReadJson(response);
        var services = json.GetProperty("services");

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.False(json.GetProperty("allUp").GetBoolean());
        Assert.Equal(3, services.GetArrayLength());
        Assert.Equal("greeting", services[0].GetProperty("name").GetString());
        Assert.True(services[0].GetProperty("up").GetBoolean());
        Assert.Equal(200, services[0].GetProperty("statusCode").GetInt32());
        Assert.Equal("files", services[2].GetProperty("name").GetString());
        Assert.False(services[2].GetProperty("up").GetBoolean());
        Assert.Equal(JsonValueKind.Null, services[2].GetProperty("statusCode").ValueKind);
        Assert.Equal(2, services[2].GetProperty("attempts").GetInt32());
        Assert.Equal("request failed", services[2].GetProperty("error").GetString());
    }

    [Fact]
    public async Task StatusByName_ForFiles_ReportsDown()
    {
        // Arrange
        using var factory = new ApiFactory(ApiFactory.AllServices);
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/status/files");
        var json = await ReadJson(response);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(json.GetProperty("up").GetBoolean());
        Assert.Equal("http://files.test", json.GetProperty("url").GetString());
    }

    [Fact]
    public async Task StatusByName_ForGreeting_ReportsUp()
    {
        // Arrange
        using var factory = new ApiFactory(ApiFactory.AllServices);
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/status/greeting");
        var json = await ReadJson(response);

        // Assert
        Assert.True(json.GetProperty("up").GetBoolean());
        Assert.Equal(1, json.GetProperty("attempts").GetInt32());
        Assert.False(json.TryGetProperty("error", out _));
    }

    [Fact]
    public async Task StatusByName_ForUnknownService_ReturnsNotFound()
    {
        // Arrange
        using var factory = new ApiFactory(ApiFactory.AllServices);
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/status/x");
        var json = await ReadJson(response);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Unknown service 'x'. Use greeting, notes or files.", json.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Status_WithShowUrlsFalse_OmitsUrlField()
    {
        // Arrange
        using var factory = new ApiFactory([.. ApiFactory.AllServices, ("Status:ShowUrls", "false")]);
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/status/greeting");
        var json = await ReadJson(response);

        // Assert
        Assert.False(json.TryGetProperty("url", out _));
    }

    [Fact]
    public async Task Instances_CountsAnswersPerInstance()
    {
        // Arrange
        using var factory = new ApiFactory(ApiFactory.AllServices);
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/instances?times=3");
        var json = await ReadJson(response);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(3, json.GetProperty("times").GetInt32());
        Assert.Equal(3, json.GetProperty("instances").GetProperty("greeting-fake").GetInt32());
    }

    [Fact]
    public async Task Instances_WithTimesOutOfRange_ReturnsBadRequest()
    {
        // Arrange
        using var factory = new ApiFactory(ApiFactory.AllServices);
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/instances?times=51");
        var json = await ReadJson(response);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("times must be between 1 and 50.", json.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Config_ShowsEffectiveValues()
    {
        // Arrange
        using var factory = new ApiFactory(ApiFactory.AllServices);
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/config");
        var json = await ReadJson(response);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("status-api", json.GetProperty("service").GetString());
        Assert.Equal(3, json.GetProperty("http").GetProperty("timeoutSeconds").GetInt32());
        Assert.Equal(1, json.GetProperty("http").GetProperty("retries").GetInt32());
        Assert.Equal("http://notes.test", json.GetProperty("services").GetProperty("notes").GetString());
        Assert.True(json.GetProperty("status").GetProperty("showUrls").GetBoolean());
    }

    [Fact]
    public async Task Config_WithShowUrlsFalse_HidesUrls()
    {
        // Arrange
        using var factory = new ApiFactory([.. ApiFactory.AllServices, ("Status:ShowUrls", "false")]);
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/config");
        var json = await ReadJson(response);

        // Assert
        Assert.Equal("(hidden)", json.GetProperty("services").GetProperty("greeting").GetString());
    }

    [Fact]
    public async Task Health_LiveIsOkAndReadyIsUnavailableWhenFilesIsDown()
    {
        // Arrange
        using var factory = new ApiFactory(ApiFactory.AllServices);
        var client = factory.CreateClient();

        // Act
        var live = await client.GetAsync("/health/live");
        var ready = await client.GetAsync("/health/ready");

        // Assert
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
    }

    [Fact]
    public void Startup_WithoutFilesUrl_Fails()
    {
        // Arrange
        using var factory = new ApiFactory(("Services:Greeting", "http://greeting.test"), ("Services:Notes", "http://notes.test"));

        // Act
        var error = StartupError(() => factory.CreateClient());

        // Assert
        Assert.Contains("Startup failed: Services:Files is missing.", error);
    }

    [Fact]
    public void Startup_WithTimeoutOutOfRange_Fails()
    {
        // Arrange
        using var factory = new ApiFactory([.. ApiFactory.AllServices, ("Http:TimeoutSeconds", "0")]);

        // Act
        var error = StartupError(() => factory.CreateClient());

        // Assert
        Assert.Contains("Startup failed: Http:TimeoutSeconds must be between 1 and 60 (got 0).", error);
    }

    private static string StartupError(Action createClient)
    {
        var original = Console.Error;
        var captured = new StringWriter();
        Console.SetError(captured);
        try
        {
            Assert.ThrowsAny<Exception>(createClient);
        }
        finally
        {
            Console.SetError(original);
        }

        return captured.ToString();
    }
}
