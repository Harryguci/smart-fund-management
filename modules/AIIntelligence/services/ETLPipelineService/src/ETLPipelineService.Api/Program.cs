using Microsoft.OpenApi.Models;
using Serilog;
using Quartz;
using Microsoft.AspNetCore.Http;
using ETLPipelineService.Core;
using ETLPipelineService.Core.Pipeline;
using ETLPipelineService.Infrastructure;
using ETLPipelineService.Infrastructure.Services;
using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Transformers;
using ETLPipelineService.Extractors;
using ETLPipelineService.Loaders;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Dapper;
using Npgsql;



var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddNormalizedConnectionStrings();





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
builder.Services.AddScoped<FundBalancePipeline>();
builder.Services.AddScoped<InvestorCohortPipeline>();
builder.Services.AddScoped<NarrativeDocumentPipeline>();

// Register Transformers
builder.Services.AddScoped<ITransformer<RawMarketData, TickerFeature>, FeatureEngineer>();
builder.Services.AddScoped<ITransformer<RawArticle, TickerFeature>, FeatureEngineer>();

// Register Extractors
builder.Services.AddScoped<IExtractor<RawMarketData>>(sp => 
    new MarketDataExtractor(builder.Configuration.GetConnectionString("MarketDataConnection") ?? "", sp.GetRequiredService<ILogger<MarketDataExtractor>>()));

builder.Services.AddHttpClient("NewsCrawler", (sp, client) =>
{
    var newsOptions = builder.Configuration
        .GetSection(NewsCrawlerOptions.SectionName)
        .Get<NewsCrawlerOptions>() ?? new NewsCrawlerOptions();
    var baseUrl = (newsOptions.ApiBaseUrl ?? "http://localhost:8007").TrimEnd('/');
    client.BaseAddress = new Uri($"{baseUrl}/");
    client.Timeout = TimeSpan.FromMinutes(5);
});

builder.Services.AddScoped<IExtractor<RawArticle>>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var newsOptions = configuration
        .GetSection(NewsCrawlerOptions.SectionName)
        .Get<NewsCrawlerOptions>() ?? new NewsCrawlerOptions();
    var checkpointStore = sp.GetRequiredService<ETLPipelineService.Core.Contracts.Providers.IPipelineCheckpointStore>();

    if (newsOptions.UseDatabase)
    {
        return new NewsExtractor(
            configuration.GetConnectionString("NewsCrawlerConnection") ?? "",
            checkpointStore,
            sp.GetRequiredService<ILogger<NewsExtractor>>());
    }

    var apiBaseUrl = string.IsNullOrWhiteSpace(newsOptions.ApiBaseUrl)
        ? "http://localhost:8007"
        : newsOptions.ApiBaseUrl;
    var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient("NewsCrawler");
    return new NewsApiExtractor(
        apiBaseUrl,
        httpClient,
        checkpointStore,
        newsOptions,
        sp.GetRequiredService<ILogger<NewsApiExtractor>>());
});

// Register Loaders
builder.Services.AddSingleton(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "";
    return NpgsqlDataSource.Create(connectionString);
});
builder.Services.AddScoped<ILoader<TickerFeature>, FeatureStoreLoader>();
builder.Services.AddScoped<ILoader<RawArticle>, EtlNewsArticleLoader>();
builder.Services.AddScoped<ILoader<EtlRejectionRecord>, EtlRejectionLoader>(sp =>
    new EtlRejectionLoader(builder.Configuration, sp.GetRequiredService<ILogger<EtlRejectionLoader>>()));
builder.Services.AddScoped<ILoader<FundSnapshot>, FundSnapshotLoader>(sp =>
    new FundSnapshotLoader(
        builder.Configuration.GetConnectionString("DefaultConnection") ?? "",
        sp.GetRequiredService<ILoader<EtlRejectionRecord>>(),
        sp.GetRequiredService<ILogger<FundSnapshotLoader>>()));
builder.Services.AddScoped<ILoader<InvestorCohortSnapshot>, InvestorCohortSnapshotLoader>(sp =>
    new InvestorCohortSnapshotLoader(
        builder.Configuration,
        sp.GetRequiredService<ILoader<EtlRejectionRecord>>(),
        sp.GetRequiredService<ILogger<InvestorCohortSnapshotLoader>>()));
builder.Services.AddScoped<ILoader<NarrativeDocument>, NarrativeDocumentLoader>(sp =>
    new NarrativeDocumentLoader(
        builder.Configuration,
        sp.GetRequiredService<ILoader<EtlRejectionRecord>>(),
        sp.GetRequiredService<ILogger<NarrativeDocumentLoader>>()));

// Register Extractors for canonical fund snapshots
builder.Services.AddScoped<IExtractor<FundSnapshot>, FundBalanceSnapshotExtractor>();
builder.Services.AddScoped<IExtractor<InvestorCohortSnapshot>, InvestorCohortSnapshotExtractor>();
builder.Services.AddScoped<IExtractor<NarrativeDocument>, NarrativeDocumentExtractor>();



// Configure Quartz (market/news load ONNX ~1.5GB — disable on low-memory VPS)
var enableEmbeddingPipelines = builder.Configuration.GetValue("PipelineScheduling:EnableEmbeddingPipelines", true);
builder.Services.AddQuartz(q =>
{
    if (enableEmbeddingPipelines)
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
    }

    var fundBalanceJobKey = new JobKey("FundBalanceETLJob");
    q.AddJob<ETLPipelineService.Api.Workers.FundBalanceETLJob>(opts => opts.WithIdentity(fundBalanceJobKey));

    q.AddTrigger(opts => opts
        .ForJob(fundBalanceJobKey)
        .WithIdentity("FundBalanceETLTrigger")
        .WithCronSchedule("0 0 1 * * ?")); // Daily at 01:00

    var investorCohortJobKey = new JobKey("InvestorCohortETLJob");
    q.AddJob<ETLPipelineService.Api.Workers.InvestorCohortETLJob>(opts => opts.WithIdentity(investorCohortJobKey));

    q.AddTrigger(opts => opts
        .ForJob(investorCohortJobKey)
        .WithIdentity("InvestorCohortETLTrigger")
        .WithCronSchedule("0 30 1 * * ?")); // Daily at 01:30

    var narrativeJobKey = new JobKey("NarrativeDocumentETLJob");
    q.AddJob<ETLPipelineService.Api.Workers.NarrativeDocumentETLJob>(opts => opts.WithIdentity(narrativeJobKey));

    q.AddTrigger(opts => opts
        .ForJob(narrativeJobKey)
        .WithIdentity("NarrativeDocumentETLTrigger")
        .WithCronSchedule("0 0 2 * * ?")); // Daily at 02:00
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

pipelineGroup.MapPost("/trigger/{name}", (string name, HttpContext httpContext, IServiceProvider serviceProvider, ILogger<Program> logger) => 
{
    logger.LogInformation("Manually triggering pipeline: {Name}", name);

    var fromDate = DateOnly.TryParse(httpContext.Request.Query["fromDate"], out var from)
        ? from
        : (DateOnly?)null;
    var toDate = DateOnly.TryParse(httpContext.Request.Query["toDate"], out var to)
        ? to
        : (DateOnly?)null;
    var useWatermark = !string.Equals(
        httpContext.Request.Query["useWatermark"].ToString(),
        "false",
        StringComparison.OrdinalIgnoreCase);
    
    // Fire and forget the pipeline execution using a new scope
    _ = Task.Run(async () => 
    {
        using var scope = serviceProvider.CreateScope();
        try 
        {
            if (name.ToLower() is "market-data" or "news-data" && !enableEmbeddingPipelines)
            {
                logger.LogWarning(
                    "Pipeline {Name} skipped: PipelineScheduling:EnableEmbeddingPipelines=false (ONNX disabled on this host)",
                    name);
            }
            else if (name.ToLower() == "market-data")
            {
                var pipeline = scope.ServiceProvider.GetRequiredService<MarketDataPipeline>();
                await pipeline.ExecuteAsync();
            }
            else if (name.ToLower() == "news-data")
            {
                var pipeline = scope.ServiceProvider.GetRequiredService<NewsDataPipeline>();
                await pipeline.ExecuteAsync();
            }
            else if (name.ToLower() == "fund-balance")
            {
                var pipeline = scope.ServiceProvider.GetRequiredService<FundBalancePipeline>();
                await pipeline.ExecuteAsync(new FundBalancePipelineRequest
                {
                    FromDate = fromDate,
                    ToDate = toDate,
                    UseWatermark = useWatermark
                });
            }
            else if (name.ToLower() == "investor-cohort")
            {
                var pipeline = scope.ServiceProvider.GetRequiredService<InvestorCohortPipeline>();
                await pipeline.ExecuteAsync(new FundBalancePipelineRequest
                {
                    FromDate = fromDate,
                    ToDate = toDate,
                    UseWatermark = useWatermark
                });
            }
            else if (name.ToLower() == "narrative-docs")
            {
                var pipeline = scope.ServiceProvider.GetRequiredService<NarrativeDocumentPipeline>();
                await pipeline.ExecuteAsync(new FundBalancePipelineRequest
                {
                    FromDate = fromDate,
                    ToDate = toDate,
                    UseWatermark = useWatermark
                });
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
    var listenUrl = builder.Configuration["ASPNETCORE_URLS"] ?? "http://+:5202";
    Log.Information("Starting SmartFund ETL Pipeline API on {ListenUrl}", listenUrl);
    app.Run(listenUrl);
}

catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
