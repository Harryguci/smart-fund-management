using Quartz;
using ETLPipelineService.Core.Pipeline;
using Microsoft.Extensions.Logging;

namespace ETLPipelineService.Api.Workers;

public class NewsDataETLJob : IJob
{
    private readonly NewsDataPipeline _newsDataPipeline;
    private readonly ILogger<NewsDataETLJob> _logger;

    public NewsDataETLJob(NewsDataPipeline newsDataPipeline, ILogger<NewsDataETLJob> logger)
    {
        _newsDataPipeline = newsDataPipeline;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("Scheduled News Data ETL job started");
        try
        {
            await _newsDataPipeline.ExecuteAsync(context.CancellationToken);
            _logger.LogInformation("Scheduled News Data ETL job completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during scheduled News Data ETL job");
        }
    }
}
