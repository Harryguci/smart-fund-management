using Microsoft.OpenApi.Models;
using Serilog;
using Quartz;
using Microsoft.AspNetCore.Http;
using ETLPipelineService.Core;
using ETLPipelineService.Core.Pipeline;
using ETLPipelineService.Infrastructure;
using ETLPipelineService.Infrastructure.Services;
using ETLPipelineService.Transformers;
using ETLPipelineService.Extractors;
using ETLPipelineService.Loaders;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Dapper;



var builder = WebApplication.CreateBuilder(args);





// Add Serilog
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));
    
// Register Dapper Type Handlers
Dapper.SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());


// Add services to the container
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "SmartFund ETL Pipeline API", Version = "v1" });
});

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddCore();

// Register Pipelines
builder.Services.AddScoped<MarketDataPipeline>();
builder.Services.AddScoped<NewsDataPipeline>();

// Register Transformers
builder.Services.AddScoped<ITransformer<RawMarketData, TickerFeature>, FeatureEngineer>();
builder.Services.AddScoped<ITransformer<RawArticle, TickerFeature>, FeatureEngineer>();

// Register Extractors
builder.Services.AddScoped<IExtractor<RawMarketData>>(sp => 
    new MarketDataExtractor(builder.Configuration.GetConnectionString("MarketDataConnection") ?? "", sp.GetRequiredService<ILogger<MarketDataExtractor>>()));

builder.Services.AddScoped<IExtractor<RawArticle>>(sp => 
    new NewsExtractor(builder.Configuration.GetConnectionString("NewsCrawlerConnection") ?? "", sp.GetRequiredService<ILogger<NewsExtractor>>()));

// Register Loaders
builder.Services.AddScoped<ILoader<TickerFeature>, FeatureStoreLoader>(sp => 
    new FeatureStoreLoader(builder.Configuration.GetConnectionString("DefaultConnection") ?? "", sp.GetRequiredService<ILogger<FeatureStoreLoader>>()));



// Configure Quartz
builder.Services.AddQuartz(q =>
{
    var marketJobKey = new JobKey("MarketDataETLJob");
    q.AddJob<ETLPipelineService.Api.Workers.ETLPipelineJob>(opts => opts.WithIdentity(marketJobKey));

    q.AddTrigger(opts => opts
        .ForJob(marketJobKey)
        .WithIdentity("MarketDataETLTrigger")
        .WithCronSchedule("0 0 * * * ?")); // Every hour

    var newsJobKey = new JobKey("NewsDataETLJob");
    q.AddJob<ETLPipelineService.Api.Workers.NewsDataETLJob>(opts => opts.WithIdentity(newsJobKey));

    q.AddTrigger(opts => opts
        .ForJob(newsJobKey)
        .WithIdentity("NewsDataETLTrigger")
        .WithCronSchedule("0 30 * * * ?")); // Every hour at :30
});

builder.Services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);


var app = builder.Build();

// Migration Mode
if (args.Contains("--migrate"))
{
    using var scope = app.Services.CreateScope();
    var migrator = scope.ServiceProvider.GetRequiredService<DatabaseMigrator>();
    await migrator.MigrateAsync();
    return;
}

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Health Check
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy", Version = "1.0.0" }))
   .WithName("GetHealth")
   .WithOpenApi();

// Pipeline Endpoints
var pipelineGroup = app.MapGroup("/api/v1/pipeline");

pipelineGroup.MapPost("/trigger/{name}", (string name, IServiceProvider serviceProvider, ILogger<Program> logger) => 
{
    logger.LogInformation("Manually triggering pipeline: {Name}", name);
    
    // Fire and forget the pipeline execution using a new scope
    _ = Task.Run(async () => 
    {
        using var scope = serviceProvider.CreateScope();
        try 
        {
            if (name.ToLower() == "market-data")
            {
                var pipeline = scope.ServiceProvider.GetRequiredService<MarketDataPipeline>();
                await pipeline.ExecuteAsync();
            }
            else if (name.ToLower() == "news-data")
            {
                var pipeline = scope.ServiceProvider.GetRequiredService<NewsDataPipeline>();
                await pipeline.ExecuteAsync();
            }
            else
            {
                logger.LogWarning("Unknown pipeline name: {Name}", name);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during manual pipeline execution: {Name}", name);
        }
    });

    return Results.Accepted($"/api/v1/pipeline/status/{Guid.NewGuid()}", new { JobName = name });
})

.WithName("TriggerPipeline")
.WithOpenApi();




pipelineGroup.MapGet("/debug/count", async (IConfiguration config) => 
{
    var connString = config.GetConnectionString("DefaultConnection");
    using var conn = new Npgsql.NpgsqlConnection(connString);
    await conn.OpenAsync();
    var count = await conn.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM ticker_features");
    return Results.Ok(new { totalFeatures = count });
})
.WithName("GetDebugCount")
.ExcludeFromDescription();


try
{
    Log.Information("Starting SmartFund ETL Pipeline API on http://localhost:5202");
    app.Run("http://localhost:5202");
}

catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
