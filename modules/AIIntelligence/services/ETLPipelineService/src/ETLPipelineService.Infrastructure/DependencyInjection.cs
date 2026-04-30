using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;



namespace ETLPipelineService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Redis - Lazy connection to avoid startup blocking
        var redisConfig = configuration.GetSection("Redis:Configuration").Value ?? "localhost:6379";
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConfig));


        // Embedding Services
        services.AddHttpClient<RagEmbeddingService>(client => 
        {
            client.BaseAddress = new Uri(configuration["EmbeddingSettings:RagBaseUrl"] ?? "http://localhost:8000");
        });

        // Default to RagEmbeddingService for MVP
        services.AddScoped<IEmbeddingService, RagEmbeddingService>();

        // Database Migrator
        services.AddScoped<DatabaseMigrator>();

        // Register Extractors
        return services;
    }
}
