using System.ComponentModel.DataAnnotations;

namespace FilesApi.Options;

public class StorageOptions : IValidatableObject
{
    public const string Section = "Storage";

    public static readonly string[] DefaultExtensions = [".txt", ".md", ".png", ".jpg", ".pdf"];

    public string Path { get; set; } = "storage";

    public int MaxFileMb { get; set; } = 2;

    public string[]? AllowedExtensions { get; set; }

    public bool Overwrite { get; set; }

    public IReadOnlyList<string> EffectiveExtensions =>
        AllowedExtensions is { Length: > 0 }
            ? AllowedExtensions.Select(e => e.Trim().ToLowerInvariant()).ToArray()
            : DefaultExtensions;

    public long MaxFileBytes => MaxFileMb * 1024L * 1024L;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Path))
        {
            yield return new ValidationResult("Storage:Path must not be empty.", [nameof(Path)]);
        }

        if (MaxFileMb is < 1 or > 100)
        {
            yield return new ValidationResult($"Storage:MaxFileMb must be between 1 and 100 (got {MaxFileMb}).", [nameof(MaxFileMb)]);
        }

        foreach (var extension in EffectiveExtensions.Where(e => e.Length < 2 || !e.StartsWith('.')))
        {
            yield return new ValidationResult(
                $"Storage:AllowedExtensions entries must start with '.' (got '{extension}').", [nameof(AllowedExtensions)]);
        }
    }
}
