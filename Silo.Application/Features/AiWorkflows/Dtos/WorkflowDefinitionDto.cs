namespace Silo.Application.Features;

public class WorkflowDefinitionDto
{
    public List<WorkflowNodeDto> Nodes { get; set; } = new();

    public List<WorkflowEdgeDto> Edges { get; set; } = new();
}

public class WorkflowNodeDto
{
    public string Id { get; set; } = string.Empty;

    public WorkflowNodeType Type { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>Instructions of an agent step, or the text a condition looks for.</summary>
    public string Config { get; set; } = string.Empty;

    public double X { get; set; }

    public double Y { get; set; }
}

public class WorkflowEdgeDto
{
    public string SourceId { get; set; } = string.Empty;

    public string TargetId { get; set; } = string.Empty;

    /// <summary>"yes" or "no" for edges leaving a condition; otherwise null.</summary>
    public string? Branch { get; set; }
}
