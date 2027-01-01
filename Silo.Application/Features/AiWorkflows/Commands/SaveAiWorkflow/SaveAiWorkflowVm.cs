using System.Text.Json.Serialization;

namespace Silo.Application.Features;

public class SaveAiWorkflowVm
{
    public int Id { get; set; }

    public string? Error { get; set; }
}

[JsonSerializable(typeof(ApiResponse<SaveAiWorkflowVm>))]
public partial class SaveAiWorkflowVmContext : JsonSerializerContext { }
