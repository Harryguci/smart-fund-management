using ETLPipelineService.Core.Pipeline;
using Quartz;

namespace ETLPipelineService.Api.Workers;

[DisallowConcurrentExecution]
public sealed class NarrativeDocumentETLJob : IJob
{
    private readonly NarrativeDocumentPipeline _pipeline;
    private readonly ILogger<NarrativeDocumentETLJob> _logger;

    public NarrativeDocumentETLJob(NarrativeDocumentPipeline pipeline, ILogger<NarrativeDocumentETLJob> logger)
    {
        _pipeline = pipeline;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("Executing scheduled Narrative Document ETL job: {JobKey}", context.JobDetail.Key);

        try
        {
            await _pipeline.ExecuteAsync(context.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing scheduled Narrative Document ETL job");
            throw new JobExecutionException(ex);
        }
    }
}
