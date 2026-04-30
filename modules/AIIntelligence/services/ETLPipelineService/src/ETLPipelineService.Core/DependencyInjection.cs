using ETLPipelineService.Core.Pipeline;
using Microsoft.Extensions.DependencyInjection;



namespace ETLPipelineService.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddScoped<MarketDataPipeline>();
        return services;
    }

}

