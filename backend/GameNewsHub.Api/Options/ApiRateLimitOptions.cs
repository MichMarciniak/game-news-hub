using System.ComponentModel.DataAnnotations;
using GameNewsHub.Hosting.Configuration;

namespace GameNewsHub.Api.Options;

public class ApiRateLimitOptions : IConfigSection, IValidatableObject
{
    public static string SectionName => "ApiRateLimits";

    [Required] public SteamApiLimits Steam { get; init; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Steam is null)
        {
            yield break;
        }

        var results = new List<ValidationResult>();
        Validator.TryValidateObject(Steam, new ValidationContext(Steam), results, validateAllProperties: true);
        foreach (var result in results)
        {
            yield return new ValidationResult($"{nameof(Steam)}: {result.ErrorMessage}",
                result.MemberNames.Select(member => $"{nameof(Steam)}.{member}"));
        }
    }
}

public class SteamApiLimits
{
    [Range(1, int.MaxValue)] public int PermitLimit { get; init; } = 10;
    [Range(1, int.MaxValue)] public int WindowDays { get; init; } = 1;
}
