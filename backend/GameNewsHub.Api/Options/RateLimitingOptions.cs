using System.ComponentModel.DataAnnotations;
using GameNewsHub.Hosting.Configuration;

namespace GameNewsHub.Api.Options;

public class RateLimitingOptions : IConfigSection, IValidatableObject
{
    public static string SectionName => "RateLimiting";

    [Required] public RateLimitPolicyOptions AuthStrict { get; init; } = new() { PermitLimit = 5 };
    [Required] public RateLimitPolicyOptions AuthModerate { get; init; } = new() { PermitLimit = 10 };
    [Required] public RateLimitPolicyOptions SteamAuth { get; init; } = new() { PermitLimit = 10 };
    [Required] public RateLimitPolicyOptions WriteModerate { get; init; } = new() { PermitLimit = 30 };
    [Required] public RateLimitPolicyOptions ReadLenient { get; init; } = new() { PermitLimit = 100 };
    [Required] public RateLimitPolicyOptions SearchLenient { get; init; } = new() { PermitLimit = 120 };
    [Required] public RateLimitPolicyOptions Default { get; init; } = new() { PermitLimit = 60 };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var (name, policy) in new[]
        {
            (nameof(AuthStrict), AuthStrict),
            (nameof(AuthModerate), AuthModerate),
            (nameof(SteamAuth), SteamAuth),
            (nameof(WriteModerate), WriteModerate),
            (nameof(ReadLenient), ReadLenient),
            (nameof(SearchLenient), SearchLenient),
            (nameof(Default), Default)
        })
        {
            if (policy is null)
            {
                continue;
            }

            var results = new List<ValidationResult>();
            Validator.TryValidateObject(policy, new ValidationContext(policy), results, validateAllProperties: true);
            foreach (var result in results)
            {
                yield return new ValidationResult($"{name}: {result.ErrorMessage}",
                    result.MemberNames.Select(member => $"{name}.{member}"));
            }
        }
    }
}

public class RateLimitPolicyOptions
{
    [Range(1, int.MaxValue)] public int PermitLimit { get; init; }
    [Range(1, int.MaxValue)] public int WindowMinutes { get; init; } = 1;
}
