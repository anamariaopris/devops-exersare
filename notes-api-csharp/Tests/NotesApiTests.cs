using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using NotesApi.Dtos;

namespace NotesApi.Tests;

[Collection("mysql")]
public class NotesApiTests(MySqlFixture mysql)
{
    private ApiFactory NewFactory(params (string Key, string Value)[] settings) =>
        new(mysql.NewDatabaseConnectionString(), settings);

    [Fact]
    public async Task HealthReady_DatabaseUp_Returns200()
    {
        // Arrange
        await using var factory = NewFactory();
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/health/ready");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Crud_HappyPath_CreatesReadsUpdatesAndDeletes()
    {
        // Arrange
        await using var factory = NewFactory();
        var client = factory.CreateClient();

        // Act
        var createResponse = await client.PostAsJsonAsync("/api/notes", new NoteRequest("Groceries", "Milk, eggs"));
        var created = await createResponse.Content.ReadFromJsonAsync<NoteResponse>();
        var getResponse = await client.GetAsync($"/api/notes/{created!.Id}");
        var updateResponse = await client.PutAsJsonAsync($"/api/notes/{created.Id}", new NoteRequest("Groceries", "Milk"));
        var updated = await updateResponse.Content.ReadFromJsonAsync<NoteResponse>();
        var deleteResponse = await client.DeleteAsync($"/api/notes/{created.Id}");
        var afterDelete = await client.GetAsync($"/api/notes/{created.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.Equal($"/api/notes/{created.Id}", createResponse.Headers.Location?.AbsolutePath);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        Assert.Equal("Milk", updated!.Content);
        Assert.NotNull(updated.UpdatedAt);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task GetById_MissingNote_Returns404WithDetail()
    {
        // Arrange
        await using var factory = NewFactory();
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/notes/7");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Note 7 not found.", problem!.Detail);
    }

    [Fact]
    public async Task Create_EmptyTitle_Returns400()
    {
        // Arrange
        await using var factory = NewFactory();
        var client = factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/notes", new NoteRequest("", "content"));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_TitleLongerThanConfigured_Returns400WithDetail()
    {
        // Arrange
        await using var factory = NewFactory(("Notes:MaxTitleLength", "10"));
        var client = factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/notes", new NoteRequest(new string('a', 11), "content"));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("title must have at most 10 characters.", problem!.Detail);
    }

    [Fact]
    public async Task GetPage_PageSizeAboveMax_Returns400WithDetail()
    {
        // Arrange
        await using var factory = NewFactory();
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/notes?page=1&pageSize=51");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("pageSize must be at most 50.", problem!.Detail);
    }

    [Fact]
    public async Task GetPage_PageBelowOne_Returns400()
    {
        // Arrange
        await using var factory = NewFactory();
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/notes?page=0");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetPage_MissingPageSize_UsesConfiguredDefault()
    {
        // Arrange
        await using var factory = NewFactory(("Seed:Enabled", "true"), ("Seed:Count", "5"), ("Paging:DefaultPageSize", "2"));
        var client = factory.CreateClient();

        // Act
        var page = await client.GetFromJsonAsync<NotePageResponse>("/api/notes");

        // Assert
        Assert.Equal(2, page!.PageSize);
        Assert.Equal(5, page.Total);
        Assert.Equal(2, page.Items.Count());
    }

    [Fact]
    public async Task Delete_AllowDeleteFalse_Returns403WithDetail()
    {
        // Arrange
        await using var factory = NewFactory(("Features:AllowDelete", "false"));
        var client = factory.CreateClient();
        var created = await (await client.PostAsJsonAsync("/api/notes", new NoteRequest("Keep", "me")))
            .Content.ReadFromJsonAsync<NoteResponse>();

        // Act
        var response = await client.DeleteAsync($"/api/notes/{created!.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Deleting notes is disabled (Features:AllowDelete=false).", problem!.Detail);
    }

    [Fact]
    public async Task Startup_SeedEnabled_InsertsConfiguredCount()
    {
        // Arrange
        await using var factory = NewFactory(("Seed:Enabled", "true"), ("Seed:Count", "3"));
        var client = factory.CreateClient();

        // Act
        var page = await client.GetFromJsonAsync<NotePageResponse>("/api/notes?page=1&pageSize=10");

        // Assert
        Assert.Equal(3, page!.Total);
        Assert.Equal("Seed note 1", page.Items.First().Title);
    }

    [Fact]
    public async Task Startup_SeedCountOutOfRange_FailsWithClearMessage()
    {
        // Arrange
        await using var factory = NewFactory(("Seed:Count", "0"));

        // Act
        var error = StartupError(() => factory.CreateClient());

        // Assert
        Assert.Contains("Startup failed: Seed:Count must be between 1 and 100 (got 0).", error);
    }

    [Fact]
    public async Task Config_ShowsEffectiveValuesWithoutCredentials()
    {
        // Arrange
        await using var factory = NewFactory(("Paging:MaxPageSize", "20"), ("Paging:DefaultPageSize", "5"));
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/config");
        var body = await response.Content.ReadAsStringAsync();
        var config = JsonDocument.Parse(body).RootElement;

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("notes-api", config.GetProperty("service").GetString());
        Assert.Equal(20, config.GetProperty("paging").GetProperty("maxPageSize").GetInt32());
        Assert.Equal(5, config.GetProperty("paging").GetProperty("defaultPageSize").GetInt32());
        Assert.Equal(2, config.GetProperty("database").EnumerateObject().Count());
        Assert.False(string.IsNullOrEmpty(config.GetProperty("database").GetProperty("database").GetString()));
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("root", config.GetProperty("database").ToString(), StringComparison.OrdinalIgnoreCase);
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
