using System;
using System.IO;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace EkycService;

internal static class EkycFileLogging
{
    public static string Configure(LoggerConfiguration loggerConfiguration, IConfiguration? configuration, IHostEnvironment? environment)
    {
        var logDirectory = configuration?["Logging:File:Directory"]
            ?? Environment.GetEnvironmentVariable("Logging__File__Directory")
            ?? "Logs";
        var fileName = configuration?["Logging:File:FileName"] ?? "ekyc-.log";
        var retainedFileCountLimit = 31;
        if (int.TryParse(configuration?["Logging:File:RetainedFileCountLimit"], out var configuredRetention))
        {
            retainedFileCountLimit = configuredRetention;
        }

        Directory.CreateDirectory(logDirectory);
        var logFilePath = Path.Combine(logDirectory, fileName);

        var minimumLevel = environment?.IsDevelopment() == true
            ? LogEventLevel.Debug
            : LogEventLevel.Information;

        loggerConfiguration
            .MinimumLevel.Is(minimumLevel)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .MinimumLevel.Override("EkycService", LogEventLevel.Debug)
            .Enrich.FromLogContext()
            .WriteTo.Async(c => c.File(
                logFilePath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: retainedFileCountLimit,
                shared: true,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext} {Message:lj}{NewLine}{Exception}"));

        return logFilePath;
    }
}
