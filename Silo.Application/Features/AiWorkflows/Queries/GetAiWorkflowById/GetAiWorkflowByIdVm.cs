using System.Text.Json.Serialization;

namespace Silo.Application.Features;

public class GetAiWorkflowByIdVm
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public WorkflowDefinitionDto Definition { get; set; } = new();
}

[JsonSerializable(typeof(ApiResponse<GetAiWorkflowByIdVm>))]
public partial class GetAiWorkflowByIdVmContext : JsonSerializerContext { }
