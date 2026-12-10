using System.ComponentModel.DataAnnotations;
using GameNewsHub.Hosting.Configuration;

namespace GameNewsHub.External.Igdb.Options;

public class IgdbOptions : IConfigSection
{
    public static string SectionName => "Igdb";
    [Required] public string BaseUrl { get; set; }
    [Required] public string TokenUrl { get; set; }
    [Required] public string ClientId { get; set; }
    [Required] public string ClientSecret { get; set; }
    [Required] public IgdbRateLimitOptions RateLimit { get; set; } = new();
}

public sealed class IgdbRateLimitOptions
{
    [Range(1, 4)] public int RequestsPerSecond { get; set; } = 2;
    [Range(1, 8)] public int MaxConcurrentRequests { get; set; } = 4;
}