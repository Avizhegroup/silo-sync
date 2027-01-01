namespace Silo.Application.Features;

public class GetAiWorkflowRunsDto
{
    public DateTime CreatedDate { get; set; }

    public string Input { get; set; } = string.Empty;

    public string? Output { get; set; }

    public bool IsSuccess { get; set; }

    public long TotalTokenCount { get; set; }
}
