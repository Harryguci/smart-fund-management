using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Pipeline;
using Quartz;

namespace ETLPipelineService.Api.Workers;

[DisallowConcurrentExecution]
public sealed class FundBalanceETLJob : IJob
{
    private readonly FundBalancePipeline _pipeline;
    private readonly ILogger<FundBalanceETLJob> _logger;

    public FundBalanceETLJob(FundBalancePipeline pipeline, ILogger<FundBalanceETLJob> logger)
    {
        _pipeline = pipeline;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("Executing scheduled Fund Balance ETL job: {JobKey}", context.JobDetail.Key);

        try
        {
            await _pipeline.ExecuteAsync(context.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing scheduled Fund Balance ETL job");
            throw new JobExecutionException(ex);
        }
    }
}
