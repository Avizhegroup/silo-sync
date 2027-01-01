using System.Text.Json.Serialization;

namespace Silo.Application.Features;

public class GetAllAiWorkflowsVm
{
    public List<GetAllAiWorkflowsDto> Workflows { get; set; } = new();
}

[JsonSerializable(typeof(ApiResponse<GetAllAiWorkflowsVm>))]
public partial class GetAllAiWorkflowsVmContext : JsonSerializerContext { }
