namespace ETLPipelineService.Core.Models;

public enum JobStatus
{
    Queued,
    Running,
    Completed,
    Failed
}

public class PipelineJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public JobStatus Status { get; set; } = JobStatus.Queued;
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public string? ErrorMessage { get; set; }
    public int ItemsProcessed { get; set; }
}
