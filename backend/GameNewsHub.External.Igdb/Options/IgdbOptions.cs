using System.ComponentModel.DataAnnotations;
using GameNewsHub.Hosting.Configuration;

namespace GameNewsHub.External.Igdb.Options;

public class IgdbOptions : IConfigSection, IValidatableObject
{
    public static string SectionName => "Igdb";
    [Required] public string BaseUrl { get; set; }
    [Required] public string TokenUrl { get; set; }
    [Required] public string ClientId { get; set; }
    [Required] public string ClientSecret { get; set; }
    [Required] public IgdbRateLimitOptions RateLimit { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (RateLimit is null)
        {
            yield break;
        }

        var results = new List<ValidationResult>();
        Validator.TryValidateObject(RateLimit, new ValidationContext(RateLimit), results, validateAllProperties: true);
        foreach (var result in results)
        {
            yield return new ValidationResult($"{nameof(RateLimit)}: {result.ErrorMessage}",
                result.MemberNames.Select(member => $"{nameof(RateLimit)}.{member}"));
        }
    }
}

public sealed class IgdbRateLimitOptions
{
    [Range(1, 4)] public int RequestsPerSecond { get; set; } = 2;
    [Range(1, 8)] public int MaxConcurrentRequests { get; set; } = 4;
}