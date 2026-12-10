using GameNewsHub.Data.Entities;

namespace GameNewsHub.Tests.Integration.TestData;

internal static class TestUser
{
    // The API's DevAuth scheme signs in as user 1.
    public const int Id = 1;

    public static AppUser Create() => new()
    {
        Id = Id,
        UserName = "integration-test-user",
        SecurityStamp = Guid.NewGuid().ToString("N"),
        CreatedAt = DateTimeOffset.UtcNow
    };
}
