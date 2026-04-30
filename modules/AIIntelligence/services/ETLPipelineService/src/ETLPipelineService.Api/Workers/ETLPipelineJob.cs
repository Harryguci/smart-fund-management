using ETLPipelineService.Core.Pipeline;
using Quartz;

namespace ETLPipelineService.Api.Workers;

[DisallowConcurrentExecution]
public class ETLPipelineJob : IJob
{
    private readonly MarketDataPipeline _pipeline;
    private readonly ILogger<ETLPipelineJob> _logger;

    public ETLPipelineJob(MarketDataPipeline pipeline, ILogger<ETLPipelineJob> logger)
    {
        _pipeline = pipeline;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("Executing scheduled ETL Pipeline job: {JobKey}", context.JobDetail.Key);
        
        try
        {
            await _pipeline.ExecuteAsync(context.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing scheduled ETL Pipeline job");
            throw new JobExecutionException(ex);
        }
    }
}
