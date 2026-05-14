using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Pipeline;
using Quartz;

namespace ETLPipelineService.Api.Workers;

[DisallowConcurrentExecution]
public sealed class InvestorCohortETLJob : IJob
{
    private readonly InvestorCohortPipeline _pipeline;
    private readonly ILogger<InvestorCohortETLJob> _logger;

    public InvestorCohortETLJob(InvestorCohortPipeline pipeline, ILogger<InvestorCohortETLJob> logger)
    {
        _pipeline = pipeline;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("Executing scheduled Investor Cohort ETL job: {JobKey}", context.JobDetail.Key);

        try
        {
            await _pipeline.ExecuteAsync(context.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing scheduled Investor Cohort ETL job");
            throw new JobExecutionException(ex);
        }
    }
}
