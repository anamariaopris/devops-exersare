using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FilesApi.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace FilesApi.Tests;

public class FilesApiTests
{
    private static MultipartFormDataContent Upload(string fileName, byte[] bytes)
    {
        var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent(bytes), "file", fileName);
        return content;
    }

    private static MultipartFormDataContent Upload(string fileName, string text) =>
        Upload(fileName, Encoding.UTF8.GetBytes(text));

    [Fact]
    public async Task HealthEndpoints_StorageWritable_Return200()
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

    [Fact]
    public async Task HealthReady_StorageFolderRemoved_Returns503()
    {
        // Arrange
        using var factory = new ApiFactory();
        var client = factory.CreateClient();
        Directory.Delete(factory.StoragePath, recursive: true);

        // Act
        var response = await client.GetAsync("/health/ready");

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task UploadListDownload_HappyPath_ReturnsSameContent()
    {
        // Arrange
        using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var uploadResponse = await client.PostAsync("/api/files", Upload("hello.txt", "Hello files"));
        var uploaded = await uploadResponse.Content.ReadFromJsonAsync<UploadedFileResponse>();
        var list = await client.GetFromJsonAsync<FileListResponse>("/api/files");
        var download = await client.GetAsync("/api/files/hello.txt");
        var downloaded = await download.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.Created, uploadResponse.StatusCode);
        Assert.Equal("/api/files/hello.txt", uploadResponse.Headers.Location?.OriginalString);
        Assert.Equal(new UploadedFileResponse("hello.txt", 11, "text/plain", uploaded!.ModifiedAt), uploaded);
        Assert.Equal(1, list!.Count);
        Assert.Equal(11, list.TotalBytes);
        Assert.Equal(factory.StoragePath, list.Path);
        Assert.Equal("hello.txt", list.Items.Single().Name);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("text/plain", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Hello files", downloaded);
    }

    [Fact]
    public async Task List_SeveralFiles_SortedByName()
    {
        // Arrange
        using var factory = new ApiFactory();
        var client = factory.CreateClient();
        await client.PostAsync("/api/files", Upload("b.txt", "b"));
        await client.PostAsync("/api/files", Upload("a.txt", "a"));

        // Act
        var list = await client.GetFromJsonAsync<FileListResponse>("/api/files");

        // Assert
        Assert.Equal(["a.txt", "b.txt"], list!.Items.Select(i => i.Name));
    }

    [Fact]
    public async Task Upload_PathInName_StoresOnlyTheFileName()
    {
        // Arrange
        using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var response = await client.PostAsync("/api/files", Upload("../../evil.txt", "x"));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(File.Exists(Path.Combine(factory.StoragePath, "evil.txt")));
    }

    [Fact]
    public async Task Upload_FileLargerThanMax_Returns413WithDetail()
    {
        // Arrange
        using var factory = new ApiFactory(("Storage:MaxFileMb", "2"));
        var client = factory.CreateClient();
        var bytes = new byte[(int)(2.1 * 1024 * 1024)];

        // Act
        var response = await client.PostAsync("/api/files", Upload("big.txt", bytes));

        // Assert
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("file exceeds 2 MB (Storage:MaxFileMb).", problem!.Detail);
    }

    [Fact]
    public async Task Upload_ExeExtension_Returns415WithDetail()
    {
        // Arrange
        using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var response = await client.PostAsync("/api/files", Upload("virus.exe", "x"));

        // Assert
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("extension '.exe' is not allowed. Allowed: .txt, .md, .png, .jpg, .pdf", problem!.Detail);
    }

    [Fact]
    public async Task Upload_ExtensionsConfigured_ReplacesTheDefaultList()
    {
        // Arrange
        using var factory = new ApiFactory(("Storage:AllowedExtensions:0", ".csv"));
        var client = factory.CreateClient();

        // Act
        var csv = await client.PostAsync("/api/files", Upload("data.csv", "a,b"));
        var txt = await client.PostAsync("/api/files", Upload("note.txt", "x"));

        // Assert
        Assert.Equal(HttpStatusCode.Created, csv.StatusCode);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, txt.StatusCode);
    }

    [Fact]
    public async Task Upload_SameNameTwice_Returns409()
    {
        // Arrange
        using var factory = new ApiFactory();
        var client = factory.CreateClient();
        await client.PostAsync("/api/files", Upload("a.txt", "first"));

        // Act
        var response = await client.PostAsync("/api/files", Upload("a.txt", "second"));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("File 'a.txt' already exists.", problem!.Detail);
        Assert.Equal("first", await File.ReadAllTextAsync(Path.Combine(factory.StoragePath, "a.txt")));
    }

    [Fact]
    public async Task Upload_SameNameTwiceWithOverwrite_Returns200AndReplacesContent()
    {
        // Arrange
        using var factory = new ApiFactory(("Storage:Overwrite", "true"));
        var client = factory.CreateClient();
        await client.PostAsync("/api/files", Upload("a.txt", "first"));

        // Act
        var response = await client.PostAsync("/api/files", Upload("a.txt", "second"));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("second", await File.ReadAllTextAsync(Path.Combine(factory.StoragePath, "a.txt")));
    }

    [Fact]
    public async Task Download_MissingFile_Returns404WithDetail()
    {
        // Arrange
        using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/files/nope.txt");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("File 'nope.txt' not found.", problem!.Detail);
    }

    [Fact]
    public async Task Delete_ExistingFile_Returns204ThenFileIsGone()
    {
        // Arrange
        using var factory = new ApiFactory();
        var client = factory.CreateClient();
        await client.PostAsync("/api/files", Upload("a.txt", "x"));

        // Act
        var first = await client.DeleteAsync("/api/files/a.txt");
        var second = await client.DeleteAsync("/api/files/a.txt");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
    }

    [Fact]
    public async Task Config_ShowsEffectiveStorageValues()
    {
        // Arrange
        using var factory = new ApiFactory(("Storage:MaxFileMb", "7"), ("Storage:Overwrite", "true"));
        var client = factory.CreateClient();

        // Act
        var config = JsonDocument.Parse(await client.GetStringAsync("/config")).RootElement;
        var storage = config.GetProperty("storage");

        // Assert
        Assert.Equal("files-api", config.GetProperty("service").GetString());
        Assert.Equal(factory.StoragePath, storage.GetProperty("path").GetString());
        Assert.Equal(7, storage.GetProperty("maxFileMb").GetInt32());
        Assert.True(storage.GetProperty("overwrite").GetBoolean());
        Assert.Equal(5, storage.GetProperty("allowedExtensions").GetArrayLength());
        Assert.True(storage.GetProperty("freeMb").GetInt64() > 0);
    }

    [Fact]
    public void Startup_StoragePathIsAFile_FailsWithClearMessage()
    {
        // Arrange
        var file = Path.Combine(Path.GetTempPath(), $"files-api-not-a-folder-{Guid.NewGuid():N}");
        File.WriteAllText(file, "x");
        using var factory = new ApiFactory(("Storage:Path", file));

        // Act
        var error = StartupError(() => factory.CreateClient());
        File.Delete(file);

        // Assert
        Assert.Contains($"Startup failed: Storage:Path '{file}' is not writable.", error);
    }

    [Fact]
    public void Startup_MaxFileMbOutOfRange_FailsWithClearMessage()
    {
        // Arrange
        using var factory = new ApiFactory(("Storage:MaxFileMb", "0"));

        // Act
        var error = StartupError(() => factory.CreateClient());

        // Assert
        Assert.Contains("Startup failed: Storage:MaxFileMb must be between 1 and 100 (got 0).", error);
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
