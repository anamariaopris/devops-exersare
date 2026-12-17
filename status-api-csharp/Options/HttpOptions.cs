using System.ComponentModel.DataAnnotations;

namespace StatusApi.Options;

public class HttpOptions : IValidatableObject
{
    public const string Section = "Http";

    public int TimeoutSeconds { get; set; } = 3;
    public int Retries { get; set; } = 1;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (TimeoutSeconds < 1 || TimeoutSeconds > 60)
        {
            yield return new ValidationResult($"Http:TimeoutSeconds must be between 1 and 60 (got {TimeoutSeconds}).", [nameof(TimeoutSeconds)]);
        }

        if (Retries < 0 || Retries > 5)
        {
            yield return new ValidationResult($"Http:Retries must be between 0 and 5 (got {Retries}).", [nameof(Retries)]);
        }
    }
}
