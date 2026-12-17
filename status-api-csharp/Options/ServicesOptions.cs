using System.ComponentModel.DataAnnotations;

namespace StatusApi.Options;

public class ServicesOptions : IValidatableObject
{
    public const string Section = "Services";

    public string Greeting { get; set; } = "";
    public string Notes { get; set; } = "";
    public string Files { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var (key, value) in new[] { (nameof(Greeting), Greeting), (nameof(Notes), Notes), (nameof(Files), Files) })
        {
            var valid = Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
            if (!valid)
            {
                yield return new ValidationResult($"Services:{key} must be an absolute http(s) URL (got '{value}').", [key]);
            }
        }
    }
}
