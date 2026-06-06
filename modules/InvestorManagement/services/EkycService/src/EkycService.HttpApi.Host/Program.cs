using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace EkycService;

public class Program
{
    public async static Task<int> Main(string[] args)
    {
        var bootstrapConfig = new LoggerConfiguration();
        var bootstrapLogFile = EkycFileLogging.Configure(bootstrapConfig, configuration: null, environment: null);
        Log.Logger = bootstrapConfig
            .WriteTo.Async(c => c.Console())
            .CreateBootstrapLogger();

        try
        {
            Log.Information("Starting EkycService.HttpApi.Host. File log: {LogFile}", bootstrapLogFile);
            var builder = WebApplication.CreateBuilder(args);
            builder.Host
                .AddAppSettingsSecretsJson()
                .UseAutofac()
                .UseSerilog((context, services, loggerConfiguration) =>
                {
                    var logFile = EkycFileLogging.Configure(
                        loggerConfiguration,
                        context.Configuration,
                        context.HostingEnvironment);
                    Log.Information("Serilog file logging enabled: {LogFile}", logFile);
                    loggerConfiguration
                        .WriteTo.Async(c => c.Console())
                        .WriteTo.Async(c => c.AbpStudio(services));
                });
            await builder.AddApplicationAsync<EkycServiceHttpApiHostModule>();
            var app = builder.Build();
            await app.InitializeApplicationAsync();
            await app.RunAsync();
            return 0;
        }
        catch (Exception ex)
        {
            if (ex is HostAbortedException)
            {
                throw;
            }

            Log.Fatal(ex, "Host terminated unexpectedly!");
            return 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
