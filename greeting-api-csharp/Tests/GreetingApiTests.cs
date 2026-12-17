using System.Net;
using System.Text.Json;

namespace GreetingApi.Tests;

public class GreetingApiTests
{
    [Fact]
    public async Task Hello_WithoutName_GreetsTheWorld()
    {
        // Arrange
        using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/hello");
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Hello, world!", json.GetProperty("message").GetString());
        Assert.Equal("Greeting API", json.GetProperty("app").GetString());
        Assert.Equal("en", json.GetProperty("language").GetString());
        Assert.False(json.TryGetProperty("signature", out _));
    }

    [Fact]
    public async Task Hello_WithRomanianLanguage_UsesSalut()
    {
        // Arrange
        using var factory = new ApiFactory(("App:Language", "ro"));
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/hello?name=Ana");
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Salut, Ana!", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Hello_WithSignature_ReturnsSignatureField()
    {
        // Arrange
        using var factory = new ApiFactory(("App:Signature", "from compose"));
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/hello?name=Ana");
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

        // Assert
        Assert.Equal("from compose", json.GetProperty("signature").GetString());
    }

    [Fact]
    public async Task Hello_WithTooLongName_ReturnsBadRequest()
    {
        // Arrange
        using var factory = new ApiFactory();
        var client = factory.CreateClient();
        var name = new string('a', 21);

        // Act
        var response = await client.GetAsync($"/hello?name={name}");
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("name must have at most 20 characters.", json.GetProperty("detail").GetString());
    }

    [Fact]
    public void Startup_WithUnsupportedLanguage_Fails()
    {
        // Arrange
        using var factory = new ApiFactory(("App:Language", "de"));

        // Act
        var error = StartupError(() => factory.CreateClient());

        // Assert
        Assert.Contains("Startup failed: App:Language must be 'en' or 'ro' (got 'de').", error);
    }

    [Fact]
    public async Task Config_ShowsEffectiveValues()
    {
        // Arrange
        using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/config");
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("greeting-api", json.GetProperty("service").GetString());
        Assert.Equal("Testing", json.GetProperty("environment").GetString());
        Assert.Equal(20, json.GetProperty("app").GetProperty("maxNameLength").GetInt32());
    }

    [Fact]
    public async Task Health_ReportsLiveAndReady()
    {
        // Arrange
        using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var live = await client.GetAsync("/health/live");
        var ready = await client.GetAsync("/health/ready");

        // Assert
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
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
