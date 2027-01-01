using System.Text.Json.Serialization;

namespace Silo.Application.Features;

public class RunAiWorkflowVm
{
    public bool IsSuccess { get; set; }

    public string? Output { get; set; }

    public string? Error { get; set; }

    public List<WorkflowStepDto> Steps { get; set; } = new();
}

[JsonSerializable(typeof(ApiResponse<RunAiWorkflowVm>))]
public partial class RunAiWorkflowVmContext : JsonSerializerContext { }
