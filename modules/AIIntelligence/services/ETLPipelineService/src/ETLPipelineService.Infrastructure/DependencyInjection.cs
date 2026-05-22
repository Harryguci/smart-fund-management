using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Contracts.Providers;
using ETLPipelineService.Infrastructure.Providers;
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
        var redisConfig = ConnectionStringNormalizer.ToRedisConfiguration(
            configuration.GetSection("Redis:Configuration").Value ?? "localhost:6379");
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConfig));


        // Embeddings: ONNX loads ~1.5GB+ RAM — disable on small VPS via PipelineScheduling:EnableEmbeddingPipelines=false
        var enableEmbeddingPipelines = configuration.GetValue("PipelineScheduling:EnableEmbeddingPipelines", true);
        if (!enableEmbeddingPipelines)
        {
            services.AddSingleton<IEmbeddingService, DisabledEmbeddingService>();
        }
        else
        {
            services.AddSingleton<IEmbeddingService>(sp =>
            {
                var config = sp.GetRequiredService<IConfiguration>();
                var logger = sp.GetRequiredService<ILogger<OnnxEmbeddingService>>();

                var modelPath = Path.Combine(
                    AppContext.BaseDirectory,
                    config["EmbeddingSettings:ModelPath"] ?? "MLModels/model.onnx");
                var vocabPath = Path.Combine(
                    AppContext.BaseDirectory,
                    config["EmbeddingSettings:VocabPath"] ?? "MLModels/vocab.txt");

                return new OnnxEmbeddingService(modelPath, vocabPath, logger);
            });
        }



        // Domain providers
        services.AddSingleton<IFundBalanceProvider, FundBalanceDbProvider>();
        services.AddSingleton<IInvestorCohortProvider, InvestorCohortDbProvider>();
        services.AddSingleton<INarrativeDocumentProvider, FundNarrativeDbProvider>();
        services.AddSingleton<IPipelineCheckpointStore, EtlWatermarkStore>();

        // Database Migrator
        services.AddScoped<DatabaseMigrator>();

        // RabbitMQ
        services.AddSingleton<IMessageBus, RabbitMQMessageBus>();

        // Register Extractors
        return services;
    }
}
