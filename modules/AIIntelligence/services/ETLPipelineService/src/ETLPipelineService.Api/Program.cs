using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Add Serilog
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// Add services to the container
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "SmartFund ETL Pipeline API", Version = "v1" });
});

// Configure Quartz
builder.Services.AddQuartz(q =>
{
    var jobKey = new JobKey("MarketDataETLJob");
    q.AddJob<ETLPipelineService.Api.Workers.ETLPipelineJob>(opts => opts.WithIdentity(jobKey));

    q.AddTrigger(opts => opts
        .ForJob(jobKey)
        .WithIdentity("MarketDataETLTrigger")
        .WithCronSchedule("0 0 * * * ?")); // Every hour
});

builder.Services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);


var app = builder.Build();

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

pipelineGroup.MapPost("/trigger/{name}", (string name) => 
{
    // TODO: Trigger pipeline job
    return Results.Accepted($"/api/v1/pipeline/status/{Guid.NewGuid()}", new { JobName = name });
})
.WithName("TriggerPipeline")
.WithOpenApi();

pipelineGroup.MapGet("/status/{id}", (Guid id) => 
{
    // TODO: Get job status
    return Results.Ok(new { JobId = id, Status = "Running" });
})
.WithName("GetPipelineStatus")
.WithOpenApi();

try
{
    Log.Information("Starting SmartFund ETL Pipeline API");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
