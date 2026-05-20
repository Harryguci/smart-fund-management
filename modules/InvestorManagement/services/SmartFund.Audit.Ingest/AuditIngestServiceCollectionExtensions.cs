using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SmartFund.Audit.Contracts;

namespace SmartFund.Audit.Ingest;

public static class AuditIngestServiceCollectionExtensions
{
    public static IServiceCollection AddAuditIngest(this IServiceCollection services, IConfiguration configuration)
    {
        var baseUrl = configuration["AuditService:BaseUrl"];
        var apiKey = configuration["AuditService:InternalApiKey"];

        services.AddHttpContextAccessor();
        services.AddHttpClient(AuditIngestClient.HttpClientName, client =>
        {
            if (!string.IsNullOrWhiteSpace(baseUrl))
                client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        if (!string.IsNullOrWhiteSpace(baseUrl) && !string.IsNullOrWhiteSpace(apiKey))
            services.AddSingleton<IAuditIngestClient, AuditIngestClient>();
        else
            services.AddSingleton<IAuditIngestClient, NullAuditIngestClient>();

        return services;
    }
}
