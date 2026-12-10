using GameNewsHub.Data;
using GameNewsHub.External.Igdb;
using GameNewsHub.External.Igdb.Options;
using GameNewsHub.Hosting.Configuration;
using GameNewsHub.Sync.Core;
using GameNewsHub.Sync.Seeder;
using GameNewsHub.Tests.Integration.External;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Respawn;
using Testcontainers.PostgreSql;

namespace GameNewsHub.Tests.Integration.Infrastructure;

public class IntegrationTestFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("gamenewshub_test")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    private NpgsqlConnection? _connection;
    private ServiceProvider? _syncServices;
    private Respawner _respawner = null!;

    public IntegrationApiFactory Factory { get; private set; } = null!;
    public IServiceProvider SyncServices => _syncServices!;
    public IgdbMockServer Igdb { get; private set; } = null!;
    public SteamMockServer Steam { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        Steam = new SteamMockServer();
        Igdb = new IgdbMockServer();
        var connectionString = _postgres.GetConnectionString();
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.IntegrationTests.json")
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:DefaultConnection"] = connectionString,
                ["Igdb:BaseUrl"] = Igdb.BaseUrl,
                ["Igdb:TokenUrl"] = Igdb.TokenUrl,
                ["Steam:ApiUrl"] = Steam.BaseUrl,
                ["Steam:AuthUrl"] = $"{Steam.BaseUrl}/"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        var igdbOptions = services.AddValidatedOptions<IgdbOptions>(configuration);
        services.AddIgdbServices(igdbOptions);
        services.AddSyncCoreServices();
        _syncServices = services.BuildServiceProvider();
        Factory = new IntegrationApiFactory(configuration);

        await using (var scope = SyncServices.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await context.Database.MigrateAsync();
        }

        _connection = new NpgsqlConnection(connectionString);
        await _connection.OpenAsync();

        _respawner = await Respawner.CreateAsync(_connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            TablesToIgnore = ["__EFMigrationsHistory"]
        });
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
            await Factory.DisposeAsync();
        if (_syncServices is not null)
            await _syncServices.DisposeAsync();
        if (_connection is not null)
            await _connection.DisposeAsync();
        Steam?.Dispose();
        Igdb?.Dispose();
        await _postgres.DisposeAsync();
    }

    public async Task ResetAsync()
    {
        await _respawner.ResetAsync(_connection!);
        Steam.Reset();
        Igdb.Reset();

        await using var scope = SyncServices.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await PlatformGroupSeeder.SeedAsync(context);
    }
}
