using System.ComponentModel.DataAnnotations;

namespace NotesApi.Options;

public class NoteLimitsOptions : IValidatableObject
{
    public const string Section = "Notes";
    public const int ColumnLength = 255;

    public int MaxTitleLength { get; set; } = 100;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MaxTitleLength is < 1 or > ColumnLength)
        {
            yield return new ValidationResult(
                $"Notes:MaxTitleLength must be between 1 and {ColumnLength} (got {MaxTitleLength}).", [nameof(MaxTitleLength)]);
        }
    }
}
