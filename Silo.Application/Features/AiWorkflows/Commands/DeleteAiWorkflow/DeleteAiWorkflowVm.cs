using System.Text.Json.Serialization;

namespace Silo.Application.Features;

public class DeleteAiWorkflowVm
{
    public bool Result { get; set; }
}

[JsonSerializable(typeof(ApiResponse<DeleteAiWorkflowVm>))]
public partial class DeleteAiWorkflowVmContext : JsonSerializerContext { }
