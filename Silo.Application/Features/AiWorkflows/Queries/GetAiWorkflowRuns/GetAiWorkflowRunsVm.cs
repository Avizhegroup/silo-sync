using System.Text.Json.Serialization;

namespace Silo.Application.Features;

public class GetAiWorkflowRunsVm
{
    public List<GetAiWorkflowRunsDto> Runs { get; set; } = new();
}

[JsonSerializable(typeof(ApiResponse<GetAiWorkflowRunsVm>))]
public partial class GetAiWorkflowRunsVmContext : JsonSerializerContext { }
