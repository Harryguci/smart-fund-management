using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace AccountingService;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            var builder = WebApplication.CreateBuilder(args);

            await builder.AddApplicationAsync<AccountingServiceHttpApiHostModule>(options =>
            {
                options.UseAutofac();
            });
            var app = builder.Build();
            await app.InitializeApplicationAsync();
            app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
            app.MapGet("/health-status", () => Results.Ok(new { status = "Healthy" }));
            await app.RunAsync();
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return 1;
        }
    }
}
