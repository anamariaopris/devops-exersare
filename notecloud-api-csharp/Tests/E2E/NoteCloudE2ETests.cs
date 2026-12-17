using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using NoteCloud.Auth;
using NoteCloud.Categories;
using NoteCloud.Notes;

namespace NoteCloud.Tests.E2E;

[Trait("Category", "E2E")]
public class NoteCloudE2ETests
{
    private static readonly Uri BaseUrl = new(Environment.GetEnvironmentVariable("E2E_BASE_URL") ?? "http://localhost:8109");

    private readonly HttpClient client = new() { BaseAddress = BaseUrl };

    private static async Task<HttpClient> LoginAsync(string email, string password)
    {
        var anonymous = new HttpClient { BaseAddress = BaseUrl };
        var response = await anonymous.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        var authenticated = new HttpClient { BaseAddress = BaseUrl };
        authenticated.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return authenticated;
    }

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
    public async Task Notes_WithoutToken_ReturnsUnauthorized()
    {
        // Act
        var response = await client.GetAsync("/api/v1/notes");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [E2EFact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorizedProblemDetails()
    {
        // Act
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("ana@notecloud.local", "wrong-password"));
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(401, problem!.Status);
    }

    [E2EFact]
    public async Task NoteLifecycle_CreateReadDelete_WorksOverHttp()
    {
        // Arrange
        var ana = await LoginAsync("ana@notecloud.local", "User123!");
        var categories = await ana.GetFromJsonAsync<CategoryListResponse>("/api/v1/categories");
        var request = new NoteRequest($"E2E {Guid.NewGuid():N}", "created by the e2e suite", categories!.Categories.First().Id, false, null);

        // Act
        var created = await ana.PostAsJsonAsync("/api/v1/notes", request);
        var note = await created.Content.ReadFromJsonAsync<NoteResponse>();
        var fetched = await ana.GetFromJsonAsync<NoteResponse>($"/api/v1/notes/{note!.Id}");
        var deleted = await ana.DeleteAsync($"/api/v1/notes/{note.Id}");
        var afterDelete = await ana.GetAsync($"/api/v1/notes/{note.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(request.Title, fetched!.Title);
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [E2EFact]
    public async Task Users_AsRegularUser_ReturnsForbidden()
    {
        // Arrange
        var ana = await LoginAsync("ana@notecloud.local", "User123!");

        // Act
        var response = await ana.GetAsync("/api/v1/users");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [E2EFact]
    public async Task Users_AsAdmin_ReturnsOk()
    {
        // Arrange
        var admin = await LoginAsync("admin@notecloud.local", "Admin123!");

        // Act
        var response = await admin.GetAsync("/api/v1/users");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
