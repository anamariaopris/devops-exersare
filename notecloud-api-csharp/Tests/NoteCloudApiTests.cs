using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using NoteCloud.Auth;
using NoteCloud.Categories;
using NoteCloud.Notes;
using NoteCloud.Users;

namespace NoteCloud.Tests;

public class NoteCloudApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Guid WorkCategoryId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private readonly HttpClient anonymous = factory.CreateClient();

    [Fact]
    public async Task HealthReady_DatabaseUp_Returns200()
    {
        // Act
        var response = await anonymous.GetAsync("/health/ready");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task HealthLive_Returns200()
    {
        // Act
        var response = await anonymous.GetAsync("/health/live");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_SeededAdmin_Returns200WithTokenAndPermissions()
    {
        // Act
        var response = await anonymous.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("admin@notecloud.local", "Admin123!"));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login.Token));
        Assert.Contains("read:any-note", login.Permissions);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401ProblemDetails()
    {
        // Act
        var response = await anonymous.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("admin@notecloud.local", "wrong-password"));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Invalid email or password", problem.Detail);
    }

    [Fact]
    public async Task GetNotes_WithoutToken_Returns401()
    {
        // Act
        var response = await anonymous.GetAsync("/api/v1/notes");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_NewEmail_Returns201WithDefaultPermissions()
    {
        // Arrange
        var request = NewRegistration();

        // Act
        var response = await anonymous.PostAsJsonAsync("/api/v1/auth/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(user);
        Assert.Equal(request.Email, user.Email);
        Assert.Equal(["read:note", "write:note", "read:category"], user.Permissions);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409ProblemDetails()
    {
        // Arrange
        var request = NewRegistration();
        await anonymous.PostAsJsonAsync("/api/v1/auth/register", request);

        // Act
        var response = await anonymous.PostAsJsonAsync("/api/v1/auth/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Register_InvalidBody_Returns400ValidationProblem()
    {
        // Arrange
        var request = new RegisterRequest("", "Popescu", "not-an-email", "123");

        // Act
        var response = await anonymous.PostAsJsonAsync("/api/v1/auth/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("FirstName"));
        Assert.True(problem.Errors.ContainsKey("Email"));
        Assert.True(problem.Errors.ContainsKey("Password"));
    }

    [Fact]
    public async Task CreateNote_RegularUser_Returns201OwnedByUser()
    {
        // Arrange
        var (client, user) = await RegisterAndLoginAsync();

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/notes", NewNote(WorkCategoryId));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var note = await response.Content.ReadFromJsonAsync<NoteResponse>();
        Assert.NotNull(note);
        Assert.Equal(user.Id, note.UserId);
        Assert.Equal($"/api/v1/notes/{note.Id}", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task GetNote_OtherRegularUser_Returns404()
    {
        // Arrange
        var note = await CreateNoteAsOwnerAsync();
        var (stranger, _) = await RegisterAndLoginAsync();

        // Act
        var response = await stranger.GetAsync($"/api/v1/notes/{note.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetNote_Admin_Returns200()
    {
        // Arrange
        var note = await CreateNoteAsOwnerAsync();
        var admin = await LoginAsync("admin@notecloud.local", "Admin123!");

        // Act
        var response = await admin.GetAsync($"/api/v1/notes/{note.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var found = await response.Content.ReadFromJsonAsync<NoteResponse>();
        Assert.NotNull(found);
        Assert.Equal(note.Id, found.Id);
        Assert.Equal(note.UserId, found.UserId);
    }

    [Fact]
    public async Task CreateNote_UnknownCategory_Returns404ProblemDetails()
    {
        // Arrange
        var (client, _) = await RegisterAndLoginAsync();
        var categoryId = Guid.NewGuid();

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/notes", NewNote(categoryId));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal($"Category not found with id {categoryId}", problem.Detail);
    }

    [Fact]
    public async Task CreateCategory_DuplicateName_Returns409()
    {
        // Arrange
        var admin = await LoginAsync("admin@notecloud.local", "Admin123!");

        // Act
        var response = await admin.PostAsJsonAsync("/api/v1/categories", new CategoryRequest(" Work "));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCategory_WithNotes_Returns409()
    {
        // Arrange
        var admin = await LoginAsync("admin@notecloud.local", "Admin123!");

        // Act
        var response = await admin.DeleteAsync($"/api/v1/categories/{WorkCategoryId}");

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetUsers_WithoutReadUsersPermission_Returns403()
    {
        // Arrange
        var (client, _) = await RegisterAndLoginAsync();

        // Act
        var response = await client.GetAsync("/api/v1/users");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetUsers_Admin_Returns200WithSeededUsers()
    {
        // Arrange
        var admin = await LoginAsync("admin@notecloud.local", "Admin123!");

        // Act
        var response = await admin.GetAsync("/api/v1/users");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<UserListResponse>();
        Assert.NotNull(list);
        Assert.Contains(list.Users, u => u.Email == "ana@notecloud.local");
        Assert.Contains(list.Users, u => u.Email == "mihai@notecloud.local");
    }

    private static RegisterRequest NewRegistration() =>
        new("Test", "User", $"{Guid.NewGuid():N}@notecloud.local", "Secret123!");

    private static NoteRequest NewNote(Guid categoryId) =>
        new($"Note {Guid.NewGuid():N}", "Some content", categoryId, false, null);

    private async Task<HttpClient> LoginAsync(string email, string password)
    {
        var response = await anonymous.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        response.EnsureSuccessStatusCode();
        var login = (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        return client;
    }

    private async Task<(HttpClient Client, UserResponse User)> RegisterAndLoginAsync()
    {
        var request = NewRegistration();
        var response = await anonymous.PostAsJsonAsync("/api/v1/auth/register", request);
        response.EnsureSuccessStatusCode();
        var user = (await response.Content.ReadFromJsonAsync<UserResponse>())!;
        return (await LoginAsync(request.Email, request.Password), user);
    }

    private async Task<NoteResponse> CreateNoteAsOwnerAsync()
    {
        var (owner, _) = await RegisterAndLoginAsync();
        var response = await owner.PostAsJsonAsync("/api/v1/notes", NewNote(WorkCategoryId));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<NoteResponse>())!;
    }
}
