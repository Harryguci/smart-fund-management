using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace MarketDataService.Api.Realtime
{
    public static class RealtimeExtensions
    {
        public static IServiceCollection AddMarketDataRealtime(this IServiceCollection services)
        {
            services.AddSignalR();
            services.AddSingleton<RealtimeMetrics>();
            services.AddHostedService<QuoteUpdateConsumerService>();
            
            return services;
        }

        public static IEndpointRouteBuilder MapMarketDataRealtimeHubs(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapHub<MarketQuoteHub>("/realtime/market-quotes");
            return endpoints;
        }
    }
}
