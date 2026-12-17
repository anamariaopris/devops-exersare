using System.ComponentModel.DataAnnotations;

namespace GreetingApi.Options;

public class AppOptions : IValidatableObject
{
    public const string Section = "App";
    public const string DefaultGreeting = "Hello";

    [Required(AllowEmptyStrings = false, ErrorMessage = "App:Name must not be empty.")]
    public string Name { get; set; } = "Greeting API";

    [Required(AllowEmptyStrings = false, ErrorMessage = "App:Greeting must not be empty.")]
    public string Greeting { get; set; } = DefaultGreeting;

    public string Language { get; set; } = "en";

    [Range(1, 1000, ErrorMessage = "App:MaxNameLength must be between 1 and 1000.")]
    public int MaxNameLength { get; set; } = 20;

    public string Signature { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Language != "en" && Language != "ro")
        {
            yield return new ValidationResult($"App:Language must be 'en' or 'ro' (got '{Language}').", [nameof(Language)]);
        }
    }
}
