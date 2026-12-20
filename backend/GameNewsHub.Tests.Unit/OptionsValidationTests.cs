using System.ComponentModel.DataAnnotations;
using GameNewsHub.Api.Options;
using GameNewsHub.External.Igdb.Options;
using GameNewsHub.Hosting.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GameNewsHub.Tests.Unit;

public class OptionsValidationTests
{
    public static IEnumerable<object[]> InvalidNestedValues()
    {
        foreach (var value in new[] { -1, 0 })
        {
            yield return ["ApiRateLimits:Steam:PermitLimit", value, "Steam.PermitLimit"];
            yield return ["ApiRateLimits:Steam:WindowDays", value, "Steam.WindowDays"];

            foreach (var policy in typeof(RateLimitingOptions).GetProperties())
            {
                if (policy.PropertyType != typeof(RateLimitPolicyOptions))
                {
                    continue;
                }

                yield return [$"RateLimiting:{policy.Name}:PermitLimit", value, $"{policy.Name}.PermitLimit"];
                yield return [$"RateLimiting:{policy.Name}:WindowMinutes", value, $"{policy.Name}.WindowMinutes"];
            }
        }

        foreach (var value in new[] { 0, 5 })
        {
            yield return ["Igdb:RateLimit:RequestsPerSecond", value, "RateLimit.RequestsPerSecond"];
        }

        foreach (var value in new[] { 0, 9 })
        {
            yield return ["Igdb:RateLimit:MaxConcurrentRequests", value, "RateLimit.MaxConcurrentRequests"];
        }
    }

    [Theory]
    [MemberData(nameof(InvalidNestedValues))]
    public void AddValidatedOptions_RejectsInvalidNestedValues(string key, int value, string member)
    {
        var config = CreateConfiguration(new Dictionary<string, string?> { [key] = value.ToString() });
        var services = new ServiceCollection();

        var error = Assert.Throws<ValidationException>(() =>
        {
            switch (key.Split(':')[0])
            {
                case "ApiRateLimits": services.AddValidatedOptions<ApiRateLimitOptions>(config); break;
                case "RateLimiting": services.AddValidatedOptions<RateLimitingOptions>(config); break;
                case "Igdb": services.AddValidatedOptions<IgdbOptions>(config); break;
            }
        });

        Assert.Contains(member, error.ValidationResult.MemberNames);
    }

    [Theory]
    [InlineData(typeof(ApiRateLimitOptions))]
    [InlineData(typeof(RateLimitingOptions))]
    [InlineData(typeof(IgdbOptions))]
    public void Validation_RejectsNullNestedObjects(Type optionsType)
    {
        foreach (var property in optionsType.GetProperties().Where(p =>
                     p.PropertyType == typeof(SteamApiLimits) ||
                     p.PropertyType == typeof(RateLimitPolicyOptions) ||
                     p.PropertyType == typeof(IgdbRateLimitOptions)))
        {
            object options = optionsType == typeof(IgdbOptions)
                ? new IgdbOptions { BaseUrl = "https://example.com", TokenUrl = "https://example.com/token", ClientId = "id", ClientSecret = "secret" }
                : Activator.CreateInstance(optionsType)!;
            property.SetValue(options, null);
            var results = new List<ValidationResult>();

            Assert.False(Validator.TryValidateObject(options, new ValidationContext(options), results, true));
            Assert.Contains(results, result => result.MemberNames.Contains(property.Name));
        }
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 8)]
    public void AddValidatedOptions_AcceptsValidNestedValues(int requestsPerSecond, int maxConcurrentRequests)
    {
        var config = CreateConfiguration(new Dictionary<string, string?>
        {
            ["Igdb:RateLimit:RequestsPerSecond"] = requestsPerSecond.ToString(),
            ["Igdb:RateLimit:MaxConcurrentRequests"] = maxConcurrentRequests.ToString()
        });
        var services = new ServiceCollection();

        services.AddValidatedOptions<ApiRateLimitOptions>(config);
        services.AddValidatedOptions<RateLimitingOptions>(config);
        services.AddValidatedOptions<IgdbOptions>(config);
    }

    private static IConfiguration CreateConfiguration(Dictionary<string, string?> overrides)
    {
        var values = new Dictionary<string, string?>
        {
            ["ApiRateLimits:Steam:PermitLimit"] = "10",
            ["RateLimiting:Default:PermitLimit"] = "60",
            ["Igdb:BaseUrl"] = "https://example.com",
            ["Igdb:TokenUrl"] = "https://example.com/token",
            ["Igdb:ClientId"] = "id",
            ["Igdb:ClientSecret"] = "secret"
        };
        foreach (var (key, value) in overrides)
        {
            values[key] = value;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
