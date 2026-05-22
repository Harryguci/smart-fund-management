using Microsoft.Extensions.Configuration;

namespace ETLPipelineService.Infrastructure;

public static class ConfigurationConnectionStringExtensions
{
    private static readonly string[] PostgresConnectionKeys =
    [
        "ConnectionStrings:DefaultConnection",
        "ConnectionStrings:MarketDataConnection",
        "ConnectionStrings:FundBalanceConnection",
        "ConnectionStrings:NewsCrawlerConnection",
    ];

    public static void AddNormalizedConnectionStrings(this IConfigurationBuilder configuration)
    {
        var built = configuration.Build();
        var overrides = new Dictionary<string, string?>();

        foreach (var key in PostgresConnectionKeys)
        {
            var raw = built[key];
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            overrides[key] = ConnectionStringNormalizer.ToNpgsql(raw);
        }

        var redis = built["Redis:Configuration"];
        if (!string.IsNullOrWhiteSpace(redis))
        {
            overrides["Redis:Configuration"] = ConnectionStringNormalizer.ToRedisConfiguration(redis);
        }

        if (overrides.Count > 0)
        {
            configuration.AddInMemoryCollection(overrides);
        }
    }

    public static string? GetNormalizedConnectionString(this IConfiguration configuration, string name)
    {
        var raw = configuration.GetConnectionString(name);
        return string.IsNullOrWhiteSpace(raw) ? raw : ConnectionStringNormalizer.ToNpgsql(raw);
    }
}
