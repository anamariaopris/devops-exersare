using System.ComponentModel.DataAnnotations;

namespace NotesApi.Options;

public class PagingOptions : IValidatableObject
{
    public const string Section = "Paging";

    public int DefaultPageSize { get; set; } = 10;

    public int MaxPageSize { get; set; } = 50;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var maxValid = MaxPageSize is >= 1 and <= 200;
        if (!maxValid)
        {
            yield return new ValidationResult($"Paging:MaxPageSize must be between 1 and 200 (got {MaxPageSize}).", [nameof(MaxPageSize)]);
        }

        if (maxValid && (DefaultPageSize < 1 || DefaultPageSize > MaxPageSize))
        {
            yield return new ValidationResult(
                $"Paging:DefaultPageSize must be between 1 and Paging:MaxPageSize ({MaxPageSize}) (got {DefaultPageSize}).",
                [nameof(DefaultPageSize)]);
        }
    }
}
