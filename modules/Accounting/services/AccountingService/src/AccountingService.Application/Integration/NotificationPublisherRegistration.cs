using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AccountingService.Application.Integration;

internal static class NotificationPublisherRegistration
{
    public static void AddNavCalculationNotificationPublisher(IServiceCollection services, IConfiguration configuration)
    {
        if (ShouldUseHttpViaGateway(configuration))
        {
            services.AddSingleton<INavCalculationNotificationPublisher, HttpNavCalculationNotificationPublisher>();
            return;
        }

        services.AddSingleton<INavCalculationNotificationPublisher, RabbitMqNotificationPublisher>();
    }

    internal static bool ShouldUseHttpViaGateway(IConfiguration configuration)
    {
        var transport = configuration["Notifications:Transport"]?.Trim();
        if (string.Equals(transport, "Http", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(transport, "RabbitMq", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var gateway = configuration["DistributedData:GatewayBaseUrl"];
        if (string.IsNullOrWhiteSpace(gateway))
        {
            return false;
        }

        var rabbitHost =
            configuration["RabbitMQ:Connections:Default:HostName"]
            ?? configuration["RabbitMQ:HostName"]
            ?? configuration["RabbitMQ:Host"];

        return string.IsNullOrWhiteSpace(rabbitHost);
    }
}
