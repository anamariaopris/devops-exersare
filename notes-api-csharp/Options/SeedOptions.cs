using System.ComponentModel.DataAnnotations;

namespace NotesApi.Options;

public class SeedOptions : IValidatableObject
{
    public const string Section = "Seed";

    public bool Enabled { get; set; }

    public int Count { get; set; } = 5;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Count is < 1 or > 100)
        {
            yield return new ValidationResult($"Seed:Count must be between 1 and 100 (got {Count}).", [nameof(Count)]);
        }
    }
}
