using FilesApi.Dtos;
using FilesApi.Errors;
using FilesApi.Options;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;

namespace FilesApi.Services;

public class FileService(IOptions<StorageOptions> options, IHostEnvironment environment)
{
    private const string ProbeName = ".healthcheck";
    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    public string RootPath => Path.GetFullPath(options.Value.Path, environment.ContentRootPath);

    public void EnsureReady()
    {
        try
        {
            Directory.CreateDirectory(RootPath);
        }
        catch (Exception)
        {
            throw NotWritable();
        }

        if (!CanWrite())
        {
            throw NotWritable();
        }
    }

    public bool CanWrite()
    {
        var probe = Path.Combine(RootPath, ProbeName);
        try
        {
            if (!Directory.Exists(RootPath))
            {
                return false;
            }

            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public long? FreeMb()
    {
        try
        {
            return new DriveInfo(RootPath).AvailableFreeSpace / (1024 * 1024);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public FileListResponse List()
    {
        var items = new DirectoryInfo(RootPath).EnumerateFiles()
            .Where(f => f.Name != ProbeName)
            .OrderBy(f => f.Name, StringComparer.Ordinal)
            .Select(f => new FileItemResponse(f.Name, f.Length, Utc(f.LastWriteTimeUtc)))
            .ToList();
        return new FileListResponse(RootPath, items.Count, items.Sum(i => i.SizeBytes), items);
    }

    public async Task<(UploadedFileResponse File, bool Replaced)> SaveAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            throw new BadRequestException("file is required (multipart field 'file').");
        }

        var name = CleanName(file.FileName);
        if (name is null)
        {
            throw new BadRequestException("file name is empty or invalid.");
        }

        var extension = Path.GetExtension(name).ToLowerInvariant();
        var allowed = options.Value.EffectiveExtensions;
        if (!allowed.Contains(extension))
        {
            throw new UnsupportedMediaTypeException(
                $"extension '{extension}' is not allowed. Allowed: {string.Join(", ", allowed)}");
        }

        if (file.Length > options.Value.MaxFileBytes)
        {
            throw new PayloadTooLargeException($"file exceeds {options.Value.MaxFileMb} MB (Storage:MaxFileMb).");
        }

        var target = Path.Combine(RootPath, name);
        var replaced = File.Exists(target);
        if (replaced && !options.Value.Overwrite)
        {
            throw new ConflictException($"File '{name}' already exists.");
        }

        await using (var stream = new FileStream(target, FileMode.Create))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var info = new FileInfo(target);
        return (new UploadedFileResponse(name, info.Length, ContentTypeOf(name), Utc(info.LastWriteTimeUtc)), replaced);
    }

    public (string Path, string ContentType) Open(string name)
    {
        var path = Existing(name);
        return (path, ContentTypeOf(Path.GetFileName(path)));
    }

    public void Delete(string name) => File.Delete(Existing(name));

    private string Existing(string name)
    {
        var clean = CleanName(name);
        var path = clean is null ? null : Path.Combine(RootPath, clean);
        if (path is null || clean == ProbeName || !File.Exists(path))
        {
            throw new NotFoundException($"File '{name}' not found.");
        }

        return path;
    }

    private static string? CleanName(string? name)
    {
        var clean = Path.GetFileName((name ?? string.Empty).Replace('\\', '/')).Trim();
        return clean is "" or "." or ".." ? null : clean;
    }

    private static string ContentTypeOf(string name) =>
        ContentTypes.TryGetContentType(name, out var type) ? type : "application/octet-stream";

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private InvalidOperationException NotWritable() => new($"Storage:Path '{options.Value.Path}' is not writable.");
}
